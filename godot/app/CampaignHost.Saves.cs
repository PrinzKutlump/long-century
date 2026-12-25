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
    private static readonly HashSet<string> AllowedSlots = new() { "autosave", "slot_1", "slot_2", "slot_3" };

    private static string SavesPath => ProjectSettings.GlobalizePath(SavesFolder);

    private static string SlotPath(string slot) => Path.Combine(SavesPath, slot + ".lcsave");

    /// <summary>Writes a slot through a temp file, keeping the previous file as .bak.</summary>
    public Dictionary SaveGame(string slot, string label)
    {
        if (!AllowedSlots.Contains(slot))
            return new Dictionary { ["ok"] = false, ["why"] = "That slot name is not allowed." };
        try
        {
            Settle();
            if (_failed) return SaveFail(Tr("END_BROKEN_SAVE"));  // never overwrite a good save
            var bytes = Save.Serialize(_state, slot, label);
            Directory.CreateDirectory(SavesPath);
            var path = SlotPath(slot);
            var tmp = path + ".tmp";
            File.WriteAllBytes(tmp, bytes);
            if (File.Exists(path))
                File.Copy(path, path + ".bak", overwrite: true);
            File.Move(tmp, path, overwrite: true);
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
        if (!AllowedSlots.Contains(slot))
            return LoadFail("That slot name is not allowed.");
        var path = SlotPath(slot);
        if (!TryLoadFile(path, out var loaded) && !TryLoadFile(path + ".bak", out loaded))
            return LoadFail("This save cannot be read.");
        DropMonth();
        _state = loaded.State;
        _campaign = new CommandBridge(_state);
        ResetEnding();
        return new Dictionary { ["ok"] = true, ["why"] = "", ["view"] = GetCampaignView() };
    }

    /// <summary>Lists save slots newest first; unreadable files are listed with broken = true.</summary>
    public Godot.Collections.Array ListSaves()
    {
        var result = new Godot.Collections.Array();
        if (!Directory.Exists(SavesPath))
            return result;
        var entries = new List<(string SavedAt, Dictionary Row)>();
        foreach (var file in Directory.GetFiles(SavesPath, "*.lcsave"))
        {
            var slot = Path.GetFileNameWithoutExtension(file);
            if (!AllowedSlots.Contains(slot))
                continue;
            if (TryLoadFile(file, out var loaded))
            {
                var meta = loaded.Metadata;
                entries.Add((meta.SavedAtUtc, new Dictionary
                {
                    ["slot"] = slot, ["label"] = meta.Label, ["year"] = meta.Year, ["month"] = meta.Month,
                    ["player"] = meta.Player, ["savedAtUtc"] = meta.SavedAtUtc,
                }));
            }
            else
            {
                entries.Add(("", new Dictionary
                {
                    ["slot"] = slot, ["label"] = "", ["year"] = 0, ["month"] = 0,
                    ["player"] = "", ["savedAtUtc"] = "", ["broken"] = true,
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
        if (!AllowedSlots.Contains(slot))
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

    /// <summary>Autosaves on app pause or window close once at least one month has passed.</summary>
    public override void _Notification(int what)
    {
        if (what != NotificationApplicationPaused && what != NotificationWMCloseRequest)
            return;
        if (_state == null) return;
        Settle();
        if (!_failed && _state.T > 0)
            Autosave();
    }

    private void Autosave()
    {
        var result = SaveGame("autosave", "Autosave");
        if (!result["ok"].AsBool())
            GD.PushWarning("Autosave failed: " + result["why"].AsString());
    }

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
