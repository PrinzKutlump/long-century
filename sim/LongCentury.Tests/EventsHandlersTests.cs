#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>B529: pin the current behaviour of Events.Handlers.cs handlers and readiness checks.</summary>
[Collection("Static event tables")]
public sealed class EventsHandlersTests
{
    private static string Nation(string name) => NationTags.Of(name);

    private static string ProvinceId(string name)
    {
        foreach (var row in ((List<object?>)((JsObject)Tables.Get("WORLD"))["provs"]!).Cast<JsObject>())
            if (Js.StrictEquals(row.Get("n"), name)) return Js.Str(row.Get("id"));
        throw new InvalidOperationException("No province " + name);
    }

    private static string Dormant(string name)
    {
        foreach (var row in Tables.List("DORMANT").Cast<List<object?>>())
            if (Js.StrictEquals(row[1], name)) return Js.Str(row[0]);
        throw new InvalidOperationException("No dormant nation " + name);
    }

    private static string FrontierLast() => Js.Str(((JsSet)Tables.Get("FRONTIER_C")).Items[^1]);

    private static JsObject Country(string tag, string gov = "abs", bool civ = true, string cap = "",
        bool alive = true, bool ai = true, string? sphere = null) => new()
    {
        ["tag"] = tag, ["n"] = tag, ["adj"] = "Test", ["col"] = "#fff", ["alive"] = alive,
        ["ai"] = ai, ["civ"] = civ, ["gov"] = gov, ["cap"] = cap, ["rel"] = new JsObject(),
        ["truce"] = new JsObject(), ["war"] = new List<object?>(), ["ally"] = new List<object?>(),
        ["acc"] = new List<object?>(), ["reforms"] = new JsObject(), ["tech"] = new JsObject(),
        ["lit"] = .5, ["pres"] = 10.0, ["tr"] = 100.0, ["sphere"] = sphere,
        ["stat"] = new JsObject { ["inc"] = 10.0 },
    };

    private static JsObject Province(string id, string? owner = null, double x = 0, double y = 0,
        params (string Kind, double Mil)[] pops)
    {
        var list = new List<object?>();
        foreach (var (kind, mil) in pops)
            list.Add(new JsObject { ["t"] = kind, ["c"] = "test", ["n"] = 100.0, ["mil"] = mil });
        return new JsObject
        {
            ["id"] = id, ["n"] = id, ["o"] = owner, ["ctl"] = owner,
            ["core"] = owner is null ? new List<object?>() : new List<object?> { owner },
            ["build"] = new List<object?>(), ["pop"] = 100.0, ["x"] = x, ["y"] = y,
            ["pops"] = list, ["f"] = "",
        };
    }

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

    private static void Add(State state, params JsObject[] provinces)
    {
        var map = (JsObject)state.G["prov"]!;
        foreach (var province in provinces) map[Js.Str(province.Get("id"))] = province;
        state.RebuildPList();
    }

    private static List<object?> Msgs(State state) => (List<object?>)state.G["msgs"]!;

    private static string Txt(State state, int index) => Js.Str(((JsObject)Msgs(state)[index]!).Get("txt"));

    private static int Units(JsObject army, string kind) => ((List<object?>)army["u"]!).Cast<JsObject>()
        .Count(unit => Js.Str(unit.Get("k")) == kind);

    [Fact]
    public void FamineHandlerSetsFamineOnlyWhenBritainOwnsIreland()
    {
        var gbr = Nation("United Kingdom");
        var ire = ProvinceId("Ireland");
        var s = MakeState(12, Country(gbr));
        Add(s, Province(ire, gbr));
        Assert.Null(Events.Handlers["famine"].Run(s));
        var famine = Assert.IsType<JsObject>(s.G.Get("famine"));
        Assert.Equal(ire, Js.Str(famine.Get("p")));
        Assert.Equal(72.0, Js.Num(famine.Get("until")));
        Assert.Single(Msgs(s));
        Assert.Equal("Potato blight: famine grips Ireland. Hundreds of thousands will die or leave.",
            Txt(s, 0));
        Assert.Equal("politics", Js.Str(((JsObject)Msgs(s)[0]!).Get("cat")));

        var other = MakeState(12, Country(gbr));
        Add(other, Province(ire));
        Assert.Null(Events.Handlers["famine"].Run(other));
        Assert.False(Js.Truthy(other.G.Get("famine")));
        Assert.Empty(Msgs(other));
    }

    [Fact]
    public void Year1848RaisesMilitancyInEligibleAbsoluteCapitals()
    {
        var gbr = Nation("United Kingdom");
        var fra = Nation("France");
        var s = MakeState(144, Country(gbr, gov: "abs", cap: "C1"), Country(fra, gov: "abs", cap: "C2"));
        Add(s, Province("C1", gbr, 1400, 400, (NationDataIds.Ari, 1.0), (NationTags.CraPop, 9.0)),
            Province("C2", fra, 100, 100, (NationTags.FarPop, 1.0)));
        Assert.Null(Events.Handlers["y1848"].Run(s));
        var eligible = (List<object?>)Helpers.P(s, "C1")!["pops"]!;
        Assert.Equal(3.5, Js.Num(((JsObject)eligible[0]!).Get("mil")));
        Assert.Equal(10.0, Js.Num(((JsObject)eligible[1]!).Get("mil")));
        var outside = (List<object?>)Helpers.P(s, "C2")!["pops"]!;
        Assert.Equal(1.0, Js.Num(((JsObject)outside[0]!).Get("mil")));
        Assert.Equal("1848: revolution sweeps Europe's capitals.", Txt(s, 0));
    }

    [Fact]
    public void TaipingHandlerRaisesTwoRebelArmiesWhenChinaOwnsJiangnan()
    {
        var chi = Nation("Qing China");
        var nan = ProvinceId("Jiangnan");
        var wuh = ProvinceId("Huguang");
        var s = MakeState(168, Country(chi));
        Add(s, Province(nan, chi), Province(wuh, chi));
        Assert.Null(Events.Handlers["taiping"].Run(s));
        var armies = ((List<object?>)s.G["armies"]!).Cast<JsObject>().ToList();
        Assert.Equal(2, armies.Count);
        Assert.Equal(NationTags.Rebels, Js.Str(armies[0].Get("o")));
        Assert.Equal(nan, Js.Str(armies[0].Get("loc")));
        Assert.Equal(chi, Js.Str(((JsObject)armies[0]["reb"]!).Get("vs")));
        Assert.Equal(30, Units(armies[0], "inf"));
        Assert.Equal(6, Units(armies[0], "cav"));
        Assert.Equal(wuh, Js.Str(armies[1].Get("loc")));
        Assert.Equal(16, Units(armies[1], "inf"));
        Assert.Equal(3, Units(armies[1], "cav"));
        Assert.Equal("The Taiping Heavenly Kingdom rises in the south of China.", Txt(s, 0));

        var other = MakeState(168, Country(chi));
        Add(other, Province(nan), Province(wuh));
        Assert.Null(Events.Handlers["taiping"].Run(other));
        Assert.Empty((List<object?>)other.G["armies"]!);
    }

    [Fact]
    public void CivilWarHandlerReadyConditionAndSecession()
    {
        var usa = Nation("United States");
        var csa = FrontierLast();
        var ric = ProvinceId("Virginia & the Carolinas");
        var nol = ProvinceId("The Cotton South");
        var union = Country(usa, ai: false, cap: ric);
        ((JsObject)union["reforms"]!)["slavery"] = 0.0;
        var s = MakeState(300, union);
        var was = Province("WAS", usa);
        was["pop"] = 0.0;
        Add(s, Province(ric, usa), Province(nol, usa), was);
        var units = new List<object?>();
        for (var i = 0; i < 4; i++)
            units.Add(new JsObject { ["k"] = "inf", ["str"] = 10.0, ["org"] = 10.0, ["mob"] = false });
        ((List<object?>)s.G["armies"]!).Add(new JsObject
        {
            ["id"] = "a1", ["o"] = usa, ["loc"] = ric, ["u"] = units, ["naval"] = false, ["reb"] = false,
            ["dest"] = null, ["path"] = new List<object?>(), ["eta"] = 0.0, ["siege"] = 0.0, ["gen"] = null,
        });
        var cond = Events.Handlers["civilwar"].Condition!;
        Assert.True(cond(s));
        ((JsObject)union["reforms"]!)["slavery"] = 2.0;
        Assert.False(cond(s));
        ((JsObject)union["reforms"]!)["slavery"] = 0.0;
        Assert.True(cond(s));
        Assert.Null(Events.Handlers["civilwar"].Run(s));
        Assert.True(Events.Alive(s, csa));
        Assert.Equal(csa, Js.Str(Helpers.P(s, ric)!.Get("o")));
        Assert.Equal(csa, Js.Str(Helpers.P(s, nol)!.Get("o")));
        var war = Assert.Single(((List<object?>)s.G["wars"]!).Cast<JsObject>());
        Assert.Equal(1.0, Js.Num(war.Get("civil")));
        Assert.Equal(usa, Js.Str(((List<object?>)war["att"]!)[0]));
        Assert.Equal(csa, Js.Str(((List<object?>)war["def"]!)[0]));
        var rebelArmies = ((List<object?>)s.G["armies"]!).Cast<JsObject>()
            .Where(army => Js.StrictEquals(army.Get("o"), csa)).ToList();
        Assert.Equal(2, rebelArmies.Count);
        Assert.Equal(4, rebelArmies.Sum(army => ((List<object?>)army["u"]!).Count));
        Assert.Equal("The Southern states secede: civil war in America.", Txt(s, 0));
    }

    [Fact]
    public void UnificationReadinessReadsOwnershipTrucesHistoryAndPower()
    {
        var sar = Nation("Sardinia-Piedmont");
        var aus = Nation("Austria");
        var pru = Nation("Prussia");
        var den = Nation("Denmark");
        var fra = Nation("France");
        var lom = ProvinceId("Lombardy & Venetia");
        var slh = ProvinceId("Schleswig-Holstein");
        var lor = ProvinceId("Alsace & Lorraine");
        var ita = Dormant("Italy");
        var ger = Dormant("Germany");
        var sarC = Country(sar, cap: "P1");
        var ausC = Country(aus, cap: "P2");
        var pruC = Country(pru, cap: "P3");
        var denC = Country(den, cap: "P4");
        var fraC = Country(fra, cap: "P5");
        var s = MakeState(360, sarC, ausC, pruC, denC, fraC);
        Add(s, Province("P1", sar), Province("P2", aus), Province("P3", pru), Province("P4", den),
            Province("P5", fra), Province(lom, aus), Province(slh, den), Province(lor, fra));

        Assert.True(Events.Handlers["italy1"].Condition!(s));
        s.Prov[lom] = Province(lom, sar);
        s.RebuildPList();
        Assert.False(Events.Handlers["italy1"].Condition!(s));
        Assert.True(Events.Handlers["italy2"].Condition!(s));
        s.G["t"] = 359.0;
        s.Prov[lom] = Province(lom, aus);
        s.RebuildPList();
        Assert.False(Events.Handlers["italy2"].Condition!(s));
        s.G["t"] = 360.0;
        Assert.True(Events.Handlers["italy2"].Condition!(s));
        Assert.True(Events.Handlers["italy1"].Condition!(s));

        Assert.False(Events.Handlers["italy3"].Condition!(s));
        ((JsObject)s.G["ev"]!)["italy1"] = 1.0;
        Assert.True(Events.Handlers["italy3"].Condition!(s));
        s.G["unif"] = new JsObject { [ita] = sar };
        Assert.False(Events.Handlers["italy3"].Condition!(s));
        s.G["unif"] = new JsObject();
        sarC["formed"] = true;
        Assert.False(Events.Handlers["italy3"].Condition!(s));
        sarC.Remove("formed");

        Assert.True(Events.Handlers["germany1"].Condition!(s));
        Assert.True(Events.Handlers["germany2"].Condition!(s));
        pruC["war"] = new List<object?> { 99.0 };
        Assert.False(Events.Handlers["germany1"].Condition!(s));
        Assert.False(Events.Handlers["germany2"].Condition!(s));
        pruC["war"] = new List<object?>();

        Assert.False(Events.Handlers["germany3"].Condition!(s));
        ((JsObject)s.G["ev"]!)["germany2"] = 1.0;
        Assert.True(Events.Handlers["germany3"].Condition!(s));
        Assert.True(Events.Handlers["germany4"].Condition!(s));
        s.G["unif"] = new JsObject { [ger] = pru };
        Assert.False(Events.Handlers["germany4"].Condition!(s));
        s.G["unif"] = new JsObject();
        pruC["formed"] = true;
        Assert.False(Events.Handlers["germany4"].Condition!(s));
        pruC.Remove("formed");
        ausC["truce"] = new JsObject { [pru] = 999.0 };
        Assert.False(Events.Handlers["germany2"].Condition!(s));
        Assert.False(Events.Handlers["germany4"].Condition!(s));
        ausC["truce"] = new JsObject();
        Assert.True(Events.Handlers["germany4"].Condition!(s));
    }

    [Fact]
    public void UnificationHandlersDeclareTheirHistoricWars()
    {
        var sar = Nation("Sardinia-Piedmont");
        var aus = Nation("Austria");
        var pru = Nation("Prussia");
        var fra = Nation("France");
        var lom = ProvinceId("Lombardy & Venetia");
        var ita = Dormant("Italy");
        var ger = Dormant("Germany");
        var s = MakeState(276, Country(sar, cap: "P1"), Country(aus, cap: "P2"), Country(pru, cap: "P3"),
            Country(fra, cap: "P4"));
        Add(s, Province("P1", sar), Province("P2", aus), Province("P3", pru), Province("P4", fra),
            Province(lom, aus));
        Assert.Null(Events.Handlers["italy1"].Run(s));
        var war = Assert.Single(((List<object?>)s.G["wars"]!).Cast<JsObject>());
        Assert.Equal(sar, Js.Str(((List<object?>)war["att"]!)[0]));
        Assert.Equal(aus, Js.Str(((List<object?>)war["def"]!)[0]));
        Assert.Equal("conquer", Js.Str(((JsObject)war["goal"]!).Get("k")));
        Assert.Equal(lom, Js.Str(((JsObject)war["goal"]!).Get("prov")));
        Assert.Equal(ita, Js.Str(war.Get("unify")));

        var gs = MakeState(360, Country(pru, cap: "P1"), Country(aus, cap: "P2"));
        Add(gs, Province("P1", pru), Province("P2", aus));
        Assert.Null(Events.Handlers["germany2"].Run(gs));
        var germanWar = Assert.Single(((List<object?>)gs.G["wars"]!).Cast<JsObject>());
        Assert.Equal(pru, Js.Str(((List<object?>)germanWar["att"]!)[0]));
        Assert.Equal(aus, Js.Str(((List<object?>)germanWar["def"]!)[0]));
        Assert.Equal("humble", Js.Str(((JsObject)germanWar["goal"]!).Get("k")));
        Assert.Equal(1.0, Js.Num(germanWar.Get("german")));
        Assert.Equal(ger, Js.Str(germanWar.Get("unify")));
        Assert.Equal(15.0, Js.Num(germanWar.Get("ws")));
    }
}
