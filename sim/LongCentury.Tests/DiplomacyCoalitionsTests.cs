#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>TEST-DiplomacyCoalitions (B513): pins CoalitionMonth, SideStrength and CanReach.</summary>
public sealed class DiplomacyCoalitionsTests
{
    private static JsObject Country(string tag, string name, double infamy = 0, bool alive = true, bool civ = true, bool ai = false) => new()
    {
        ["tag"] = tag, ["n"] = name, ["alive"] = alive, ["civ"] = civ, ["ai"] = ai, ["infamy"] = infamy,
        ["ally"] = new List<object?>(), ["rel"] = new JsObject(), ["tech"] = new JsObject(),
        ["war"] = new List<object?>(), ["truce"] = new JsObject(), ["modRef"] = new List<object?>(),
        ["pres"] = 10.0, ["tr"] = 1000.0, ["we"] = 0.0,
    };

    private static JsObject Provinces()
    {
        var provinces = new JsObject();
        foreach (var id in World.Map.Order)
            provinces[id] = new JsObject
            {
                ["id"] = id, ["n"] = id, ["waste"] = 1.0, ["o"] = null, ["ctl"] = null,
                ["core"] = new List<object?>(), ["build"] = new List<object?>(), ["pops"] = new List<object?>(),
                ["pop"] = 0.0, ["t"] = "p", ["sea"] = 0.0,
            };
        return provinces;
    }

    private static JsObject Activate(JsObject provinces, string id, string owner, string name)
    {
        var province = (JsObject)provinces[id]!;
        province["waste"] = 0.0;
        province["o"] = owner;
        province["ctl"] = owner;
        province["n"] = name;
        return province;
    }

    private static JsObject Army(string owner, string loc, string kind, int count, bool naval = false)
    {
        var units = new List<object?>();
        for (var i = 0; i < count; i++) units.Add(new JsObject { ["k"] = kind, ["str"] = 1.0, ["org"] = 1.0 });
        return new JsObject
        {
            ["id"] = "a" + loc + kind, ["o"] = owner, ["loc"] = loc, ["u"] = units, ["naval"] = naval,
            ["reb"] = false, ["dest"] = null, ["path"] = new List<object?>(), ["eta"] = 0.0,
        };
    }

    private static State Build(JsObject countries, JsObject provinces, double t = 1, List<object?>? armies = null)
    {
        var g = new JsObject
        {
            ["t"] = t, ["seed"] = 7.0, ["player"] = "AAA", ["c"] = countries, ["prov"] = provinces,
            ["armies"] = armies ?? new List<object?>(), ["msgs"] = new List<object?>(), ["log"] = new List<object?>(),
            ["wars"] = new List<object?>(),
        };
        return new State(g);
    }

    private static (State State, JsObject Target, JsObject Aaa, JsObject Bbb) CoalitionSetup(double infamy, double t = 1)
    {
        var provinces = Provinces();
        Activate(provinces, "MID", "ZZZ", "Midland");
        var mid = "MID";
        var neighbors = World.Map.Adj[mid].Where(id => id != mid).Take(2).ToArray();
        Activate(provinces, neighbors[0], "AAA", "Aland");
        Activate(provinces, neighbors[1], "BBB", "Bland");
        var target = Country("ZZZ", "Zed", infamy);
        var aaa = Country("AAA", "Aland");
        var bbb = Country("BBB", "Bland");
        var state = Build(new JsObject { ["ZZZ"] = target, ["AAA"] = aaa, ["BBB"] = bbb }, provinces, t);
        return (state, target, aaa, bbb);
    }

    [Fact]
    public void CoalitionMonthRemovesDeadTargetCoalition()
    {
        var (state, target, _, _) = CoalitionSetup(30);
        target["alive"] = false;
        state.G["coal"] = new JsObject
        {
            ["ZZZ"] = new JsObject { ["t0"] = 0.0, ["mem"] = new List<object?> { "AAA", "BBB" } },
        };
        Diplomacy.CoalitionMonth(state);
        var coalitions = (JsObject)state.G["coal"]!;
        Assert.Empty(coalitions.Keys);
        Assert.Empty((List<object?>)state.G["msgs"]!);
    }

    [Fact]
    public void CoalitionMonthBreaksUpLowInfamyCoalition()
    {
        var (state, _, _, _) = CoalitionSetup(5);
        state.G["coal"] = new JsObject
        {
            ["ZZZ"] = new JsObject { ["t0"] = 0.0, ["mem"] = new List<object?> { "AAA", "BBB" } },
        };
        Diplomacy.CoalitionMonth(state);
        Assert.Empty(((JsObject)state.G["coal"]!).Keys);
        var msg = Assert.IsType<JsObject>(Assert.Single((List<object?>)state.G["msgs"]!));
        Assert.Equal("The coalition against Zed breaks up.", Js.Str(msg.Get("txt")));
        var log = (List<object?>)state.G["log"]!;
        Assert.Equal("The coalition against Zed breaks up.", Js.Str(((JsObject)log[0]!).Get("txt")));
    }

    [Fact]
    public void CoalitionMonthRemovesCoalitionWithTooFewAliveMembers()
    {
        var (state, _, _, _) = CoalitionSetup(20);
        var aaa = (JsObject)((JsObject)state.G["c"]!)["AAA"]!;
        aaa["alive"] = false;
        state.G["coal"] = new JsObject
        {
            ["ZZZ"] = new JsObject { ["t0"] = 0.0, ["mem"] = new List<object?> { "AAA", "BBB" } },
        };
        Diplomacy.CoalitionMonth(state);
        Assert.Empty(((JsObject)state.G["coal"]!).Keys);
        Assert.Empty((List<object?>)state.G["msgs"]!);
    }

    [Fact]
    public void CoalitionMonthKeepsExistingCoalitionOnOddMonth()
    {
        var (state, _, _, _) = CoalitionSetup(20, 1);
        var coalition = new JsObject { ["t0"] = 0.0, ["mem"] = new List<object?> { "AAA", "BBB" } };
        state.G["coal"] = new JsObject { ["ZZZ"] = coalition };
        Diplomacy.CoalitionMonth(state);
        var kept = (JsObject)((JsObject)state.G["coal"]!)["ZZZ"]!;
        Assert.Equal(0.0, Js.Num(kept.Get("t0")));
        Assert.Equal(new object?[] { "AAA", "BBB" }, ((List<object?>)kept["mem"]!).ToArray());
        Assert.Empty((List<object?>)state.G["msgs"]!);
    }

    [Fact]
    public void CoalitionMonthFormsCoalitionAndAdjustsRelations()
    {
        var (state, _, aaa, bbb) = CoalitionSetup(30);
        Diplomacy.CoalitionMonth(state);
        var coalitions = (JsObject)state.G["coal"]!;
        var coalition = (JsObject)coalitions["ZZZ"]!;
        Assert.Equal(1.0, Js.Num(coalition.Get("t0")));
        var members = ((List<object?>)coalition["mem"]!).Select(m => Js.Str(m)).ToArray();
        Assert.Equal(2, members.Length);
        Assert.Contains("AAA", members);
        Assert.Contains("BBB", members);
        Assert.Equal(1.0, Js.Num(state.G.Get("coalN")));
        Assert.Equal(10.0, Js.Num(((JsObject)aaa["rel"]!).Get("BBB")));
        Assert.Equal(10.0, Js.Num(((JsObject)bbb["rel"]!).Get("AAA")));
        Assert.Equal(-20.0, Js.Num(((JsObject)aaa["rel"]!).Get("ZZZ")));
        Assert.Equal(-20.0, Js.Num(((JsObject)bbb["rel"]!).Get("ZZZ")));
        var msg = Assert.IsType<JsObject>(Assert.Single((List<object?>)state.G["msgs"]!));
        Assert.Equal("A coalition forms against Zed (Aland, Bland).", Js.Str(msg.Get("txt")));
    }

    [Fact]
    public void ANationThatHasNotYetUnitedFacesACoalitionToo()
    {
        var unifier = ((JsObject)Tables.Get("UNIFY_OF")).Keys.First();
        var (state, target, _, _) = CoalitionSetup(30);
        var nations = (JsObject)state.G["c"]!;
        nations.Remove("ZZZ");
        target["tag"] = unifier;
        nations[unifier] = target;
        foreach (var province in state.PList)
            if (Js.StrictEquals(province.Get("o"), "ZZZ")) province["o"] = unifier;
        Diplomacy.CoalitionMonth(state);
        Assert.True(((JsObject)state.G["coal"]!).ContainsKey(unifier));
    }

    [Theory]
    [InlineData(10, 90, 25)]   // a tenth of world output: the usual line
    [InlineData(30, 70, 15)]   // ten points over a fifth
    [InlineData(80, 20, 10)]   // never below ten
    public void TheCoalitionLineFallsForAGiant(double own, double rest, double line)
    {
        var (state, target, aaa, _) = CoalitionSetup(line);
        target["stat"] = new JsObject { ["gdp"] = own };
        aaa["stat"] = new JsObject { ["gdp"] = rest };
        Assert.Equal(line, Diplomacy.CoalitionLine(state, "ZZZ"), 9);
        Diplomacy.CoalitionMonth(state);
        Assert.False(((JsObject)state.G["coal"]!).ContainsKey("ZZZ"));
        target["infamy"] = line + .1;
        Diplomacy.CoalitionMonth(state);
        Assert.True(((JsObject)state.G["coal"]!).ContainsKey("ZZZ"));
    }

    [Fact]
    public void SideStrengthAddsAlliesAndSphereButSkipsRival()
    {
        var aaa = Country("AAA", "Aland");
        aaa["ally"] = new List<object?> { "BBB", "DDD" };
        aaa["sphere"] = "CCC";
        var bbb = Country("BBB", "Bland");
        var ccc = Country("CCC", "Cland");
        var ddd = Country("DDD", "Dland");
        var armies = new List<object?>
        {
            Army("AAA", "MID", "inf", 1), Army("BBB", "MID", "inf", 3),
            Army("CCC", "MID", "inf", 1), Army("DDD", "MID", "inf", 2),
        };
        var state = Build(new JsObject { ["AAA"] = aaa, ["BBB"] = bbb, ["CCC"] = ccc, ["DDD"] = ddd },
            Provinces(), 1, armies);
        Assert.Equal(17.4, Diplomacy.SideStrength(state, "AAA", "BBB"), 9);
    }

    [Fact]
    public void SideStrengthSkipsRivalAllyAndRivalSphere()
    {
        var aaa = Country("AAA", "Aland");
        aaa["ally"] = new List<object?> { "BBB" };
        aaa["sphere"] = "BBB";
        var armies = new List<object?> { Army("AAA", "MID", "inf", 1), Army("BBB", "MID", "inf", 3) };
        var state = Build(new JsObject { ["AAA"] = aaa, ["BBB"] = Country("BBB", "Bland") }, Provinces(), 1, armies);
        Assert.Equal(6.0, Diplomacy.SideStrength(state, "AAA", "BBB"));
    }

    [Fact]
    public void CanReachUsesLandAdjacency()
    {
        var home = World.Map.Order.First(id => World.Map.Adj[id].Count > 0);
        var target = World.Map.Adj[home][0];
        var far = World.Map.Order.First(id => id != home && id != target &&
            !World.Map.Adj[home].Contains(id) && !World.Map.Adj[id].Contains(home));
        var provinces = Provinces();
        Activate(provinces, home, "AAA", "Home");
        Activate(provinces, target, "BBB", "Target");
        Activate(provinces, far, "BBB", "Far");
        var state = Build(new JsObject { ["AAA"] = Country("AAA", "Aland"), ["BBB"] = Country("BBB", "Bland") }, provinces);
        Assert.True(Diplomacy.CanReach(state, "AAA", target));
        Assert.False(Diplomacy.CanReach(state, "AAA", far));
    }

    [Fact]
    public void CanReachUsesSeaTransportWhenCoastalAndCapacityOverFour()
    {
        var home = World.Map.Order.First(id => World.Map.Adj[id].Count > 0);
        var far = World.Map.Order.First(id => id != home &&
            !World.Map.Adj[home].Contains(id) && !World.Map.Adj[id].Contains(home));
        var provinces = Provinces();
        Activate(provinces, home, "AAA", "Home");
        Activate(provinces, far, "BBB", "Port");
        ((JsObject)provinces[far]!)["sea"] = 1.0;
        var state = Build(new JsObject { ["AAA"] = Country("AAA", "Aland"), ["BBB"] = Country("BBB", "Bland") }, provinces);
        Assert.False(Diplomacy.CanReach(state, "AAA", far));
        var fleet = Army("AAA", home, "clip", 1, true);
        fleet["u"] = new List<object?> { new JsObject { ["k"] = "clip", ["str"] = 2.0, ["org"] = 1.0 } };
        ((List<object?>)state.G["armies"]!).Add(fleet);
        Assert.True(Diplomacy.CanReach(state, "AAA", far));
    }
}
