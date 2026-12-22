#nullable enable
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>B534: pin the current behaviour of ProgrammeMonth (automatic starts and monthly programme effects).</summary>
public sealed class ProgrammeMonthTests
{
    private static JsObject Country(string tag, string name, bool alive = true, JsObject? prog = null)
    {
        var country = new JsObject
        {
            ["tag"] = tag, ["n"] = name, ["alive"] = alive, ["ai"] = false,
            ["tr"] = 250.0, ["rel"] = new JsObject(),
        };
        if (prog is not null) country["prog"] = prog;
        return country;
    }

    private static JsObject Programme(JsObject flags) => new()
    {
        ["phase"] = 0.0, ["start"] = 0.0, ["momentum"] = 50.0, ["support"] = new JsObject(),
        ["flags"] = flags, ["stall"] = 0.0, ["done"] = "", ["hist"] = new List<object?>(),
    };

    private static State MakeState(double t, params JsObject[] countries)
    {
        var nations = new JsObject();
        foreach (var country in countries) nations[Js.Str(country.Get("tag"))] = country;
        return new State(new JsObject
        {
            ["t"] = t, ["seed"] = 7.0, ["player"] = null, ["price"] = new JsObject(),
            ["msgs"] = new List<object?>(), ["log"] = new List<object?>(),
            ["armies"] = new List<object?>(), ["wars"] = new List<object?>(),
            ["ev"] = new JsObject(), ["gp"] = new List<object?>(), ["c"] = nations, ["prov"] = new JsObject(),
        });
    }

    private static void AddProvince(State state, string id, string owner, params JsObject[] pops)
    {
        state.Prov[id] = new JsObject
        {
            ["id"] = id, ["o"] = owner, ["ctl"] = owner,
            ["pops"] = new List<object?>(pops),
        };
        state.RebuildPList();
    }

    private static JsObject Pop(string culture, double militancy) => new()
    {
        ["c"] = culture, ["t"] = NationTags.FarPop, ["mil"] = militancy,
    };

    private static List<object?> Msgs(State state) => (List<object?>)state.G["msgs"]!;

    [Fact]
    public void RunStartsAutoProgrammeForLeanSponsorOnlyWhenAlive()
    {
        var ott = NationTags.Of("Ottoman Empire");
        var fra = NationTags.Of("France");
        var live = MakeState(10, Country(ott, "Ottoman Empire"), Country(fra, "France"));
        ProgrammeMonth.Run(live);
        var ottCountry = Helpers.C(live, ott)!;
        var prog = Assert.IsType<JsObject>(ottCountry["prog"]);
        var tanzimat = Assert.IsType<JsObject>(prog["tanzimat"]);
        Assert.Equal(0.0, Js.Num(tanzimat.Get("phase")));
        Assert.Equal(10.0, Js.Num(tanzimat.Get("start")));
        Assert.Equal(50.0, Js.Num(tanzimat.Get("momentum")));
        Assert.Equal(0.0, Js.Num(tanzimat.Get("stall")));
        Assert.Equal("", Js.Str(tanzimat.Get("done")));
        Assert.Empty((List<object?>)tanzimat["hist"]!);
        var defs = (JsObject)Tables.Get("PROGRAMMES");
        var groups = (JsObject)((JsObject)defs["tanzimat"]!).Get("groups")!;
        var support = (JsObject)tanzimat["support"]!;
        Assert.Equal(groups.Count, support.Count);
        foreach (var (key, value) in groups) Assert.Equal(Js.Num(value), Js.Num(support.Get(key)));
        Assert.Equal(0, ((JsObject)Helpers.C(live, fra)!["prog"]!).Count);

        var dead = MakeState(10, Country(ott, "Ottoman Empire", alive: false));
        ProgrammeMonth.Run(dead);
        Assert.False(Js.Truthy(Helpers.C(dead, ott)!.Get("prog")));
    }

    [Fact]
    public void RunGrantsPatronGuaranteeAtMilitancyAndRelationThresholdsAndRemovesBelowFour()
    {
        var ott = NationTags.Of("Ottoman Empire");
        var rus = NationTags.Of("Russia");
        var russia = Country(rus, "Russia");
        ((JsObject)russia["rel"]!)[ott] = -20.0;
        var ottoman = Country(ott, "Ottoman Empire");
        var s = MakeState(10, ottoman, russia);
        s.G["gp"] = new List<object?> { rus };
        AddProvince(s, "P1", ott, Pop("greek", 7.0));
        ProgrammeMonth.Run(s);
        var programme = (JsObject)((JsObject)ottoman["prog"]!)["tanzimat"]!;
        var flags = (JsObject)programme["flags"]!;
        var guar = (JsObject)flags["guar"]!;
        Assert.False(Js.Truthy(guar.Get("greek")));
        Assert.Empty(Msgs(s));

        ((JsObject)russia["rel"]!)[ott] = -21.0;
        ProgrammeMonth.Run(s);
        Assert.Equal(rus, Js.Str(guar.Get("greek")));
        var msg = Assert.Single(Msgs(s));
        Assert.Equal("Russia takes up the cause of the greek community in Ottoman Empire.",
            Js.Str(((JsObject)msg!).Get("txt")));
        Assert.Equal("diplomacy", Js.Str(((JsObject)msg!).Get("cat")));

        ((JsObject)((List<object?>)Helpers.P(s, "P1")!["pops"]!)[0]!)["mil"] = 3.0;
        ProgrammeMonth.Run(s);
        Assert.False(Js.Truthy(guar.Get("greek")));
        Assert.Single(Msgs(s));
    }

    [Fact]
    public void RunDeductsDiplomaticShareAndAddsTaxGainWhenItEnds()
    {
        var ott = NationTags.Of("Ottoman Empire");
        var flags = new JsObject
        {
            ["dip"] = new JsObject { ["until"] = 50.0, ["rate"] = .1 },
            ["taxGain"] = .2,
        };
        var country = Country(ott, "Ottoman Empire", prog: new JsObject { ["tanzimat"] = Programme(flags) });
        country["stat"] = new JsObject { ["inc"] = 1000.0, ["tariffs"] = 0.0 };
        country["gwx"] = new JsObject { ["tax"] = .1 };
        var s = MakeState(10, country);
        ProgrammeMonth.Run(s);
        Assert.Equal(150.0, Js.Num(country.Get("tr")));
        Assert.True(flags.Get("dip") is JsObject);

        country["tr"] = 50.0;
        flags["dip"] = new JsObject { ["until"] = 50.0, ["rate"] = .1 };
        ProgrammeMonth.Run(s);
        Assert.Equal(0.0, Js.Num(country.Get("tr")));

        country["tr"] = 100.0;
        s.G["t"] = 50.0;
        ProgrammeMonth.Run(s);
        Assert.Equal(100.0, Js.Num(country.Get("tr")));
        Assert.Equal(.1 + .2, Js.Num(((JsObject)country["gwx"]!).Get("tax")));
        Assert.Equal(0.0, Js.Num(flags.Get("dip")));
        Assert.Equal(0.0, Js.Num(flags.Get("taxGain")));
    }

    [Fact]
    public void RunSetsDebtAdministrationAndDeductsCustomsFor240Months()
    {
        var ott = NationTags.Of("Ottoman Empire");
        var flags = new JsObject { ["guar"] = new JsObject(), ["loanT"] = 20.0 };
        var country = Country(ott, "Ottoman Empire", prog: new JsObject { ["tanzimat"] = Programme(flags) });
        country["dflt"] = new JsObject { ["t"] = 25.0 };
        country["stat"] = new JsObject { ["inc"] = 1000.0, ["tariffs"] = 100.0 };
        country["tr"] = 100.0;
        var s = MakeState(30, country);
        ProgrammeMonth.Run(s);
        Assert.Equal(30.0, Js.Num(flags.Get("admin")));
        Assert.Equal(70.0, Js.Num(country.Get("tr")));
        var msg = Assert.Single(Msgs(s));
        Assert.Equal("Creditors take a share of Ottoman Empire's customs: a debt administration is set up.",
            Js.Str(((JsObject)msg!).Get("txt")));

        s.G["t"] = 270.0;
        country["tr"] = 100.0;
        ProgrammeMonth.Run(s);
        Assert.Equal(100.0, Js.Num(country.Get("tr")));
        Assert.Single(Msgs(s));
    }
}
