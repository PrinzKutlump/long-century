#nullable enable
using Godot;
using Godot.Collections;
using LongCentury.Sim;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

/// <summary>PLAY6a (#2086): save slots, load fallback, listing, deletion and autosave for CampaignHost.</summary>
public partial class CampaignHost
{
    private const string SavesFolder = "user://saves";
    private const int AutosavesPerCampaign = 3;
    // "autosave" is the single autosave of older builds: still listed and loaded, never written again.
    private static readonly HashSet<string> FixedSlots = new() { "autosave", "slot_1", "slot_2", "slot_3" };

    private string _campaignId = NewCampaignId();
    private bool _dirty;  // something changed since this campaign was started, loaded or last autosaved
    private string _loadedSlot = "";  // the save this campaign was loaded from
    private string _keepSlot = "";  // the save being loaded: the leaving game's autosave must not use it
    // O8b (#2190): the file half of a save runs in the background. Only one write is ever pending,
    // because a save, load, delete or list waits for the one before it.
    private readonly object _writeGate = new();
    private Task? _pendingWrite;

    private static string SavesPath => ProjectSettings.GlobalizePath(SavesFolder);

    private static string SlotPath(string slot) => Path.Combine(SavesPath, slot + ".lcsave");

    private static string NewCampaignId() => Guid.NewGuid().ToString("N")[..Save.CampaignIdLength];

    // A save from an older build has no campaign id. One taken from its contents is the same every time.
    private static string CampaignOf(SaveMetadata meta) =>
        meta.Campaign.Length > 0 ? meta.Campaign : meta.Hash[..Save.CampaignIdLength];

    private static bool IsAllowedSlot(string slot) => FixedSlots.Contains(slot) || IsOwnAutosaveName(slot);

    // auto_<campaign>_<1..3>
    private static bool IsOwnAutosaveName(string slot) =>
        slot.Length == Save.CampaignIdLength + 7 && slot.StartsWith("auto_", StringComparison.Ordinal) &&
        Save.IsCampaignId(slot.Substring(5, Save.CampaignIdLength)) &&
        slot[^2] == '_' && slot[^1] >= '1' && slot[^1] < '1' + AutosavesPerCampaign;

    private static string AutosaveSlot(string campaign, int number) => $"auto_{campaign}_{number}";

    // The three hold three different months, taken in turn: the one already holding this month, else an
    // unused or unreadable one, else the earliest in the game. The phone's clock plays no part.
    private string NextAutosaveSlot()
    {
        var now = (_state.G["year"] is double year ? (int)year : 1836 + _state.T / 12, _state.T % 12 + 1);
        var unused = "";
        var same = "";
        var next = "";
        var earliest = (int.MaxValue, 0);
        for (var number = 1; number <= AutosavesPerCampaign; number++)
        {
            var slot = AutosaveSlot(_campaignId, number);
            if (slot == _keepSlot) continue;
            if (!TryReadHeader(SlotPath(slot), out var meta))
            {
                if (unused.Length == 0) unused = slot;
                continue;
            }
            var date = (meta.Year, meta.Month);
            if (date == now) same = slot;
            if (date.CompareTo(earliest) >= 0) continue;
            earliest = date;
            next = slot;
        }
        return same.Length > 0 ? same : unused.Length > 0 ? unused : next;
    }

    // Loading anything but the furthest point of a campaign starts a new branch with its own autosaves,
    // so playing on never rotates the other game away. Within one month the later written one is further.
    private bool IsPassed(string campaign, SaveMetadata loaded)
    {
        if (!Directory.Exists(SavesPath)) return false;
        foreach (var file in Directory.GetFiles(SavesPath, "*.lcsave"))
        {
            if (!IsAllowedSlot(Path.GetFileNameWithoutExtension(file))) continue;
            if (!TryReadHeader(file, out var other) && !TryReadHeader(file + ".bak", out other)) continue;
            if (CampaignOf(other) != campaign) continue;
            var order = (other.Year, other.Month).CompareTo((loaded.Year, loaded.Month));
            if (order > 0 || (order == 0 && other.Hash != loaded.Hash &&
                string.CompareOrdinal(other.SavedAtUtc, loaded.SavedAtUtc) > 0))
                return true;
        }
        return false;
    }

    private static bool TryReadHeader(string path, out SaveMetadata meta)
    {
        meta = null!;
        try
        {
            if (!File.Exists(path)) return false;
            var bytes = File.ReadAllBytes(path);
            // A gzip file is proven whole by its header and length trailer; any other file has no
            // trailer, so it keeps the full check.
            meta = Save.IsGzip(bytes) ? Save.ReadHeader(bytes) : Save.Deserialize(bytes).Metadata;
            return true;
        }
        catch (Exception e) when (e is InvalidDataException or JsonException or ArgumentException
            or InvalidOperationException or KeyNotFoundException or FormatException or IOException
            or UnauthorizedAccessException or NotSupportedException)
        {
            return false;
        }
    }

    // Listing reads headers only; a damaged file with a good spare is listed from the spare (C11).
    private static bool TryListSlot(string slot, out SaveMetadata meta) =>
        TryReadHeader(SlotPath(slot), out meta) || TryReadHeader(SlotPath(slot) + ".bak", out meta);

    /// <summary>Writes a slot through a temp file, keeping the previous file as .bak. The bytes are built
    /// on the main thread; the file write runs in the background, one at a time. "autosave" writes the
    /// next of this campaign's own three autosaves.</summary>
    public Dictionary SaveGame(string slot, string label)
    {
        if (!IsAllowedSlot(slot))
            return new Dictionary { ["ok"] = false, ["why"] = "That slot name is not allowed." };
        try
        {
            Settle();
            if (_failed) return SaveFail(Tr("END_BROKEN_SAVE"));  // never overwrite a good save
            if (slot == "autosave" && _state.T == 0) return SaveFail(Tr("UI_SAVE_NO_MONTH"));
            var automatic = slot == "autosave";
            WaitForSaveWrite();  // a save, load, delete or list never runs beside a running write
            Directory.CreateDirectory(SavesPath);
            if (automatic) slot = NextAutosaveSlot();
            var bytes = Save.Serialize(_state, slot, label, _campaignId);
            lock (_writeGate) _pendingWrite = Task.Run(() => WriteSaveFile(bytes, SlotPath(slot), automatic));
            if (automatic) _dirty = false;
            return new Dictionary { ["ok"] = true, ["why"] = "" };
        }
        catch (InvalidDataException ex) { return SaveFail(ex.Message); }
        catch (ArgumentException ex) { return SaveFail(ex.Message); }
        catch (IOException ex) { return SaveFail(ex.Message); }
        catch (UnauthorizedAccessException ex) { return SaveFail(ex.Message); }
        catch (NotSupportedException ex) { return SaveFail(ex.Message); }
    }

    /// <summary>The file half of a save, off the main thread: only the finished bytes and their path
    /// cross over. A failed write still gives its warning.</summary>
    private static void WriteSaveFile(byte[] bytes, string path, bool automatic)
    {
        var tmp = path + ".tmp";
        try
        {
            using (var file = File.Create(tmp))
            {
                file.Write(bytes);
                file.Flush(flushToDisk: true);
            }
            // A damaged or unreadable file must not replace the good spare.
            if (TryReadHeader(path, out _)) File.Copy(path, path + ".bak", overwrite: true);
            File.Move(tmp, path, overwrite: true);
        }
        catch (Exception e) when (e is InvalidDataException or ArgumentException or IOException
            or UnauthorizedAccessException or NotSupportedException)
        {
            GD.PushWarning((automatic ? "Autosave failed: " : "Save write failed: ") + e.Message);
        }
        finally
        {
            if (File.Exists(tmp)) File.Delete(tmp);  // a failed write leaves nothing behind
        }
    }

    /// <summary>Waits for the background write, if one is still running, so no reader sees or cuts a
    /// half-written file. App pause, window close and leaving the tree finish it before returning.</summary>
    private void WaitForSaveWrite()
    {
        Task? pending;
        lock (_writeGate) pending = _pendingWrite;
        if (pending is null) return;
        try { pending.Wait(); }
        catch (AggregateException error) { GD.PushWarning("Save write crashed: " + error.GetBaseException().Message); }
    }

    /// <summary>Loads a slot, falling back to .bak when the main file cannot be read. The campaign being
    /// left is autosaved first.</summary>
    public Dictionary LoadGame(string slot)
    {
        if (!IsAllowedSlot(slot))
            return LoadFail("That slot name is not allowed.");
        WaitForSaveWrite();
        if (!TryLoadSlot(slot, out var loaded))
            return LoadFail("This save cannot be read.");
        DropMonth();
        var unsaved = _dirty;
        _keepSlot = slot;
        Autosave();
        _keepSlot = "";
        _state = loaded.State;
        var meta = loaded.Metadata;
        var campaign = CampaignOf(meta);
        _campaignId = IsPassed(campaign, meta) ? NewCampaignId() : campaign;
        _loadedSlot = slot;
        // If the game just left had to be saved, it is now the newest: leaving again saves this one over it.
        _dirty = unsaved;
        _campaign = new CommandBridge(_state);
        ResetEnding();
        return new Dictionary { ["ok"] = true, ["why"] = "", ["view"] = GetCampaignView() };
    }

    /// <summary>Lists save slots newest first. A damaged file with a good spare is listed from the spare;
    /// with neither readable it is listed with broken = true. "auto" marks autosaves and "current" the
    /// saves of the campaign now in memory.</summary>
    public Godot.Collections.Array ListSaves()
    {
        var result = new Godot.Collections.Array();
        WaitForSaveWrite();
        if (!Directory.Exists(SavesPath))
            return result;
        var entries = new List<(string SavedAt, Dictionary Row)>();
        foreach (var file in Directory.GetFiles(SavesPath, "*.lcsave"))
        {
            var slot = Path.GetFileNameWithoutExtension(file);
            if (!IsAllowedSlot(slot))
                continue;
            var automatic = slot == "autosave" || IsOwnAutosaveName(slot);
            if (TryListSlot(slot, out var meta))
            {
                entries.Add((meta.SavedAtUtc, new Dictionary
                {
                    ["slot"] = slot, ["label"] = meta.Label, ["year"] = meta.Year, ["month"] = meta.Month,
                    ["player"] = meta.Player, ["savedAtUtc"] = meta.SavedAtUtc,
                    ["auto"] = automatic, ["current"] = CampaignOf(meta) == _campaignId || slot == _loadedSlot,
                }));
            }
            else
            {
                entries.Add(("", new Dictionary
                {
                    ["slot"] = slot, ["label"] = "", ["year"] = 0, ["month"] = 0,
                    ["player"] = "", ["savedAtUtc"] = "", ["broken"] = true,
                    ["auto"] = automatic, ["current"] = false,
                }));
            }
        }
        entries.Sort((a, b) =>
        {
            if (a.SavedAt.Length == 0) return b.SavedAt.Length == 0 ? 0 : 1;
            if (b.SavedAt.Length == 0) return -1;
            return string.CompareOrdinal(b.SavedAt, a.SavedAt);
        });
        foreach (var entry in entries) result.Add(entry.Row);
        return result;
    }

    /// <summary>Deletes a slot and its tmp/bak files; unknown slot names are refused.</summary>
    public bool DeleteSave(string slot)
    {
        if (!IsAllowedSlot(slot))
            return false;
        WaitForSaveWrite();
        var path = SlotPath(slot);
        var removed = false;
        foreach (var target in new[] { path, path + ".bak", path + ".tmp" })
        {
            if (!File.Exists(target)) continue;
            try
            {
                File.Delete(target);
                removed = true;
            }
            catch (IOException ex) { GD.PushWarning("Save delete failed: " + ex.Message); }
            catch (UnauthorizedAccessException ex) { GD.PushWarning("Save delete failed: " + ex.Message); }
        }
        if (removed) _dirty = true;  // the deleted file may have been the only copy of this campaign
        return removed;
    }

    /// <summary>Autosaves on app pause or window close, with the write finished before it returns.</summary>
    public override void _Notification(int what)
    {
        if (what == NotificationApplicationPaused || what == NotificationWMCloseRequest)
        {
            Autosave();
            WaitForSaveWrite();
        }
    }

    /// <summary>The automatic autosave: the first month, a new year, a pause, closing, leaving for the main
    /// menu, or before another game is started or loaded. A game
    /// with no month played writes none, and neither does one with nothing changed since the last.</summary>
    public void Autosave()
    {
        if (_state == null) return;
        Settle();
        if (_failed || _state.T == 0 || !_dirty) return;
        var result = SaveGame("autosave", "Autosave");
        if (!result["ok"].AsBool())
            GD.PushWarning("Autosave failed: " + result["why"].AsString());
    }

    private static bool TryLoadSlot(string slot, out LoadedSave loaded) =>
        TryLoadFile(SlotPath(slot), out loaded) || TryLoadFile(SlotPath(slot) + ".bak", out loaded);

    private static bool TryLoadFile(string path, out LoadedSave loaded)
    {
        loaded = null!;
        if (!File.Exists(path))
            return false;
        try
        {
            loaded = Save.Deserialize(File.ReadAllBytes(path));
            return true;
        }
        catch (InvalidDataException) { return false; }
        catch (JsonException) { return false; }
        catch (ArgumentException) { return false; }
        catch (InvalidOperationException) { return false; }
        catch (KeyNotFoundException) { return false; }
        catch (FormatException) { return false; }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
        catch (NotSupportedException) { return false; }
    }

    private static Dictionary SaveFail(string why) => new() { ["ok"] = false, ["why"] = why };

    private static Dictionary LoadFail(string why) =>
        new() { ["ok"] = false, ["why"] = why, ["view"] = new Dictionary() };
}
