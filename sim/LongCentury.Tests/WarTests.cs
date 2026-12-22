#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>Unit tests pinning the current behaviour of War.cs war lookups, sides and hostility.</summary>
public sealed class WarTests
{
    private static State Fixture()
    {
        var g = (JsObject)Canon.Parse("""
            {"wars":[
              {"id":"w1","att":["alpha","ally"],"def":["beta","betaAlly"]},
              {"id":"w2","att":["beta"],"def":["gamma"]},
              {"id":"w3","att":["alpha","delta"],"def":["alpha"]},
              {"id":7,"att":["alpha"],"def":["beta"]}
            ],"c":{
              "alpha":{"war":["w1","w3",7]},
              "ally":{"war":["w1"]},
              "beta":{"war":["w1","w2"]},
              "betaAlly":{"war":["w1"]},
              "gamma":{"war":["w2"]},
              "delta":{"war":["w3"]},
              "epsilon":{"war":[]}
            }}
            """)!;
        return new State(g);
    }

    [Fact]
    public void WarOfFindsWarsByStrictIdAndReturnsNull()
    {
        var state = Fixture();
        var wars = (List<object?>)state.G["wars"]!;
        Assert.Same(wars[1], War.WarOf(state, "w2"));
        Assert.Same(wars[3], War.WarOf(state, 7.0));
        Assert.Null(War.WarOf(state, "7"));
        Assert.Null(War.WarOf(state, "W1"));
        Assert.Null(War.WarOf(state, "absent"));
        Assert.Null(War.WarOf(state, null));
    }

    [Fact]
    public void WarSideReportsAttackerDefenderAndNeither()
    {
        var state = Fixture();
        Assert.Equal(1, War.WarSide(state, "w1", "alpha"));
        Assert.Equal(1, War.WarSide(state, "w1", "ally"));
        Assert.Equal(2, War.WarSide(state, "w1", "beta"));
        Assert.Equal(2, War.WarSide(state, "w1", "betaAlly"));
        Assert.Equal(0, War.WarSide(state, "w1", "gamma"));
        Assert.Equal(0, War.WarSide(state, "w1", "epsilon"));
        Assert.Equal(0, War.WarSide(state, "w1", "ALPHA"));
        Assert.Equal(0, War.WarSide(state, "missing", "alpha"));
        Assert.Equal(0, War.WarSide(state, 7.0, "gamma"));
        Assert.Equal(2, War.WarSide(state, 7.0, "beta"));
        Assert.Equal(1, War.WarSide(state, "w3", "alpha")); // in both sides: attacker checked first
    }

    [Fact]
    public void HostileHandlesRebelsMissingNationsAndSharedWarSides()
    {
        var state = Fixture();
        var rebels = War.Ids.Reb;
        Assert.False(War.Hostile(state, "alpha", "alpha"));
        Assert.False(War.Hostile(state, rebels, rebels)); // same tag checked before rebels
        Assert.True(War.Hostile(state, rebels, "alpha"));
        Assert.True(War.Hostile(state, "alpha", rebels));

        Assert.True(War.Hostile(state, "alpha", "beta"));
        Assert.True(War.Hostile(state, "beta", "alpha"));
        Assert.True(War.Hostile(state, "beta", "gamma"));
        Assert.False(War.Hostile(state, "alpha", "ally"));
        Assert.False(War.Hostile(state, "beta", "betaAlly"));
        Assert.False(War.Hostile(state, "alpha", "delta"));
        Assert.False(War.Hostile(state, "alpha", "gamma"));
        Assert.False(War.Hostile(state, "alpha", "epsilon"));
        Assert.False(War.Hostile(state, "alpha", "missing"));
        Assert.False(War.Hostile(state, "missing", "alpha"));
    }

    [Fact]
    public void IdsAreReadFromDataTablesAndRebelsAreNotANation()
    {
        var world = (JsObject)Tables.Get("WORLD");
        var nats = ((List<object?>)world["nats"]!).Cast<JsObject>().ToList();
        var provs = ((List<object?>)world["provs"]!).Cast<JsObject>().ToList();
        string Tag(string name) => (string)nats.Single(row => (string)row.Get("n")! == name).Get("tag")!;
        string Prov(string name) => (string)provs.Single(row => (string)row.Get("n")! == name).Get("id")!;
        string Label(string table, string name) =>
            ((JsObject)Tables.Get(table)).Single(pair => pair.Value is JsObject row && (string)row.Get("n")! == name).Key;

        Assert.Equal(Tag("Switzerland"), War.Ids.Swi);
        Assert.Equal(Tag("Japan"), War.Ids.Jap);
        Assert.Equal(Tag("Serbia"), War.Ids.Ser);
        Assert.Equal(Tag("Russia"), War.Ids.Rus);
        Assert.Equal(Tag("Hanover"), War.Ids.Han);
        Assert.Equal(Tag("Bavaria"), War.Ids.Bav);
        Assert.Equal(Tag("Saxony"), War.Ids.Sax);
        Assert.Equal(Tag("Württemberg-Baden"), War.Ids.Wur);
        Assert.Equal(Label("PTYPES", "Clergy"), War.Ids.Cle);
        Assert.Equal(Label("IDEOS", "Liberal"), War.Ids.Lib);
        Assert.Equal(Label("IDEOS", "Reactionary"), War.Ids.Rea);
        Assert.Equal(Prov("Senegambia"), War.Ids.Sen);
        Assert.Equal(Prov("The Gold Coast"), War.Ids.Gld);
        Assert.Equal(Prov("The Niger Delta"), War.Ids.Lag);
        Assert.Equal(Prov("The Congo"), War.Ids.Cgo);
        Assert.Equal(Prov("The Great Lakes"), War.Ids.Ken);
        Assert.Equal(Prov("The Horn"), War.Ids.Mog);
        Assert.Equal(new string(new[] { 'R', 'E', 'B' }), War.Ids.Reb);
        Assert.DoesNotContain(War.Ids.Reb, nats.Select(row => (string)row.Get("tag")!));
        Assert.Equal("BLD", War.Ids.Bld);
    }
}
