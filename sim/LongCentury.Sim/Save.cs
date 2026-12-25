#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace LongCentury.Sim;

/// <summary>
/// Godot save format, slot storage, autosave, and SEC1 text validation (GD25, #758).
/// Old JS saves are intentionally not imported (B123).
/// </summary>
public sealed record SaveMetadata(
    string SlotId,
    string Label,
    int Year,
    int Month,
    string Player,
    string Hash,
    long ByteSize,
    double ElapsedMs,
    string SavedAtUtc,
    string Campaign = "",
    string Build = "");

public sealed record LoadedSave(State State, SaveMetadata Metadata);

public static class Save
{
    public const string Magic = "LCGD1";
    public const int FormatVersion = 1;
    public const int MaxSlotIdLength = 40;
    public const int MaxLabelLength = 64;
    public const int MaxCompressedBytes = 4 * 1024 * 1024;
    public const int MaxUncompressedBytes = 16 * 1024 * 1024;
    public const string AutosaveSlotId = "autosave";
    public const int CampaignIdLength = 8;

    /// <summary>Which build wrote a save: the assembly version, with the commit when the build had one.</summary>
    public static string BuildId { get; } = ReadBuildId();

    private static string ReadBuildId()
    {
        var version = typeof(Save).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion ?? "unknown";
        return version.Length > MaxLabelLength ? version[..MaxLabelLength] : version;
    }

    /// <summary>A campaign id goes into autosave file names, so only lower-case hex is accepted.</summary>
    public static bool IsCampaignId(string? id)
    {
        if (id is null || id.Length != CampaignIdLength) return false;
        foreach (var ch in id)
            if (!((ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f'))) return false;
        return true;
    }

    public static string ComputeHash(State state)
    {
        var bytes = Encoding.UTF8.GetBytes(state.CoreText());
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    public static string ValidateSlotId(string slotId)
    {
        if (string.IsNullOrWhiteSpace(slotId) || slotId.Length > MaxSlotIdLength)
            throw new ArgumentException("Invalid save slot id length.", nameof(slotId));
        foreach (var ch in slotId)
        {
            var ok = (ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') ||
                     (ch >= '0' && ch <= '9') || ch == '-' || ch == '_';
            if (!ok)
                throw new ArgumentException("Save slot id contains disallowed characters.", nameof(slotId));
        }
        return slotId;
    }

    public static string ValidateText(string? value, string fieldName, int maxLength = MaxLabelLength)
    {
        if (value is null)
            throw new InvalidDataException($"Missing required text field '{fieldName}'.");
        if (value.Length > maxLength)
            throw new InvalidDataException($"Text field '{fieldName}' exceeds {maxLength} characters.");
        foreach (var ch in value)
        {
            if (char.IsControl(ch))
                throw new InvalidDataException($"Text field '{fieldName}' contains control characters.");
        }
        return value;
    }

    public static byte[] Serialize(State state, string slotId, string? label = null, string? campaign = null)
    {
        var cleanSlot = ValidateSlotId(slotId);
        var year = state.G["year"] is double y ? (int)y : 1836 + state.T / 12;
        var month = (state.T % 12) + 1;
        var player = ValidateText(state.Player ?? "NONE", "player", 16);
        var cleanLabel = ValidateText(string.IsNullOrWhiteSpace(label) ? $"{player} {year}" : label.Trim(), "label");
        var core = state.CoreText();
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(core))).ToLowerInvariant();
        var savedAt = DateTime.UtcNow.ToString("O");

        using var ms = new MemoryStream();
        using (var gz = new GZipStream(ms, CompressionLevel.Fastest, leaveOpen: true))
        using (var writer = new Utf8JsonWriter(gz))
        {
            writer.WriteStartObject();
            writer.WriteString("magic", Magic);
            writer.WriteNumber("format", FormatVersion);
            writer.WriteNumber("saveSchema", State.SaveSchema);
            writer.WriteString("ruleset", State.SaveRuleset);
            writer.WriteString("slot", cleanSlot);
            writer.WriteString("label", cleanLabel);
            writer.WriteNumber("year", year);
            writer.WriteNumber("month", month);
            writer.WriteString("player", player);
            writer.WriteString("hash", hash);
            writer.WriteString("savedAtUtc", savedAt);
            writer.WriteString("build", BuildId);
            if (IsCampaignId(campaign)) writer.WriteString("campaign", campaign);
            writer.WriteString("core", core);
            writer.WriteEndObject();
        }
        return ms.ToArray();
    }

    public static LoadedSave Deserialize(byte[] payload)
    {
        var sw = Stopwatch.StartNew();
        var (meta, core) = ReadChecked(payload);
        var state = State.FromCore(core);
        sw.Stop();
        return new LoadedSave(state, meta with { ElapsedMs = sw.Elapsed.TotalMilliseconds });
    }

    /// <summary>The checked header, without rebuilding the campaign. Throws as Deserialize does.</summary>
    public static SaveMetadata ReadHeader(byte[] payload) => ReadChecked(payload).Meta;

    /// <summary>True when the file is whole: it unpacks, its header is valid and its checksum matches.
    /// Cheaper than loading, because the campaign is not rebuilt.</summary>
    public static bool IsIntact(byte[] payload)
    {
        try
        {
            ReadChecked(payload);
            return true;
        }
        catch (Exception e) when (e is InvalidDataException or JsonException or ArgumentException
            or InvalidOperationException or KeyNotFoundException or FormatException)
        {
            return false;
        }
    }

    private static (SaveMetadata Meta, string Core) ReadChecked(byte[] payload)
    {
        if (payload.Length == 0 || payload.Length > MaxCompressedBytes)
            throw new InvalidDataException("Save payload size is out of bounds.");

        string jsonText;
        if (payload.Length >= 2 && payload[0] == 0x1F && payload[1] == 0x8B)
        {
            using var input = new MemoryStream(payload);
            using var gz = new GZipStream(input, CompressionMode.Decompress);
            using var output = new MemoryStream();
            var buffer = new byte[8192];
            int total = 0;
            int read;
            while ((read = gz.Read(buffer, 0, buffer.Length)) > 0)
            {
                total += read;
                if (total > MaxUncompressedBytes)
                    throw new InvalidDataException("Decompressed save exceeds size limit.");
                output.Write(buffer, 0, read);
            }
            jsonText = Encoding.UTF8.GetString(output.ToArray());
        }
        else
        {
            if (payload.Length > MaxUncompressedBytes)
                throw new InvalidDataException("Save exceeds size limit.");
            jsonText = Encoding.UTF8.GetString(payload);
        }

        using var doc = JsonDocument.Parse(jsonText);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Save root must be a JSON object.");

        var magic = root.TryGetProperty("magic", out var mProp) ? mProp.GetString() : null;
        var format = root.TryGetProperty("format", out var fProp) && fProp.TryGetInt32(out var fv) ? fv : 0;
        if (magic != Magic || format != FormatVersion)
            throw new InvalidDataException("Unsupported or legacy JS save format (not LCGD1 v1).");

        var slot = ValidateSlotId(root.GetProperty("slot").GetString() ?? "");
        var label = ValidateText(root.GetProperty("label").GetString(), "label");
        var player = ValidateText(root.GetProperty("player").GetString(), "player", 16);
        var ruleset = ValidateText(root.GetProperty("ruleset").GetString(), "ruleset", 24);
        if (ruleset != State.SaveRuleset)
            throw new InvalidDataException($"Unsupported ruleset '{ruleset}'.");

        var hash = ValidateText(root.GetProperty("hash").GetString(), "hash", 64);
        var savedAt = ValidateText(root.GetProperty("savedAtUtc").GetString(), "savedAtUtc", 40);
        var year = root.GetProperty("year").GetInt32();
        var month = root.GetProperty("month").GetInt32();
        var core = root.GetProperty("core").GetString() ?? throw new InvalidDataException("Missing core state.");

        var actualHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(core))).ToLowerInvariant();
        if (!string.Equals(actualHash, hash, StringComparison.Ordinal))
            throw new InvalidDataException("Save checksum mismatch.");

        // Saves made before build and campaign were recorded have neither.
        var build = root.TryGetProperty("build", out var bProp) ? ValidateText(bProp.GetString(), "build") : "";
        var campaign = root.TryGetProperty("campaign", out var cProp) ? cProp.GetString() : null;
        var meta = new SaveMetadata(slot, label, year, month, player, hash, payload.Length, 0, savedAt,
            IsCampaignId(campaign) ? campaign! : "", build);
        return (meta, core);
    }
}

public sealed class SaveStore
{
    public string DirectoryPath { get; }

    public SaveStore(string directoryPath)
    {
        DirectoryPath = Path.GetFullPath(directoryPath);
        Directory.CreateDirectory(DirectoryPath);
    }

    public string SlotPath(string slotId)
    {
        var clean = Save.ValidateSlotId(slotId);
        return Path.Combine(DirectoryPath, clean + ".lcsave");
    }

    public SaveMetadata SaveSlot(string slotId, State state, string? label = null)
    {
        var sw = Stopwatch.StartNew();
        var bytes = Save.Serialize(state, slotId, label);
        var path = SlotPath(slotId);
        var tmp = path + ".tmp";
        File.WriteAllBytes(tmp, bytes);
        File.Move(tmp, path, overwrite: true);
        sw.Stop();

        var loaded = Save.Deserialize(bytes);
        return loaded.Metadata with { ElapsedMs = sw.Elapsed.TotalMilliseconds };
    }

    public SaveMetadata Autosave(State state) => SaveSlot(Save.AutosaveSlotId, state, "Autosave");

    public LoadedSave LoadSlot(string slotId)
    {
        var path = SlotPath(slotId);
        if (!File.Exists(path))
            throw new FileNotFoundException($"Save slot '{slotId}' not found.", path);
        return Save.Deserialize(File.ReadAllBytes(path));
    }

    public bool DeleteSlot(string slotId)
    {
        var path = SlotPath(slotId);
        if (!File.Exists(path))
            return false;
        File.Delete(path);
        return true;
    }

    public List<SaveMetadata> ListSlots()
    {
        var list = new List<SaveMetadata>();
        if (!Directory.Exists(DirectoryPath))
            return list;
        foreach (var file in Directory.GetFiles(DirectoryPath, "*.lcsave"))
        {
            try
            {
                var loaded = Save.Deserialize(File.ReadAllBytes(file));
                list.Add(loaded.Metadata);
            }
            catch (Exception)
            {
                // Skip corrupt or legacy files when listing slots.
            }
        }
        list.Sort((a, b) => string.Compare(b.SavedAtUtc, a.SavedAtUtc, StringComparison.Ordinal));
        return list;
    }
}
