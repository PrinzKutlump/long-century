#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class DiplomacyPeaceTests
{
    [Fact]
    public void PeaceTermsListsGoalFirstThenStandardTerms()
    {
        var (state, war, _, _) = MakeWar();
        var side1 = Diplomacy.PeaceTerms(state, war, 1);
        Assert.Equal("goal", Js.Str(side1[0].Get("key")));
        Assert.Equal(20.0, Js.Num(side1[0].Get("cost")));
        Assert.Equal("The war goal: humiliate", Js.Str(side1[0].Get("n")));
        Assert.Equal("reps", Js.Str(side1[^2].Get("key")));
        Assert.Equal(18.0, Js.Num(side1[^2].Get("cost")));
        Assert.Equal("Reparations: a quarter of their income for 5 years", Js.Str(side1[^2].Get("n")));
        Assert.Equal("hum", Js.Str(side1[^1].Get("key")));
        Assert.Equal(12.0, Js.Num(side1[^1].Get("cost")));
        Assert.Equal("Humiliate them: prestige changes hands", Js.Str(side1[^1].Get("n")));
        var side2 = Diplomacy.PeaceTerms(state, war, 2);
        Assert.DoesNotContain(side2, term => Js.Str(term.Get("key")) == "goal");
        Assert.Equal("reps", Js.Str(side2[^2].Get("key")));
        Assert.Equal("hum", Js.Str(side2[^1].Get("key")));
    }

    [Fact]
    public void PeaceTermsListsOccupiedProvinceAndExcludesGoalProvince()
    {
        var (state, war, att, def) = MakeWar("conquer");
        var province = state.PList.First(p => Js.StrictEquals(p.Get("o"), def));
        province["ctl"] = att;
        var goal = (JsObject)war["goal"]!;
        goal["prov"] = province.Get("id");
        var side1 = Diplomacy.PeaceTerms(state, war, 1);
        Assert.Equal("goal", Js.Str(side1[0].Get("key")));
        Assert.Equal("The war goal: take a province: " + province.Get("n"), Js.Str(side1[0].Get("n")));
        Assert.DoesNotContain(side1, term => Js.Str(term.Get("key")) == "prov" + Js.Str(province.Get("id")));
        goal["prov"] = null;
        var terms = Diplomacy.PeaceTerms(state, war, 1);
        Assert.Equal("prov" + Js.Str(province.Get("id")), Js.Str(terms[1].Get("key")));
        Assert.Equal("prov", Js.Str(terms[1].Get("k")));
        Assert.Equal(province.Get("id"), terms[1].Get("id"));
        Assert.Equal("Take " + province.Get("n"), Js.Str(terms[1].Get("n")));
        var occupied = state.PList.Count(p => Js.Truthy(p.Get("o")) && Js.StrictEquals(p.Get("o"), def) &&
            Js.StrictEquals(p.Get("ctl"), att));
        Assert.Equal(1, occupied);
    }

    [Fact]
    public void JudgePeaceDealExplainsEmptyCostlyOverLimitAndAccepted()
    {
        var (state, war, _, def) = MakeWar("humble", 10);
        state.G["t"] = 0.0;
        war["start"] = 0.0;
        var opponent = Country(state, def);
        opponent["we"] = 0.0;
        var empty = Diplomacy.JudgePeaceDeal(state, war, 1, Array.Empty<string>());
        Assert.False(Js.Truthy(empty.Get("ok")));
        Assert.Equal("Choose at least one term.", Js.Str(empty.Get("why")));
        Assert.Equal(0.0, Js.Num(empty.Get("cost")));
        Assert.Equal(10.0, Js.Num(empty.Get("sc")));
        Assert.Equal(7.0, Js.Num(empty.Get("lim")));
        Assert.Equal(0.0, Js.Num(empty.Get("n")));
        var costly = Diplomacy.JudgePeaceDeal(state, war, 1, new[] { "hum" });
        Assert.False(Js.Truthy(costly.Get("ok")));
        Assert.Equal("We have 10 war score; these terms cost 12.", Js.Str(costly.Get("why")));
        war["ws"] = 20.0;
        var over = Diplomacy.JudgePeaceDeal(state, war, 1, new[] { "reps" });
        Assert.False(Js.Truthy(over.Get("ok")));
        Assert.Equal($"{opponent.Get("n")} will not accept more than about 14 in terms.", Js.Str(over.Get("why")));
        war["ws"] = 100.0;
        var accepted = Diplomacy.JudgePeaceDeal(state, war, 1, new[] { "hum" });
        Assert.True(Js.Truthy(accepted.Get("ok")));
        Assert.Equal($"{opponent.Get("n")} would accept.", Js.Str(accepted.Get("why")));
        Assert.Equal(12.0, Js.Num(accepted.Get("cost")));
        Assert.Equal(100.0, Js.Num(accepted.Get("sc")));
        Assert.Equal(70.0, Js.Num(accepted.Get("lim")));
        Assert.Equal(1.0, Js.Num(accepted.Get("n")));
    }

    [Fact]
    public void ApplyPeaceDealAppliesReparationsHumiliationAndSphere()
    {
        var (state, war, att, def) = MakeWar("humble", 12);
        state.G["t"] = 10.0;
        state.G["dealsN"] = 0.0;
        var attacker = Country(state, att);
        var defender = Country(state, def);
        attacker["pres"] = 10.0;
        defender["pres"] = 5.0;
        var thirdTag = state.Nations.Keys.First(tag => tag != att && tag != def &&
            Js.Truthy(Country(state, tag).Get("alive")));
        var third = Country(state, thirdTag);
        third["sphere"] = def;
        third["overlord"] = def;
        var results = Diplomacy.ApplyPeaceDeal(state, war, 1, new[] { "hum", "reps", "sphere" });
        Assert.Equal(new[] { "reparations", "humiliation", "sphere ended" }, results);
        Assert.Equal(18.0, Js.Num(attacker["pres"]));
        Assert.Equal(0.0, Js.Num(defender["pres"]));
        Assert.Equal(1.0, Js.Num(state.G["dealsN"]));
        var owes = (List<object?>)defender["owes"]!;
        Assert.Single(owes);
        var agreement = (JsObject)owes[0]!;
        Assert.Equal(att, Js.Str(agreement.Get("to")));
        Assert.Equal(Canon.Write(Tables.Get("REPS_SHARE")), Canon.Write(agreement.Get("share")));
        Assert.Equal(70.0, Js.Num(agreement.Get("until")));
        Assert.Null(third.Get("sphere"));
        Assert.Null(third.Get("overlord"));
        Assert.DoesNotContain(war, (List<object?>)state.G["wars"]!);
    }

    [Fact]
    public void ApplyPeaceDealTakesOccupiedProvinceAndRenamesResult()
    {
        var (state, war, att, def) = MakeWar("humble", 12);
        var province = state.PList.First(p => Js.StrictEquals(p.Get("o"), def));
        province["ctl"] = att;
        var name = Js.Str(province.Get("n"));
        var key = "prov" + Js.Str(province.Get("id"));
        var results = Diplomacy.ApplyPeaceDeal(state, war, 1, new[] { key });
        Assert.Equal(new[] { name + " taken" }, results);
        Assert.Equal(att, Js.Str(province.Get("o")));
        Assert.DoesNotContain(war, (List<object?>)state.G["wars"]!);
    }

    [Fact]
    public void OfferPeaceEnforceRefusesBelowNeedThenEndsWar()
    {
        var (state, war, att, def) = MakeWar("humble", 19);
        var refused = Diplomacy.OfferPeace(state, war, "enforce");
        Assert.False(Js.Truthy(refused.Get("ok")));
        Assert.Equal("They refuse: we need war score 20, we have 19.", Js.Str(refused.Get("txt")));
        Assert.Contains(war, (List<object?>)state.G["wars"]!);
        war["ws"] = 20.0;
        var accepted = Diplomacy.OfferPeace(state, war, "enforce");
        Assert.True(Js.Truthy(accepted.Get("ok")));
        Assert.Equal("They accept our terms.", Js.Str(accepted.Get("txt")));
        Assert.DoesNotContain(war, (List<object?>)state.G["wars"]!);
        var history = (JsObject)Country(state, att)["lastWar"]!;
        Assert.Equal("won", Js.Str(((JsObject)history[def]!).Get("res")));
    }

    [Fact]
    public void EarlyWhitePeaceIsRefusedByAttackerUnlessLosing()
    {
        // The player is the defender; the computer attacker must answer the offer.
        static (State, JsObject) Setup(double ws, double ageMonths)
        {
            var (state, war, att, def) = MakeWar("humble", ws);
            war["att"] = new List<object?> { def };
            war["def"] = new List<object?> { att };
            war["start"] = (double)state.T - ageMonths;
            return (state, war);
        }

        var (s1, w1) = Setup(0, 0);
        var refused = Diplomacy.OfferPeace(s1, w1, "white");
        Assert.False(Js.Truthy(refused.Get("ok")));
        Assert.Equal("The attacker refuses peace in the first 12 months of a war unless it is losing.", Js.Str(refused.Get("txt")));

        var (s2, w2) = Setup(-15, 0); // the attacker is losing, so it accepts
        Assert.True(Js.Truthy(Diplomacy.OfferPeace(s2, w2, "white").Get("ok")));

        var (s3, w3) = Setup(0, 12); // twelve months in, the rule no longer applies
        Assert.True(Js.Truthy(Diplomacy.OfferPeace(s3, w3, "white").Get("ok")));
    }

    [Fact]
    public void OfferPeaceWhiteDealConcedeAndUnknownKinds()
    {
        var (state, war, _, _) = MakeWar("humble", -15);
        var refused = Diplomacy.OfferPeace(state, war, "white");
        Assert.False(Js.Truthy(refused.Get("ok")));
        Assert.Equal("They think they are winning.", Js.Str(refused.Get("txt")));
        war["start"] = -250.0;
        Assert.False(Js.Truthy(Diplomacy.OfferPeace(state, war, "white").Get("ok"))); // age alone buys nothing
        war["ws"] = -9.0;
        var white = Diplomacy.OfferPeace(state, war, "white");
        Assert.True(Js.Truthy(white.Get("ok")));
        Assert.Equal("Peace is made on the old borders.", Js.Str(white.Get("txt")));
        Assert.DoesNotContain(war, (List<object?>)state.G["wars"]!);

        var (s2, w2, _, _) = MakeWar("humble", 0);
        var empty = Diplomacy.OfferPeace(s2, w2, "deal", Array.Empty<string>());
        Assert.False(Js.Truthy(empty.Get("ok")));
        Assert.Equal("Choose at least one term.", Js.Str(empty.Get("txt")));
        w2["ws"] = 100.0;
        var deal = Diplomacy.OfferPeace(s2, w2, "deal", new[] { "hum" });
        Assert.True(Js.Truthy(deal.Get("ok")));
        Assert.Equal("Peace is signed: humiliation.", Js.Str(deal.Get("txt")));
        Assert.DoesNotContain(w2, (List<object?>)s2.G["wars"]!);

        var (s3, w3, _, _) = MakeWar("humble", 0);
        var concede = Diplomacy.OfferPeace(s3, w3, "concede");
        Assert.True(Js.Truthy(concede.Get("ok")));
        Assert.Equal("We concede.", Js.Str(concede.Get("txt")));
        Assert.DoesNotContain(w3, (List<object?>)s3.G["wars"]!);

        var (s4, w4, _, _) = MakeWar("humble", 0);
        var unknown = Diplomacy.OfferPeace(s4, w4, "bogus");
        Assert.False(Js.Truthy(unknown.Get("ok")));
        Assert.Equal("?", Js.Str(unknown.Get("txt")));
        Assert.Contains(w4, (List<object?>)s4.G["wars"]!);
    }

    [Fact]
    public void PeaceMonthCountsStalemateOncePerMonthAndEndsAtSix()
    {
        var (state, war, att, def) = MakeWar("humble", 0);
        Country(state, att)["we"] = 70.0;
        Country(state, def)["we"] = 70.0;
        state.G["t"] = 18.0;
        war["start"] = 0.0;
        Diplomacy.PeaceMonth(state);
        Assert.Equal(1.0, Js.Num(war.Get("stalemate")));
        Assert.Equal(18.0, Js.Num(war.Get("lastStalemateMonth")));
        Assert.Contains(war, (List<object?>)state.G["wars"]!);
        Diplomacy.PeaceMonth(state);
        Assert.Equal(1.0, Js.Num(war.Get("stalemate")));
        for (var month = 19; month <= 23; month++)
        {
            state.G["t"] = (double)month;
            Diplomacy.PeaceMonth(state);
        }
        Assert.DoesNotContain(war, (List<object?>)state.G["wars"]!);
    }

    [Fact]
    public void PeaceMonthAddsOccupationScoreAndAiTakesGoal()
    {
        var (state, war, att, def) = MakeWar("conquer", 99.5);
        var province = state.PList.First(p => Js.StrictEquals(p.Get("o"), def));
        ((JsObject)war["goal"]!)["prov"] = province.Get("id");
        province["ctl"] = att;
        state.G["t"] = 0.0;
        war["start"] = 0.0;
        Diplomacy.PeaceMonth(state);
        Assert.Equal(100.0, Js.Num(war.Get("ws")));
        Assert.Contains(war, (List<object?>)state.G["wars"]!);

        var (aiState, aiWar, aiAtt, aiDef) = MakeWar("humble", 20, ai: true);
        ((JsObject)aiWar["goal"]!)["hist"] = true;
        aiState.G["t"] = 0.0;
        aiWar["start"] = 0.0;
        Diplomacy.PeaceMonth(aiState);
        Assert.DoesNotContain(aiWar, (List<object?>)aiState.G["wars"]!);
        Assert.Equal(1.0, Js.Num(aiState.G["dealsN"]));
        Assert.Equal(0.0, Js.Num(aiState.G["t"]));
        var history = (JsObject)Country(aiState, aiAtt)["lastWar"]!;
        Assert.Equal("won", Js.Str(((JsObject)history[aiDef]!).Get("res")));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void WinningComputerOffersThePlayerTermsAndRefusingCosts(int winner)
    {
        var (state, war, att, def) = MakeWar("humble", winner == 1 ? 40 : -40);
        var player = state.Player!;
        if (winner == 1)
        {
            war["att"] = new List<object?> { def };
            war["def"] = new List<object?> { att };
        }
        var me = Country(state, player);
        me["we"] = 5.0;
        me["pres"] = 20.0;
        war["start"] = (double)state.T - 2;
        Diplomacy.PeaceMonth(state);
        var card = (JsObject)state.G["card"]!;
        Assert.EndsWith("offers peace", Js.Str(card.Get("title")));
        Assert.Equal(2, ((List<object?>)card["opts"]!).Count);

        Events.CardChoose(state, "no");
        Assert.Contains(war, (List<object?>)state.G["wars"]!);
        Assert.Equal(15.0, Js.Num(me["we"]));
        Assert.Equal(17.0, Js.Num(me["pres"]));
        Diplomacy.PeaceMonth(state);
        Assert.Null(state.G.Get("card")); // they do not ask again for six months

        state.G["t"] = (double)state.T + Diplomacy.PeaceOfferGapMonths;
        Diplomacy.PeaceMonth(state);
        Events.CardChoose(state, "yes");
        Assert.DoesNotContain(war, (List<object?>)state.G["wars"]!);
        Assert.Equal("lost", Js.Str(((JsObject)((JsObject)me["lastWar"]!).Get(
            Js.Str(Country(state, def).Get("tag")))!).Get("res")));
    }

    [Fact]
    public void ACrushedPlayerMustSignAndCanLoseTheNation()
    {
        var (state, war, att, def) = MakeWar("annex", 100);
        war["att"] = new List<object?> { def };
        war["def"] = new List<object?> { att };
        Diplomacy.PeaceMonth(state);
        var card = (JsObject)state.G["card"]!;
        Assert.EndsWith("dictates peace", Js.Str(card.Get("title")));
        Assert.Contains("with this our nation ends", Js.Str(card.Get("txt")));
        Assert.Single((List<object?>)card["opts"]!);
        Events.CardChoose(state, "yes");
        Assert.False(Js.Truthy(Country(state, att).Get("alive")));
        Assert.DoesNotContain(state.PList, p => Js.StrictEquals(p.Get("o"), att));
    }

    [Theory]
    [InlineData(15)]
    [InlineData(-15)]
    public void AQuietOldWarEndsInAnOfferOfTheOldBordersAtNoCost(int ws)
    {
        // The player defends; the attacker is computer run.
        var (state, war, att, def) = MakeWar("humble", ws > 0 ? ws : 5);
        war["att"] = new List<object?> { def };
        war["def"] = new List<object?> { att };
        war["start"] = (double)state.T - 37;
        var me = Country(state, att);
        me["we"] = 5.0;
        Diplomacy.PeaceMonth(state);
        var card = (JsObject)state.G["card"]!;
        Assert.Contains("old borders", Js.Str(card.Get("txt")));
        Events.CardChoose(state, "no");
        Assert.Equal(5.0, Js.Num(me["we"]));
        state.G["t"] = (double)state.T + Diplomacy.PeaceOfferGapMonths;
        Diplomacy.PeaceMonth(state);
        Events.CardChoose(state, "yes");
        Assert.DoesNotContain(war, (List<object?>)state.G["wars"]!);
    }

    [Fact]
    public void ACoalitionLosesNoLandToTheNationItAttacked()
    {
        var (state, war, att, def) = MakeWar("humble", -80);
        var province = state.PList.First(p => Js.StrictEquals(p.Get("o"), att));
        province["ctl"] = def;
        Assert.Contains(Diplomacy.PeaceTerms(state, war, 2), t => Js.Str(t.Get("k")) == "prov");
        ((JsObject)war["goal"]!)["k"] = "contain";
        Assert.DoesNotContain(Diplomacy.PeaceTerms(state, war, 2), t => Js.Str(t.Get("k")) == "prov");
    }

    /// <summary>The player is a junior ally on the losing side; the computer leader is about to give its land away.</summary>
    private static (State State, JsObject War, string Leader, string Enemy, JsObject Province) JuniorWar(int winner, double lead)
    {
        var (state, war, _, _) = MakeWar("humble", winner == 1 ? lead : -lead);
        var player = state.Player!;
        var others = state.Nations.Keys.Where(tag => tag != player && Js.Truthy(Country(state, tag).Get("alive")) &&
            state.PList.Any(p => Js.StrictEquals(p.Get("o"), tag))).Take(2).ToArray();
        var (leader, enemy) = (others[0], others[1]);
        war["att"] = winner == 1 ? new List<object?> { enemy } : new List<object?> { leader, player };
        war["def"] = winner == 1 ? new List<object?> { leader, player } : new List<object?> { enemy };
        ((JsObject)war["goal"]!)["tag"] = war["def"] is List<object?> d ? d[0] : null;
        foreach (var tag in new[] { leader, enemy })
            if (!((List<object?>)Country(state, tag)["war"]!).Contains("w900")) ((List<object?>)Country(state, tag)["war"]!).Add("w900");
        var province = state.PList.First(p => Js.StrictEquals(p.Get("o"), player));
        province["ctl"] = enemy;
        // A second, far larger province, so the occupied one is cheap enough to be asked for.
        var heartland = state.PList.First(p => Js.Truthy(p.Get("o")) && !Js.StrictEquals(p.Get("o"), player) &&
            !Js.StrictEquals(p.Get("o"), leader) && !Js.StrictEquals(p.Get("o"), enemy));
        heartland["o"] = heartland["ctl"] = player;
        heartland["pop"] = Js.Num(province.Get("pop")) * 100;
        Country(state, player)["we"] = 5.0;
        Country(state, player)["pres"] = 20.0;
        war["start"] = (double)state.T - 2;
        return (state, war, leader, enemy, province);
    }

    /// <summary>The computer draws which land to ask for, so try fresh wars until its peace would take ours.</summary>
    private static (State State, JsObject War, string Leader, string Enemy, JsObject Province) UntilAsked(int winner, double lead)
    {
        for (var seed = 1; seed <= 60; seed++)
        {
            var made = JuniorWar(winner, lead);
            made.State.G["seed"] = (double)seed;
            Diplomacy.PeaceMonth(made.State);
            if (made.State.G.Get("card") is JsObject) return made;
        }
        throw new InvalidOperationException("no peace ever asked for the junior ally's land");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void ALeaderCannotSignAwayOurLandUnasked(int winner)
    {
        var (state, war, _, enemy, province) = UntilAsked(winner, 80);
        var player = state.Player!;
        var card = (JsObject)state.G["card"]!;
        Assert.EndsWith("would sign away our land", Js.Str(card.Get("title")));
        Assert.Contains(Js.Str(province.Get("n")), Js.Str(card.Get("txt")));
        Assert.Equal(player, Js.Str(province.Get("o")));
        Assert.Contains(war, (List<object?>)state.G["wars"]!); // the peace waits

        Events.CardChoose(state, "no");
        Assert.DoesNotContain(war, (List<object?>)state.G["wars"]!);
        var next = Assert.IsType<JsObject>(Assert.Single((List<object?>)state.G["wars"]!,
            w => ((List<object?>)((JsObject)w!)["def"]!).Contains(player)));
        Assert.Equal(new object?[] { enemy }, ((List<object?>)next["att"]!).ToArray());
        Assert.Equal(new object?[] { player }, ((List<object?>)next["def"]!).ToArray());
        Assert.Equal(80.0, Js.Num(next["ws"]));
        Assert.Equal(province.Get("id"), ((JsObject)next["goal"]!).Get("prov"));
        Assert.Equal(player, Js.Str(province.Get("o")));
        Assert.Equal(enemy, Js.Str(province.Get("ctl")));
        Assert.Equal(15.0, Js.Num(Country(state, player)["we"]));
        Assert.Equal(17.0, Js.Num(Country(state, player)["pres"]));
    }

    [Fact]
    public void SigningTheLeadersPeaceGivesUpTheLandAndAtNinetyThereIsNoChoice()
    {
        var (state, war, _, enemy, province) = UntilAsked(1, 95);
        var card = (JsObject)state.G["card"]!;
        Assert.Single((List<object?>)card["opts"]!);
        Events.CardChoose(state, "yes");
        Assert.Equal(enemy, Js.Str(province.Get("o")));
        Assert.DoesNotContain(war, (List<object?>)state.G["wars"]!);
    }

    [Fact]
    public void FightingOnKeepsOurSphereAndLandRetakenFirstCostsNothing()
    {
        var (state, war, _, _, _) = UntilAsked(1, 80);
        var player = state.Player!;
        var friend = state.Nations.Keys.First(tag => tag != player && ((List<object?>)Country(state, tag)["war"]!).Count == 0 &&
            Js.Truthy(Country(state, tag).Get("alive")));
        Country(state, friend)["sphere"] = player;
        ((List<object?>)((JsObject)((JsObject)state.G["card"]!)["ctx"]!)["keys"]!).Add("sphere");
        Events.CardChoose(state, "no");
        Assert.Equal(player, Js.Str(Country(state, friend).Get("sphere")));

        var (s2, w2, _, _, province) = UntilAsked(1, 80);
        province["ctl"] = province["o"]; // we retake it before answering
        var me = Country(s2, s2.Player!);
        Events.CardChoose(s2, "no");
        Assert.Equal(5.0, Js.Num(me["we"]));
        Assert.Equal(s2.Player, Js.Str(province.Get("o")));
        Assert.DoesNotContain(w2, (List<object?>)s2.G["wars"]!);
    }

    private static JsObject Country(State state, string tag) => (JsObject)state.Nations[tag]!;

    private static string FirstAlive(State state, string except) => state.Nations.Keys.First(tag =>
        tag != except && Js.Truthy(Country(state, tag).Get("alive")));

    private static (State State, JsObject War, string Att, string Def) MakeWar(
        string goalKey = "humble", double ws = 0, bool ai = false)
    {
        var state = ai ? State.NewGame(7, null) : State.NewGame(7);
        var att = state.Player ?? FirstAlive(state, "");
        var def = FirstAlive(state, att);
        foreach (var (_, value) in state.Nations) ((JsObject)value!)["sphere"] = null;
        var war = new JsObject
        {
            ["id"] = "w900",
            ["att"] = new List<object?> { att },
            ["def"] = new List<object?> { def },
            ["goal"] = new JsObject { ["k"] = goalKey, ["tag"] = def, ["hist"] = false },
            ["ws"] = ws,
            ["start"] = (double)state.T,
        };
        ((List<object?>)state.G["wars"]!).Add(war);
        ((List<object?>)Country(state, att)["war"]!).Add("w900");
        ((List<object?>)Country(state, def)["war"]!).Add("w900");
        return (state, war, att, def);
    }
}
