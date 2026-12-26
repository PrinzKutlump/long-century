using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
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
    public void Save_RecordsBuildAndCampaign()
    {
        var meta = Save.Deserialize(Save.Serialize(MakeState("GBR"), "slot_1", "Britain", "0a1b2c3d")).Metadata;
        Assert.Equal("0a1b2c3d", meta.Campaign);
        Assert.Equal(Save.BuildId, meta.Build);
        Assert.NotEqual("", meta.Build);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("../../x1")]
    [InlineData("0A1B2C3D")]
    public void BadCampaignId_IsNotWritten(string? campaign)
    {
        var meta = Save.Deserialize(Save.Serialize(MakeState("GBR"), "slot_1", "Britain", campaign)).Metadata;
        Assert.Equal("", meta.Campaign);
    }

    [Fact]
    public void SaveFromBeforeBuildAndCampaign_StillLoads()
    {
        var state = MakeState("FRA");
        var json = JsonNode.Parse(Unzip(Save.Serialize(state, "autosave", "Autosave", "0a1b2c3d")))!.AsObject();
        json.Remove("build");
        json.Remove("campaign");

        var loaded = Save.Deserialize(Encoding.UTF8.GetBytes(json.ToJsonString()));

        Assert.Equal("", loaded.Metadata.Build);
        Assert.Equal("", loaded.Metadata.Campaign);
        Assert.Equal(Save.ComputeHash(state), Save.ComputeHash(loaded.State));
    }

    [Fact]
    public void IsIntact_RejectsCutAndEmptyFiles()
    {
        var bytes = Save.Serialize(MakeState("FRA"), "slot_1", "France");
        Assert.True(Save.IsIntact(bytes));
        Assert.False(Save.IsIntact(bytes[..(bytes.Length / 2)]));
        Assert.False(Save.IsIntact(Array.Empty<byte>()));
    }

    [Fact]
    public void ReadHeader_GivesTheSameMetadataAsDeserialize()
    {
        var bytes = Save.Serialize(MakeState("GBR", 1234.0), "slot_1", "Britain 5", "0a1b2c3d");
        var meta = Save.Deserialize(bytes).Metadata;
        Assert.Equal(meta with { ElapsedMs = 0 }, Save.ReadHeader(bytes));
    }

    [Fact]
    public void ReadHeader_RejectsCutChangedAndWrongMagic()
    {
        var bytes = Save.Serialize(MakeState("FRA"), "slot_1", "France");
        // Cut in half: the header is whole, the gzip length trailer says so.
        Assert.Throws<InvalidDataException>(() => Save.ReadHeader(bytes[..(bytes.Length / 2)]));
        var changed = (byte[])bytes.Clone();
        changed[changed.Length / 2] ^= 0xFF;
        Assert.Throws<InvalidDataException>(() => Save.ReadHeader(changed));
        var json = JsonNode.Parse(Unzip(bytes))!.AsObject();
        json["magic"] = "LCGD9";
        Assert.Throws<InvalidDataException>(() => Save.ReadHeader(Zip(json.ToJsonString())));
    }

    private static byte[] Zip(string json)
    {
        using var output = new MemoryStream();
        using (var gz = new GZipStream(output, CompressionLevel.Fastest, leaveOpen: true))
            gz.Write(Encoding.UTF8.GetBytes(json));
        return output.ToArray();
    }

    private static string Unzip(byte[] bytes)
    {
        using var reader = new StreamReader(new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress));
        return reader.ReadToEnd();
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
