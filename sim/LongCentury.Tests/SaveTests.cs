using System;
using System.IO;
using System.Text;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public class SaveTests
{
    private static string TempSaveDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "lc_save_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static State MakeState(string player, double t = 1200.0) => new(new JsObject
    {
        ["t"] = t,
        ["seed"] = 7.0,
        ["player"] = player,
        ["prov"] = new JsObject
        {
            ["A"] = new JsObject { ["o"] = player, ["pop"] = 100000.0 },
            ["B"] = new JsObject { ["o"] = "FRA", ["pop"] = 50000.0 },
        },
        ["c"] = new JsObject(),
        ["q"] = new JsObject(),
    });

    [Fact]
    public void SaveAndLoad_PreservesStateHashAndMeetsSpeedBudget()
    {
        var dir = TempSaveDir();
        try
        {
            var store = new SaveStore(dir);
            var state = MakeState("OTT", 1200.0);
            var beforeHash = Save.ComputeHash(state);

            var meta = store.SaveSlot("slot1", state, "Ottoman 1836");
            Assert.True(meta.ElapsedMs <= 300.0, $"Save took {meta.ElapsedMs:F1} ms (budget 300 ms)");
            Assert.True(meta.ByteSize > 0);
            Assert.Equal(beforeHash, meta.Hash);

            var loaded = store.LoadSlot("slot1");
            Assert.True(loaded.Metadata.ElapsedMs <= 3000.0, $"Load took {loaded.Metadata.ElapsedMs:F1} ms (budget 3000 ms)");
            Assert.Equal(beforeHash, Save.ComputeHash(loaded.State));
            Assert.Equal("Ottoman 1836", loaded.Metadata.Label);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void AutosaveAndListAndDelete_WorkOffline()
    {
        var dir = TempSaveDir();
        try
        {
            var store = new SaveStore(dir);
            var state = MakeState("GBR");
            store.Autosave(state);
            store.SaveSlot("slot2", state, "Britain Campaign");

            var slots = store.ListSlots();
            Assert.Equal(2, slots.Count);
            Assert.Contains(slots, s => s.SlotId == Save.AutosaveSlotId);
            Assert.Contains(slots, s => s.SlotId == "slot2");

            Assert.True(store.DeleteSlot("slot2"));
            Assert.Single(store.ListSlots());
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void LegacyJsSave_IsRejected()
    {
        var legacyJson = Encoding.UTF8.GetBytes("{\"saveSchema\":3,\"ruleset\":\"classic\",\"t\":0}");
        Assert.Throws<InvalidDataException>(() => Save.Deserialize(legacyJson));
    }

    [Fact]
    public void Sec1Validation_RejectsTraversalAndControlCharsAndTampering()
    {
        Assert.Throws<ArgumentException>(() => Save.ValidateSlotId("../escape"));
        Assert.Throws<ArgumentException>(() => Save.ValidateSlotId("bad/slot"));
        Assert.Throws<InvalidDataException>(() => Save.ValidateText("bad\u0007label", "label"));
        Assert.Throws<InvalidDataException>(() => Save.ValidateText(new string('a', 65), "label"));

        var state = MakeState("FRA");
        var bytes = Save.Serialize(state, "slot1", "France");
        bytes[^1] ^= 0xFF;
        Assert.ThrowsAny<Exception>(() => Save.Deserialize(bytes));
    }
}
