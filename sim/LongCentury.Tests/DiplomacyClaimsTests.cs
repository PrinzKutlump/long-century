#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>TEST-DiplomacyClaims (B513): pins Diplomacy.Claims, Fabricate, Colonize and AiWarMonth.</summary>
public sealed class DiplomacyClaimsTests
{
    private static JsObject Province(string id, string name, double pop = 100) => new()
    {
        ["id"] = id, ["n"] = name, ["pop"] = pop, ["f"] = "U", ["t"] = "p", ["rail"] = 0.0, ["fort"] = 0.0,
    };

    private static JsObject Country(string tag, string name, bool alive = true, bool ai = false, bool civ = true) => new()
    {
        ["tag"] = tag, ["n"] = name, ["alive"] = alive, ["ai"] = ai, ["civ"] = civ, ["cul"] = "home",
        ["tech"] = new JsObject(), ["fab"] = new List<object?>(), ["rel"] = new JsObject(),
        ["war"] = new List<object?>(), ["pres"] = 5.0, ["tr"] = 5000.0, ["infamy"] = 0.0, ["we"] = 0.0,
    };

    private static State StateWith(JsObject provinces, JsObject? countries = null, double t = 0)
    {
        var g = new JsObject
        {
            ["t"] = t, ["player"] = "HOM", ["prov"] = provinces, ["c"] = countries ?? new JsObject(),
            ["msgs"] = new List<object?>(), ["wars"] = new List<object?>(),
        };
        return new State(g);
    }

    private static State ClaimsState(out JsObject country)
    {
        var mid = Province("MID", "Midlands");
        mid["o"] = "FOE";
        mid["ctl"] = "FOE";
        mid["core"] = new List<object?> { "HOM" };
        mid["c"] = "home";
        var sco = Province("SCO", "Scotland");
        sco["o"] = "FOE";
        sco["ctl"] = "FOE";
        sco["c"] = "other";
        sco["core"] = new List<object?>();
        country = Country("HOM", "Home");
        var foe = Country("FOE", "Foe");
        foe["cap"] = "SCO";
        foe["cul"] = "other";
        var countries = new JsObject { ["HOM"] = country, ["FOE"] = foe };
        return StateWith(new JsObject { ["MID"] = mid, ["SCO"] = sco }, countries, 12);
    }

    private static JsObject? FindClaim(List<JsObject> claims, string province) =>
        claims.FirstOrDefault(c => Js.Str(c.Get("prov")) == province);

    [Fact]
    public void FabricateAddsClaimAndRejectsDuplicate()
    {
        var country = Country("HOM", "Home");
        var provinces = new JsObject { ["MID"] = Province("MID", "Midlands") };
        var state = StateWith(provinces, new JsObject { ["HOM"] = country });
        var result = Diplomacy.Fabricate(state, country, "FOE", "MID");
        Assert.True(Js.Truthy(result.Get("ok")));
        Assert.Equal("Our agents begin to build a claim on Midlands.", Js.Str(result.Get("txt")));
        var claim = Assert.Single((List<object?>)country["fab"]!);
        Assert.Equal("FOE", Js.Str(((JsObject)claim!).Get("t")));
        Assert.Equal("MID", Js.Str(((JsObject)claim).Get("prov")));
        Assert.Equal(10.0, Js.Num(((JsObject)claim).Get("left")));
        var again = Diplomacy.Fabricate(state, country, "FOE", "MID");
        Assert.False(Js.Truthy(again.Get("ok")));
        Assert.Equal("Already in hand.", Js.Str(again.Get("txt")));
        Assert.Single((List<object?>)country["fab"]!);
    }

    [Fact]
    public void ClaimsFindsCoreAndFabricatedClaims()
    {
        var state = ClaimsState(out var country);
        var claims = Diplomacy.Claims(state, country);
        Assert.Single(claims);
        var core = claims[0];
        Assert.Equal("FOE", Js.Str(core.Get("t")));
        Assert.Equal("conquer", Js.Str(core.Get("k")));
        Assert.Equal("MID", Js.Str(core.Get("prov")));
        Assert.Equal("Our core", Js.Str(core.Get("why")));
        ((List<object?>)country["fab"]!).Add(new JsObject { ["t"] = "FOE", ["prov"] = "SCO", ["left"] = 0.0 });
        var withFab = Diplomacy.Claims(state, country);
        Assert.Equal(2, withFab.Count);
        var fab = FindClaim(withFab, "SCO");
        Assert.NotNull(fab);
        Assert.Equal("A fabricated claim", Js.Str(fab!.Get("why")));
        Assert.Equal("FOE", Js.Str(fab.Get("t")));
    }

    [Fact]
    public void ClaimsSkipsOwnProvinceAndDeadRival()
    {
        var own = Province("MID", "Midlands");
        own["o"] = "HOM";
        own["ctl"] = "HOM";
        own["core"] = new List<object?> { "HOM" };
        var dead = Province("SCO", "Scotland");
        dead["o"] = "FOE";
        dead["ctl"] = "FOE";
        dead["core"] = new List<object?> { "HOM" };
        var country = Country("HOM", "Home");
        var foe = Country("FOE", "Foe", alive: false);
        var state = StateWith(new JsObject { ["MID"] = own, ["SCO"] = dead },
            new JsObject { ["HOM"] = country, ["FOE"] = foe }, 12);
        Assert.Empty(Diplomacy.Claims(state, country));
    }

    private static State ColonyState(out JsObject country, out JsObject target, double tr = 5000, double t = 0)
    {
        var neighbor = World.Map.Adj["MID"][0];
        var home = Province(neighbor, "Home");
        home["o"] = "HOM";
        home["ctl"] = "HOM";
        target = Province("MID", "Midlands");
        country = Country("HOM", "Home");
        country["tr"] = tr;
        country["tech"] = new JsObject { ["colonial"] = 1.0 };
        var state = StateWith(new JsObject { [neighbor] = home, ["MID"] = target },
            new JsObject { ["HOM"] = country }, t);
        return state;
    }

    [Fact]
    public void CanColonizeChecksReachabilityAndProvinceFlags()
    {
        var state = ColonyState(out var country, out var target);
        Assert.True(Diplomacy.CanColonize(state, country, target));
        target["o"] = "FOE";
        Assert.False(Diplomacy.CanColonize(state, country, target));
        target["o"] = null;
        target["waste"] = 1.0;
        Assert.False(Diplomacy.CanColonize(state, country, target));
        target["waste"] = 0.0;
        target["f"] = "L";
        Assert.False(Diplomacy.CanColonize(state, country, target));
        target["f"] = "U";
        target["colz"] = new JsObject { ["tag"] = "FOE", ["left"] = 1.0 };
        Assert.False(Diplomacy.CanColonize(state, country, target));
        target["colz"] = null;
        country["civ"] = false;
        Assert.False(Diplomacy.CanColonize(state, country, target));
        country["civ"] = true;
        country["tech"] = new JsObject();
        Assert.False(Diplomacy.CanColonize(state, country, target));
    }

    [Fact]
    public void CanColonizeGatesAfricanColoniesByYear()
    {
        var neighbor = World.Map.Adj["SEN"][0];
        var home = Province(neighbor, "Home");
        home["o"] = "HOM";
        home["ctl"] = "HOM";
        var target = Province("SEN", "Senegal");
        var country = Country("HOM", "Home");
        country["tech"] = new JsObject { ["colonial"] = 1.0 };
        var early = StateWith(new JsObject { [neighbor] = home, ["SEN"] = target },
            new JsObject { ["HOM"] = country }, 0);
        Assert.False(Diplomacy.CanColonize(early, country, target));
        var late = StateWith(new JsObject { [neighbor] = home, ["SEN"] = target },
            new JsObject { ["HOM"] = country }, 480);
        Assert.True(Diplomacy.CanColonize(late, country, target));
    }

    [Fact]
    public void ColonizeDeductsCostAndStartsColony()
    {
        var state = ColonyState(out var country, out var target);
        var result = Diplomacy.Colonize(state, country, target);
        Assert.True(Js.Truthy(result.Get("ok")));
        Assert.Equal("Settlers set out for Midlands.", Js.Str(result.Get("txt")));
        Assert.Equal(1950.0, Js.Num(country.Get("tr")));
        var colz = (JsObject)target["colz"]!;
        Assert.Equal("HOM", Js.Str(colz.Get("tag")));
        Assert.Equal(18.0, Js.Num(colz.Get("left")));
    }

    [Fact]
    public void ColonizeRefusesWhenTreasuryIsTooLow()
    {
        var state = ColonyState(out var country, out var target, tr: 1000);
        var result = Diplomacy.Colonize(state, country, target);
        Assert.False(Js.Truthy(result.Get("ok")));
        Assert.Equal("It costs 3050.", Js.Str(result.Get("txt")));
        Assert.Equal(1000.0, Js.Num(country.Get("tr")));
        Assert.Null(target["colz"]);
    }

    [Fact]
    public void ColonizeMonthCountsDownAndSettlesColony()
    {
        var province = Province("MID", "Isle", 200);
        province["colz"] = new JsObject { ["tag"] = "HOM", ["left"] = 2.0 };
        province["pops"] = new List<object?> { new JsObject { ["cash"] = 0.25 } };
        var country = Country("HOM", "Home");
        var state = StateWith(new JsObject { ["MID"] = province },
            new JsObject { ["HOM"] = country }, 1);
        Diplomacy.ColonizeMonth(state);
        Assert.Equal(1.0, Js.Num(((JsObject)province["colz"]!).Get("left")));
        Assert.Null(province["o"]);
        Assert.Empty((List<object?>)state.G["msgs"]!);
        Diplomacy.ColonizeMonth(state);
        Assert.Null(province["colz"]);
        Assert.Equal("HOM", Js.Str(province.Get("o")));
        Assert.Equal("HOM", Js.Str(province.Get("ctl")));
        Assert.Empty((List<object?>)province["core"]!);
        Assert.Equal(0.0, Js.Num(province.Get("col")));
        Assert.Equal(7.0, Js.Num(country.Get("pres")));
        Assert.Equal(1.0, Js.Num(((JsObject)((List<object?>)province["pops"]!)[0]!).Get("cash")));
        var msg = Assert.IsType<JsObject>(Assert.Single((List<object?>)state.G["msgs"]!));
        Assert.Equal("Home claims Isle as a colony.", Js.Str(msg.Get("txt")));
    }

    [Fact]
    public void AiWarMonthSkipsNonAiAndAtWarCountries()
    {
        var home = Country("HOM", "Home", alive: true, ai: false);
        var foe = Country("FOE", "Foe", alive: true, ai: true);
        foe["war"] = new List<object?> { 1.0 };
        var state = StateWith(new JsObject { ["MID"] = Province("MID", "Midlands") },
            new JsObject { ["HOM"] = home, ["FOE"] = foe }, 12);
        var before = state.FullText();
        Diplomacy.AiWarMonth(state);
        Assert.Equal(before, state.FullText());
    }
}
