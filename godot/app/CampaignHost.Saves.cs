#nullable enable
using Godot;
using Godot.Collections;
using LongCentury.Sim;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

/// <summary>PLAY6a (#2086): save slots, load fallback, listing, deletion and autosave for CampaignHost.</summary>
public partial class CampaignHost
{
    private const string SavesFolder = "user://saves";
    private const int AutosavesPerCampaign = 3;
    // "autosave" is the single autosave of older builds: still listed and loaded, never written again.
    private static readonly HashSet<string> FixedSlots = new() { "autosave", "slot_1", "slot_2", "slot_3" };

    private string _campaignId = NewCampaignId();
    private bool _dirty;  // something changed since this campaign was started, loaded or last autosaved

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

    // The three are taken in turn: an unused one first, then the one written longest ago.
    private string NextAutosaveSlot()
    {
        var next = "";
        var oldest = DateTime.MaxValue;
        for (var number = 1; number <= AutosavesPerCampaign; number++)
        {
            var slot = AutosaveSlot(_campaignId, number);
            if (!File.Exists(SlotPath(slot))) return slot;
            var written = File.GetLastWriteTimeUtc(SlotPath(slot));
            if (written >= oldest) continue;
            oldest = written;
            next = slot;
        }
        return next;
    }

    // "autosave" as a slot to load means this campaign's newest one that can be read.
    private string NewestAutosaveSlot()
    {
        var newest = "autosave";
        var savedAt = "";
        for (var number = 1; number <= AutosavesPerCampaign; number++)
        {
            var slot = AutosaveSlot(_campaignId, number);
            if (!TryLoadSlot(slot, out var loaded) ||
                string.CompareOrdinal(loaded.Metadata.SavedAtUtc, savedAt) <= 0) continue;
            savedAt = loaded.Metadata.SavedAtUtc;
            newest = slot;
        }
        return newest;
    }

    /// <summary>Writes a slot through a temp file, keeping the previous file as .bak.
    /// "autosave" writes the next of this campaign's own three autosaves.</summary>
    public Dictionary SaveGame(string slot, string label)
    {
        if (!IsAllowedSlot(slot))
            return new Dictionary { ["ok"] = false, ["why"] = "That slot name is not allowed." };
        try
        {
            Settle();
            if (_failed) return SaveFail(Tr("END_BROKEN_SAVE"));  // never overwrite a good save
            var automatic = slot == "autosave";
            Directory.CreateDirectory(SavesPath);
            if (automatic) slot = NextAutosaveSlot();
            var bytes = Save.Serialize(_state, slot, label, _campaignId);
            var path = SlotPath(slot);
            var tmp = path + ".tmp";
            using (var file = File.Create(tmp))
            {
                file.Write(bytes);
                file.Flush(flushToDisk: true);
            }
            // A damaged file must not replace the good spare.
            if (File.Exists(path) && Save.IsIntact(File.ReadAllBytes(path)))
                File.Copy(path, path + ".bak", overwrite: true);
            File.Move(tmp, path, overwrite: true);
            if (automatic) _dirty = false;
            return new Dictionary { ["ok"] = true, ["why"] = "" };
        }
        catch (InvalidDataException ex) { return SaveFail(ex.Message); }
        catch (ArgumentException ex) { return SaveFail(ex.Message); }
        catch (IOException ex) { return SaveFail(ex.Message); }
        catch (UnauthorizedAccessException ex) { return SaveFail(ex.Message); }
        catch (NotSupportedException ex) { return SaveFail(ex.Message); }
    }

    /// <summary>Loads a slot, falling back to .bak when the main file cannot be read.</summary>
    public Dictionary LoadGame(string slot)
    {
        if (!IsAllowedSlot(slot))
            return LoadFail("That slot name is not allowed.");
        if (slot == "autosave") slot = NewestAutosaveSlot();
        if (!TryLoadSlot(slot, out var loaded))
            return LoadFail("This save cannot be read.");
        DropMonth();
        _state = loaded.State;
        _campaignId = CampaignOf(loaded.Metadata);
        _dirty = false;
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
        if (!Directory.Exists(SavesPath))
            return result;
        var entries = new List<(string SavedAt, Dictionary Row)>();
        foreach (var file in Directory.GetFiles(SavesPath, "*.lcsave"))
        {
            var slot = Path.GetFileNameWithoutExtension(file);
            if (!IsAllowedSlot(slot))
                continue;
            var automatic = slot == "autosave" || IsOwnAutosaveName(slot);
            if (TryLoadSlot(slot, out var loaded))
            {
                var meta = loaded.Metadata;
                entries.Add((meta.SavedAtUtc, new Dictionary
                {
                    ["slot"] = slot, ["label"] = meta.Label, ["year"] = meta.Year, ["month"] = meta.Month,
                    ["player"] = meta.Player, ["savedAtUtc"] = meta.SavedAtUtc,
                    ["auto"] = automatic, ["current"] = CampaignOf(meta) == _campaignId,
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
        return removed;
    }

    /// <summary>Autosaves on app pause or window close.</summary>
    public override void _Notification(int what)
    {
        if (what == NotificationApplicationPaused || what == NotificationWMCloseRequest)
            Autosave();
    }

    /// <summary>The automatic autosave: a new year, a pause, closing, or leaving for the main menu. A game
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
