#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class DiplomacySettlementTests
{
    private static State NewState(double t) => new(new JsObject
    {
        ["t"] = t, ["player"] = null, ["prov"] = new JsObject(), ["c"] = new JsObject(), ["wars"] = new List<object?>(),
        ["armies"] = new List<object?>(), ["msgs"] = new List<object?>(), ["log"] = new List<object?>(), ["contained"] = 0.0,
    });

    private static JsObject AddCountry(State s, string tag, string name, double pres = 10, double tr = 100,
        double infamy = 0, bool alive = true, bool civ = false, string cul = "")
    {
        var c = new JsObject
        {
            ["tag"] = tag, ["n"] = name, ["alive"] = alive, ["civ"] = civ, ["cap"] = "", ["cul"] = cul, ["we"] = 0.0,
            ["acc"] = new List<object?>(), ["rel"] = new JsObject(), ["truce"] = new JsObject(), ["fab"] = new List<object?>(),
            ["war"] = new List<object?>(), ["ally"] = new List<object?>(), ["sphere"] = null, ["overlord"] = null,
            ["pres"] = pres, ["tr"] = tr, ["infamy"] = infamy, ["gains"] = new List<object?>(), ["tech"] = new JsObject(),
            ["stat"] = new JsObject { ["inc"] = 0.0 }, ["reforms"] = new JsObject { ["slavery"] = 0.0 },
        };
        s.Nations[tag] = c;
        return c;
    }

    private static JsObject AddProvince(State s, string id, string owner, double pop = 10, string culture = "c")
    {
        var p = new JsObject
        {
            ["id"] = id, ["n"] = id, ["o"] = owner, ["ctl"] = owner, ["core"] = new List<object?> { owner },
            ["build"] = new List<object?>(), ["pop"] = pop, ["pops"] = new List<object?> { new JsObject { ["c"] = culture, ["n"] = pop } },
        };
        s.Prov[id] = p;
        s.RebuildPList();
        return p;
    }

    private static JsObject Goal(string k, string tag, bool hist = false) =>
        new() { ["k"] = k, ["tag"] = tag, ["hist"] = hist };

    private static JsObject AddWar(State s, string id, string att, string def, JsObject goal, bool civil = false)
    {
        var war = new JsObject
        {
            ["id"] = id, ["att"] = new List<object?> { att }, ["def"] = new List<object?> { def }, ["goal"] = goal, ["civil"] = civil,
        };
        ((List<object?>)s.G["wars"]!).Add(war);
        ((List<object?>)((JsObject)s.Nations[att]!)["war"]!).Add(id);
        ((List<object?>)((JsObject)s.Nations[def]!)["war"]!).Add(id);
        return war;
    }

    private static void AddArmy(State s, string tag, string loc)
    {
        ((List<object?>)s.G["armies"]!).Add(new JsObject
        {
            ["id"] = "a1", ["o"] = tag, ["loc"] = loc, ["u"] = new List<object?>(), ["naval"] = false,
            ["path"] = new List<object?>(), ["eta"] = 0.0,
        });
    }

    private static JsObject Gain(string id, string from, double t) =>
        new() { ["id"] = id, ["from"] = from, ["t"] = t };

    private static double Num(JsObject o, string key) => Js.Num(o.Get(key));

    [Fact]
    public void TakeProvinceAddsShareInfamyAndGain()
    {
        var s = NewState(10);
        var a = AddCountry(s, "AAA", "Alpha", infamy: 2);
        var b = AddCountry(s, "BBB", "Beta");
        b["cap"] = "p2";
        var p1 = AddProvince(s, "p1", "BBB", 25, "bbb_c");
        AddProvince(s, "p2", "BBB", 75, "bbb_c");
        Diplomacy.TakeProvince(s, p1, "AAA", null);
        Assert.Equal("AAA", p1.Get("o")); Assert.Equal("AAA", p1.Get("ctl")); Assert.Equal(10.0, Num(b, "lostLand")); Assert.True(Js.Truthy(b.Get("alive"))); Assert.Equal(5.5, Num(a, "infamy"), 12);
        var gains = ((List<object?>)a["gains"]!).Cast<JsObject>().ToList();
        Assert.Single(gains); Assert.Equal("p1", gains[0].Get("id")); Assert.Equal("BBB", gains[0].Get("from")); Assert.Equal(10.0, Num(gains[0], "t"));
        Assert.Equal(new[] { "BBB", "AAA" }, ((List<object?>)p1["core"]!).Select(x => Js.Str(x)));
    }

    [Fact]
    public void TakeProvinceColonyKinUsesBothKinFactors()
    {
        var s = NewState(10);
        var a = AddCountry(s, "AAA", "Alpha", cul: "kam");
        var b = AddCountry(s, "BBB", "Beta", civ: true);
        b["cap"] = "p1";
        var p1 = AddProvince(s, "p1", "BBB", 10, "kam");
        var war = AddWar(s, "w1", "AAA", "BBB", Goal("colony", "BBB"));
        Diplomacy.TakeProvince(s, p1, "AAA", war);
        Assert.Equal("AAA", p1.Get("o")); Assert.False(Js.Truthy(b.Get("alive"))); Assert.Equal(2.48, Num(a, "infamy"), 12); Assert.Single((List<object?>)a["gains"]!);
    }

    [Fact]
    public void TakeProvinceCivilOrHistoricWarSkipsConquestPenalty()
    {
        foreach (var (civil, hist) in new[] { (true, false), (false, true) })
        {
            var s = NewState(10);
            var a = AddCountry(s, "AAA", "Alpha", infamy: 1);
            var b = AddCountry(s, "BBB", "Beta");
            b["cap"] = "p2";
            var p1 = AddProvince(s, "p1", "BBB", 25, "bbb_c");
            AddProvince(s, "p2", "BBB", 75, "bbb_c");
            var war = AddWar(s, "w1", "AAA", "BBB", Goal("annex", "BBB", hist), civil);
            Diplomacy.TakeProvince(s, p1, "AAA", war);
            Assert.Equal("AAA", p1.Get("o"));
            Assert.Equal(10.0, Num(b, "lostLand"));
            Assert.Equal(1.0, Num(a, "infamy"), 12);
            Assert.Empty((List<object?>)a["gains"]!);
            Assert.True(Js.Truthy(b.Get("alive")));
        }
    }

    [Fact]
    public void TakeProvinceEliminatesLastOwnerDropsArmiesAndCapsGains()
    {
        var s = NewState(20);
        var a = AddCountry(s, "AAA", "Alpha");
        var b = AddCountry(s, "BBB", "Beta");
        b["cap"] = "p1";
        var gains = (List<object?>)a["gains"]!;
        for (var i = 0; i < 14; i++) gains.Add(Gain($"old{i}", "XXX", i));
        var p1 = AddProvince(s, "p1", "BBB", 10, "bbb_c");
        AddArmy(s, "BBB", "p1");
        Diplomacy.TakeProvince(s, p1, "AAA", null);
        Assert.False(Js.Truthy(b.Get("alive"))); Assert.Equal("AAA", p1.Get("o")); Assert.Empty((List<object?>)s.G["armies"]!); Assert.Empty((List<object?>)b["bq"]!);
        var kept = ((List<object?>)a["gains"]!).Cast<JsObject>().Select(g => Js.Str(g.Get("id"))).ToList();
        Assert.Equal(14, kept.Count); Assert.Equal("old1", kept[0]); Assert.Equal("p1", kept[13]);
    }

    [Fact]
    public void EndWarAnnexTransfersLandAddsInfamyAndHistory()
    {
        var s = NewState(30);
        var a = AddCountry(s, "AAA", "Alpha", pres: 10, tr: 100);
        var b = AddCountry(s, "BBB", "Beta", pres: 20, tr: 50);
        b["cap"] = "p1";
        var p1 = AddProvince(s, "p1", "BBB", 10, "bbb_c");
        var p2 = AddProvince(s, "p2", "BBB", 20, "bbb_c");
        var war = AddWar(s, "w1", "AAA", "BBB", Goal("annex", "BBB"));
        Diplomacy.EndWar(s, war, "att");
        Assert.Equal("AAA", p1.Get("o")); Assert.Equal("AAA", p2.Get("o")); Assert.False(Js.Truthy(b.Get("alive"))); Assert.Equal(10.85, Num(a, "infamy"), 10); Assert.Equal(15.0, Num(a, "pres"), 12);
        Assert.Equal(15.0, Num(b, "pres"), 12); Assert.Equal(2, ((List<object?>)a["gains"]!).Count);
        var hA = (JsObject)((JsObject)a["lastWar"]!)["BBB"]!;
        var hB = (JsObject)((JsObject)b["lastWar"]!)["AAA"]!;
        Assert.Equal("won", hA.Get("res")); Assert.Equal(30.0, Num(hA, "t")); Assert.Equal("lost", hB.Get("res")); Assert.Equal(90.0, Num((JsObject)a["truce"]!, "BBB")); Assert.Equal(90.0, Num((JsObject)b["truce"]!, "AAA"));
        Assert.Empty((List<object?>)s.G["wars"]!); Assert.Empty((List<object?>)a["war"]!);
        Assert.Equal("Alpha and Beta make peace: Alpha wins.",
            ((List<object?>)s.G["log"]!).Cast<JsObject>().First().Get("txt"));
    }

    [Fact]
    public void EndWarCivilAnnexAbolishesSlaveryWithoutInfamy()
    {
        var s = NewState(35);
        var a = AddCountry(s, "AAA", "Alpha", infamy: 3);
        var b = AddCountry(s, "BBB", "Beta");
        b["cap"] = "p1";
        var p1 = AddProvince(s, "p1", "BBB", 10, "bbb_c");
        var war = AddWar(s, "w1", "AAA", "BBB", Goal("annex", "BBB"), civil: true);
        Diplomacy.EndWar(s, war, "att");
        Assert.Equal("AAA", p1.Get("o")); Assert.Equal(2.0, Num((JsObject)a["reforms"]!, "slavery"), 12); Assert.Equal(3.0, Num(a, "infamy"), 12); Assert.Empty((List<object?>)a["gains"]!);
        var msgs = ((List<object?>)s.G["msgs"]!).Cast<JsObject>().Select(m => Js.Str(m.Get("txt"))).ToList();
        Assert.Contains("The Union is restored. Slavery is abolished.", msgs);
    }

    [Fact]
    public void EndWarPuppetSetsOverlordSphereAndInfamy()
    {
        var s = NewState(40);
        var a = AddCountry(s, "AAA", "Alpha", pres: 10, infamy: 0);
        var b = AddCountry(s, "BBB", "Beta", pres: 20);
        b["cap"] = "p1";
        AddProvince(s, "p1", "BBB", 10, "bbb_c");
        var war = AddWar(s, "w1", "AAA", "BBB", Goal("puppet", "BBB"));
        Diplomacy.EndWar(s, war, "att");
        Assert.Equal("AAA", b.Get("overlord")); Assert.Equal("AAA", b.Get("sphere")); Assert.Equal(6.51, Num(a, "infamy"), 10); Assert.Equal(15.0, Num(a, "pres"), 12); Assert.Equal(15.0, Num(b, "pres"), 12);
        Assert.Equal("BBB", Helpers.P(s, "p1")!.Get("o"));
    }

    [Fact]
    public void EndWarHumblePaysFromTreasuryAndPrestige()
    {
        var s = NewState(50);
        var a = AddCountry(s, "AAA", "Alpha", pres: 10, tr: 100);
        var b = AddCountry(s, "BBB", "Beta", pres: 20, tr: 250);
        ((JsObject)b["stat"]!)["inc"] = 20.0;
        b["cap"] = "p1";
        AddProvince(s, "p1", "BBB", 10, "bbb_c");
        var war = AddWar(s, "w1", "AAA", "BBB", Goal("humble", "BBB"));
        Diplomacy.EndWar(s, war, "att");
        Assert.Equal(220.0, Num(a, "tr"), 12); Assert.Equal(130.0, Num(b, "tr"), 12); Assert.Equal(23.0, Num(a, "pres"), 12); Assert.Equal(7.0, Num(b, "pres"), 12);
    }

    [Fact]
    public void EndWarContainReturnsRecentConquestsAndRestoresNation()
    {
        var s = NewState(200);
        AddCountry(s, "AAA", "Alpha", pres: 10, tr: 100);
        var b = AddCountry(s, "BBB", "Beta", pres: 20, tr: 100, infamy: 40);
        var d = AddCountry(s, "DDD", "Delta", pres: 2, tr: 50, alive: false);
        d["sphere"] = "OLD";
        d["overlord"] = "OLD";
        d["infamy"] = 99.0;
        d["we"] = 5.0;
        ((List<object?>)d["fab"]!).Add("x");
        b["cap"] = "p3";
        d["cap"] = "p2";
        AddProvince(s, "p1", "BBB", 10, "bbb_c");
        AddProvince(s, "p2", "BBB", 10, "bbb_c");
        var p3 = AddProvince(s, "p3", "BBB", 10, "bbb_c");
        var gains = (List<object?>)b["gains"]!;
        gains.Add(Gain("p1", "AAA", 190));
        gains.Add(Gain("p2", "DDD", 195));
        gains.Add(Gain("p3", "AAA", -150)); // taken more than 25 years ago
        s.G["contained"] = 2.0;
        var war = AddWar(s, "w1", "AAA", "BBB", Goal("contain", "BBB"));
        Diplomacy.EndWar(s, war, "att");
        Assert.Equal("AAA", Helpers.P(s, "p1")!.Get("o")); Assert.Equal("DDD", Helpers.P(s, "p2")!.Get("o")); Assert.Equal("BBB", p3.Get("o")); Assert.True(Js.Truthy(d.Get("alive"))); Assert.Null(d["sphere"]);
        Assert.Null(d["overlord"]); Assert.Equal(0.0, Num(d, "infamy")); Assert.Equal(0.0, Num(d, "we")); Assert.Equal(8.0, Num(d, "pres")); Assert.Equal(3000.0, Num(d, "tr")); Assert.Empty((List<object?>)d["fab"]!);
        Assert.Empty((List<object?>)d["gains"]!);
        var army = ((List<object?>)s.G["armies"]!).Cast<JsObject>().Single(x => Js.StrictEquals(x.Get("o"), "DDD"));
        Assert.Equal(4, ((List<object?>)army["u"]!).Count); Assert.Equal("p2", army.Get("loc")); Assert.Equal(28.0, Num(b, "infamy"), 12); Assert.Equal(3.0, Num((JsObject)s.G, "contained"), 12);
        Assert.Equal("p3", ((List<object?>)b["gains"]!).Cast<JsObject>().Single().Get("id"));
        var msgs = ((List<object?>)s.G["msgs"]!).Cast<JsObject>().Select(m => Js.Str(m.Get("txt"))).ToList();
        Assert.Contains("Delta is restored to independence.", msgs);
        var logs = ((List<object?>)s.G["log"]!).Cast<JsObject>().Select(m => Js.Str(m.Get("txt"))).ToList();
        Assert.Contains("Beta is forced to give up 2 recent conquests; its infamy falls.", logs);
    }

    [Fact]
    public void EndWarDrawRestoresControllersAndSetsStatusQuo()
    {
        var s = NewState(60);
        var a = AddCountry(s, "AAA", "Alpha", pres: 10, tr: 100);
        var b = AddCountry(s, "BBB", "Beta", pres: 20, tr: 100);
        b["cap"] = "p2";
        AddProvince(s, "p1", "AAA", 10, "aaa_c");
        var p2 = AddProvince(s, "p2", "BBB", 10, "bbb_c");
        p2["ctl"] = "AAA";
        var war = AddWar(s, "w1", "AAA", "BBB", Goal("white", "BBB"));
        Diplomacy.EndWar(s, war, "draw");
        Assert.Equal("BBB", p2.Get("ctl")); Assert.Equal(10.0, Num(a, "pres"), 12); Assert.Equal(20.0, Num(b, "pres"), 12); Assert.Equal("draw", ((JsObject)((JsObject)a["lastWar"]!)["BBB"]!).Get("res"));
        Assert.Equal("draw", ((JsObject)((JsObject)b["lastWar"]!)["AAA"]!).Get("res")); Assert.Equal(120.0, Num((JsObject)a["truce"]!, "BBB"));
        Assert.Equal("Alpha and Beta make peace, status quo.",
            ((List<object?>)s.G["log"]!).Cast<JsObject>().First().Get("txt"));
        Assert.Empty((List<object?>)s.G["wars"]!);
    }

    [Fact]
    public void EndWarDefenderWinRaisesAndLowersPrestige()
    {
        var s = NewState(70);
        var a = AddCountry(s, "AAA", "Alpha", pres: 10);
        var b = AddCountry(s, "BBB", "Beta", pres: 20);
        b["cap"] = "p1";
        AddProvince(s, "p1", "BBB", 10, "bbb_c");
        var war = AddWar(s, "w1", "AAA", "BBB", Goal("white", "BBB"));
        Diplomacy.EndWar(s, war, "def");
        Assert.Equal(5.0, Num(a, "pres"), 12); Assert.Equal(25.0, Num(b, "pres"), 12); Assert.Equal("lost", ((JsObject)((JsObject)a["lastWar"]!)["BBB"]!).Get("res"));
        Assert.Equal("won", ((JsObject)((JsObject)b["lastWar"]!)["AAA"]!).Get("res"));
        Assert.Equal("Alpha and Beta make peace: Beta holds.",
            ((List<object?>)s.G["log"]!).Cast<JsObject>().First().Get("txt"));
    }

    [Fact]
    public void EndWarUnknownWarIsIgnored()
    {
        var s = NewState(80);
        AddCountry(s, "AAA", "Alpha", pres: 10);
        AddCountry(s, "BBB", "Beta", pres: 20);
        AddWar(s, "w1", "AAA", "BBB", Goal("white", "BBB"));
        var before = s.CoreText();
        var unknown = new JsObject
        {
            ["id"] = "w2", ["att"] = new List<object?> { "AAA" }, ["def"] = new List<object?> { "BBB" },
            ["goal"] = Goal("white", "BBB"),
        };
        Diplomacy.EndWar(s, unknown, "att");
        Assert.Equal(before, s.CoreText()); Assert.Single((List<object?>)s.G["wars"]!);
    }
}
