#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>Unit tests pinning the current behaviour of Data.cs (data table loader, decoder and encoder).</summary>
public sealed class DataTests
{
    private static string TempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "lc-data-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static string WriteFixture()
    {
        var dir = TempDir();
        File.WriteAllText(Path.Combine(dir, "index.json"), """
            {"tables":[
              {"name":"A","file":"a.js","kind":"array","out":"A.json"},
              {"name":"B","file":"b.js","kind":"map","out":"B.json"},
              {"name":"CONST","file":"c.js","kind":"constant","out":"CONST.json"}
            ]}
            """);
        File.WriteAllText(Path.Combine(dir, "A.json"),
            """
            [{"fn":{"$fn":"function (x) { return x + 1; }"},"inf":{"$num":"Infinity"},"ninf":{"$num":"-Infinity"},
              "nan":{"$num":"NaN"},"undef":{"$undef":1},"set":{"$set":[2,"x",2]},
              "map":{"$map":[["k",3],["z",null]]},"row":{"v":7},"same":{"$ref":"A/0/row"}}]
            """);
        File.WriteAllText(Path.Combine(dir, "B.json"), """{"$ref":"A/0/row"}""");
        File.WriteAllText(Path.Combine(dir, "constants.json"), """{"CONST":{"k":2,"list":[1,true,null]}}""");
        return dir;
    }

    [Fact]
    public void LoadReadsTablesAndConstantsInOrder()
    {
        var dir = WriteFixture();
        try
        {
            var data = Data.Load(dir);
            Assert.Equal(3, data.Tables.Count);
            Assert.Equal(new Data.Table("A", "a.js", "array", "A.json"), data.Tables[0]);
            Assert.Equal(new Data.Table("B", "b.js", "map", "B.json"), data.Tables[1]);
            Assert.Equal(new Data.Table("CONST", "c.js", "constant", "CONST.json"), data.Tables[2]);
            Assert.Equal(new[] { "A", "B", "CONST" }, data.Values.Keys.ToArray());
            Assert.Same(data.Values["A"], data["A"]);
            Assert.Equal(2.0, ((JsObject)data["CONST"]!)["k"]);
            Assert.Throws<KeyNotFoundException>(() => data["MISSING"]);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void DecodeKeepsSpecialExportFormsAndSharedRows()
    {
        var dir = WriteFixture();
        try
        {
            var data = Data.Load(dir);
            var row = (JsObject)((List<object?>)data["A"]!)[0]!;
            var fn = Assert.IsType<JsFunction>(row["fn"]);
            Assert.Equal("function (x) { return x + 1; }", fn.Source);
            Assert.Equal(double.PositiveInfinity, (double)row["inf"]!);
            Assert.Equal(double.NegativeInfinity, (double)row["ninf"]!);
            Assert.True(double.IsNaN((double)row["nan"]!));
            Assert.Same(JsUndefined.Value, row["undef"]);
            var set = Assert.IsType<JsSet>(row["set"]);
            Assert.Equal(new object?[] { 2.0, "x", 2.0 }, set.Items);
            Assert.True(set.Contains(2.0));
            Assert.True(set.Contains("x"));
            Assert.False(set.Contains("y"));
            var map = Assert.IsType<JsMap>(row["map"]);
            Assert.Equal(2, map.Pairs.Count);
            Assert.Equal("k", map.Pairs[0].Key);
            Assert.Equal(3.0, map.Pairs[0].Value);
            Assert.Equal("z", map.Pairs[1].Key);
            Assert.Null(map.Pairs[1].Value);
            var shared = Assert.IsType<JsObject>(row["row"]);
            Assert.Equal(7.0, shared["v"]);
            Assert.Same(shared, row["same"]);
            Assert.Same(shared, data["B"]);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void EncodeWritesSpecialFormsAndSharedReferences()
    {
        var dir = WriteFixture();
        try
        {
            var data = Data.Load(dir);
            var (files, constants) = data.Encode();
            Assert.Equal(new[] { "A.json", "B.json" }, files.Keys.ToArray());
            const string expectedA =
                "[{\"fn\":{\"$fn\":\"function (x) { return x + 1; }\"},\"inf\":{\"$num\":\"Infinity\"}," +
                "\"ninf\":{\"$num\":\"-Infinity\"},\"nan\":{\"$num\":\"NaN\"},\"undef\":{\"$undef\":1}," +
                "\"set\":{\"$set\":[2,\"x\",2]},\"map\":{\"$map\":[[\"k\",3],[\"z\",null]]},\"row\":{\"v\":7}," +
                "\"same\":{\"$ref\":\"A/0/row\"}}]";
            Assert.Equal(expectedA, Canon.Write(files["A.json"]));
            Assert.Equal("""{"$ref":"A/0/row"}""", Canon.Write(files["B.json"]));
            Assert.Equal("""{"CONST":{"k":2,"list":[1,true,null]}}""", Canon.Write(constants));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void FindExportDirWalksUpAndThrowsWhenAbsent()
    {
        var root = TempDir();
        var isolated = TempDir();
        try
        {
            var export = Path.Combine(root, "data", "game");
            Directory.CreateDirectory(export);
            File.WriteAllText(Path.Combine(export, "index.json"), "{}");
            var nested = Path.Combine(root, "a", "b");
            Directory.CreateDirectory(nested);
            Assert.Equal(Path.GetFullPath(export), Path.GetFullPath(Data.FindExportDir(nested)));

            var lonely = Path.Combine(isolated, "x");
            Directory.CreateDirectory(lonely);
            var error = Assert.Throws<DirectoryNotFoundException>(() => Data.FindExportDir(lonely));
            Assert.Equal("data/game not found above " + lonely, error.Message);
        }
        finally
        {
            Directory.Delete(root, true);
            Directory.Delete(isolated, true);
        }
    }

    [Fact]
    public void LoadEmbeddedReadsBundledTablesAndSharesRows()
    {
        var data = Data.LoadEmbedded();
        Assert.True(data.Tables.Count > 90);
        Assert.Equal("WORLD_PROVINCES_1", data.Tables[0].Name);
        Assert.Equal(5.0, data["MODEL_REV"]);
        Assert.IsType<JsSet>(data["MINE_GOODS"]);
        var world = (JsObject)data["WORLD"]!;
        Assert.Same(((List<object?>)data["WORLD_PROVINCES_1"]!)[0], ((List<object?>)world["provs"]!)[0]);
    }

    [Fact]
    public void BuildingDescriptionsArePlainPlayerText()
    {
        var data = Data.LoadEmbedded();
        var buildings = (JsObject)data["BLD"]!;
        var count = 0;
        foreach (var (key, value) in buildings)
        {
            var row = Assert.IsType<JsObject>(value);
            var text = Assert.IsType<string>(row["d"]);
            Assert.False(string.IsNullOrWhiteSpace(text), key + " has no description");
            Assert.False(text.Contains("Read by", StringComparison.Ordinal), key + " shows a Read by note");
            Assert.True(text.EndsWith(".", StringComparison.Ordinal), key + " does not end with a full stop");
            count++;
        }
        Assert.True(count > 0);
    }
}
