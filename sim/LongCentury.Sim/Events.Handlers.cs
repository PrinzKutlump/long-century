#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// Event helpers from src/events.js (GD14a, split of #747). Card choices, the nation factory, eventsMonth and the
/// EVENTS rows are ported in GD14b; this file holds only the helpers that need no unported module.
/// </summary>
public static partial class Events
{
    private static object? Famine(State state)
    {
        if (!Owns(state, Ids.Gbr, Ids.Ire)) return null;
        state.G["famine"] = new JsObject { ["p"] = Ids.Ire, ["until"] = (double)state.T + 60 };
        Money.Msg(state, "politics",
            "Potato blight: famine grips Ireland. Hundreds of thousands will die or leave.");
        return null;
    }

    private static object? Year1848(State state)
    {
        var types = (JsObject)Tables.Get("PTYPES");
        foreach (var (tag, item) in state.Nations)
        {
            var country = (JsObject)item!;
            if (!Js.Truthy(country.Get("alive")) || !Js.Truthy(country.Get("civ")) ||
                !Js.StrictEquals(country.Get("gov"), "abs")) continue;
            var capital = Helpers.P(state, Js.Str(country.Get("cap")))!;
            var x = Js.Num(capital.Get("x"));
            var y = Js.Num(capital.Get("y"));
            if (!(x > 1250 && x < 1700 && y < 520)) continue;
            foreach (var province in Helpers.ProvsOf(state, tag))
                foreach (var popItem in (List<object?>)province["pops"]!)
                {
                    var group = (JsObject)popItem!;
                    var kind = Js.Str(group.Get("t"));
                    if (!(Js.Num(((JsObject)types[kind]!).Get("s")) > 0 || kind == Ids.Cra)) continue;
                    group["mil"] = Math.Min(10, Js.Num(group.Get("mil")) + 2.5);
                }
        }
        Money.Msg(state, "politics", "1848: revolution sweeps Europe's capitals.");
        return null;
    }

    private static object? Taiping(State state)
    {
        if (!Alive(state, Ids.Chi) || !Owns(state, Ids.Chi, Ids.Nan)) return null;
        RebelsIn(state, Ids.Nan, Ids.Chi, 30, 6);
        RebelsIn(state, Ids.Wuh, Ids.Chi, 16, 3);
        Money.Msg(state, "war", "The Taiping Heavenly Kingdom rises in the south of China.");
        return null;
    }

    private static bool ItalyOneReady(State state)
    {
        var sar = Helpers.C(state, Ids.Sar);
        var aus = Helpers.C(state, Ids.Aus);
        return sar is not null && aus is not null && Alive(state, Ids.Sar) && Alive(state, Ids.Aus) &&
            Owns(state, Ids.Aus, Ids.Lom) && WarEmpty(sar) && Js.Truthy(sar.Get("civ")) &&
            TruceOver(sar, Ids.Aus, state.T) && TruceOver(aus, Ids.Sar, state.T);
    }

    private static object? ItalyOne(State state)
    {
        var war = Diplomacy.DeclareWar(state, Ids.Sar, Ids.Aus,
            new JsObject { ["k"] = "conquer", ["tag"] = Ids.Aus, ["prov"] = Ids.Lom, ["hist"] = 1.0 });
        if (war is not null)
        {
            war["unify"] = Ids.Ita;
            StayOut(state, war, new[] { Ids.Rus, Ids.Pru });
        }
        if (war is not null && Alive(state, Ids.Fra) && !HasAlly(Helpers.C(state, Ids.Fra)!, Ids.Aus))
            PullIn(state, war, Ids.Fra, 1);
        return null;
    }

    private static bool ItalyTwoReady(State state) =>
        Alive(state, Ids.Sar) && (Owns(state, Ids.Sar, Ids.Lom) || Helpers.YearOf(state.T) >= 1866);

    private static object? ItalyTwo(State state)
    {
        foreach (var id in new[] { Ids.Tus, Ids.Rom, Ids.Nap, Ids.Pal })
        {
            var province = Helpers.P(state, id)!;
            var owner = province.Get("o");
            var roll = Helpers.Rng(state);
            if (roll < .35 && Js.StrictEquals(province.Get("c"), "italian") &&
                !IsGp(state, Js.Truthy(owner) ? Js.Str(owner) : "")) Plebiscite(state, Ids.Sar, id);
        }
        var year = Helpers.YearOf(state.T);
        return new[] { Ids.Tus, Ids.Rom, Ids.Nap, Ids.Pal, Ids.Lom }
            .All(id => Owns(state, Ids.Sar, id) || year > 1875);
    }

    private static bool ItalyThreeReady(State state)
    {
        var sar = Helpers.C(state, Ids.Sar);
        var aus = Helpers.C(state, Ids.Aus);
        if (sar is null || aus is null || !Alive(state, Ids.Sar) || !Alive(state, Ids.Aus)) return false;
        if (state.G.Get("ev") is not JsObject seen || !NotNil(seen.Get("italy1"))) return false;
        if (state.G.Get("unif") is JsObject routes && Js.Truthy(routes.Get(Ids.Ita))) return false;
        return !FormedAlive(state, Ids.Ita) && !Js.Truthy(sar.Get("formed")) && Owns(state, Ids.Aus, Ids.Lom) &&
            WarEmpty(sar) && Js.Truthy(sar.Get("civ")) && TruceOver(sar, Ids.Aus, state.T) &&
            TruceOver(aus, Ids.Sar, state.T);
    }

    private static object? ItalyThree(State state) => Handlers["italy1"].Run(state);

    private static bool GermanyOneReady(State state)
    {
        var prussia = Helpers.C(state, Ids.Pru);
        return prussia is not null && Alive(state, Ids.Pru) && Alive(state, Ids.Den) &&
            Owns(state, Ids.Den, Ids.Slh) && WarEmpty(prussia);
    }

    private static object? GermanyOne(State state)
    {
        var war = Diplomacy.DeclareWar(state, Ids.Pru, Ids.Den,
            new JsObject { ["k"] = "conquer", ["tag"] = Ids.Den, ["prov"] = Ids.Slh, ["hist"] = 1.0 });
        if (war is not null && Alive(state, Ids.Aus) && HasAlly(Helpers.C(state, Ids.Aus)!, Ids.Pru))
            PullIn(state, war, Ids.Aus, 1);
        return null;
    }

    private static bool GermanyTwoReady(State state)
    {
        var prussia = Helpers.C(state, Ids.Pru);
        var austria = Helpers.C(state, Ids.Aus);
        if (prussia is null || austria is null || !Alive(state, Ids.Pru) || !Alive(state, Ids.Aus)) return false;
        return WarEmpty(prussia) && WarEmpty(austria) && TruceOver(prussia, Ids.Aus, state.T) &&
            TruceOver(austria, Ids.Pru, state.T) &&
            (LandPow(state, Ids.Pru) >= .8 * LandPow(state, Ids.Aus) || Helpers.YearOf(state.T) >= 1869);
    }

    private static object? GermanyTwo(State state)
    {
        var prussia = Helpers.C(state, Ids.Pru)!;
        var austria = Helpers.C(state, Ids.Aus)!;
        prussia["ally"] = ((List<object?>)prussia["ally"]!)
            .Where(item => !Js.StrictEquals(item, Ids.Aus)).ToList();
        austria["ally"] = ((List<object?>)austria["ally"]!)
            .Where(item => !Js.StrictEquals(item, Ids.Pru)).ToList();
        var war = Diplomacy.DeclareWar(state, Ids.Pru, Ids.Aus,
            new JsObject { ["k"] = "humble", ["tag"] = Ids.Aus, ["hist"] = 1.0 });
        if (war is null) return null;
        foreach (var tag in new[] { Ids.Han, Ids.Sax, Ids.Bav, Ids.Wur })
            if (Alive(state, tag) && Helpers.Rng(state) < .5) PullIn(state, war, tag, 2);
        if (Alive(state, Ids.Sar) && WarEmpty(Helpers.C(state, Ids.Sar)!)) PullIn(state, war, Ids.Sar, 1);
        war["german"] = 1.0;
        war["unify"] = Ids.Ger;
        war["ws"] = 15.0;
        StayOut(state, war, new[] { Ids.Rus, Ids.Fra, Ids.Gbr });
        return null;
    }

    private static bool GermanyThreeReady(State state)
    {
        var prussia = Helpers.C(state, Ids.Pru);
        var france = Helpers.C(state, Ids.Fra);
        if (prussia is null || france is null || !Alive(state, Ids.Pru) || !Alive(state, Ids.Fra)) return false;
        return Owns(state, Ids.Fra, Ids.Lor) && WarEmpty(prussia) && WarEmpty(france) &&
            state.G.Get("ev") is JsObject seen && Js.Truthy(seen.Get("germany2"));
    }

    private static object? GermanyThree(State state)
    {
        var war = Diplomacy.DeclareWar(state, Ids.Pru, Ids.Fra,
            new JsObject { ["k"] = "conquer", ["tag"] = Ids.Fra, ["prov"] = Ids.Lor, ["hist"] = 1.0 });
        if (war is not null)
            foreach (var tag in new[] { Ids.Bav, Ids.Wur, Ids.Sax })
                if (Alive(state, tag) && Js.StrictEquals(Helpers.C(state, tag)!.Get("sphere"), Ids.Pru))
                    PullIn(state, war, tag, 1);
        return null;
    }

    private static bool GermanyFourReady(State state)
    {
        var prussia = Helpers.C(state, Ids.Pru);
        var austria = Helpers.C(state, Ids.Aus);
        if (prussia is null || austria is null || !Alive(state, Ids.Pru) || !Alive(state, Ids.Aus)) return false;
        if (state.G.Get("ev") is not JsObject seen || !NotNil(seen.Get("germany2"))) return false;
        if (state.G.Get("unif") is JsObject routes && Js.Truthy(routes.Get(Ids.Ger))) return false;
        return !FormedAlive(state, Ids.Ger) && !Js.Truthy(prussia.Get("formed")) &&
            WarEmpty(prussia) && WarEmpty(austria) && TruceOver(prussia, Ids.Aus, state.T) &&
            TruceOver(austria, Ids.Pru, state.T) &&
            (LandPow(state, Ids.Pru) >= .8 * LandPow(state, Ids.Aus) || Helpers.YearOf(state.T) >= 1872);
    }

    private static object? GermanyFour(State state) => Handlers["germany2"].Run(state);

    private static bool CivilWarReady(State state)
    {
        var usa = Helpers.C(state, Ids.Usa);
        return usa is not null && Alive(state, Ids.Usa) &&
            Js.Num(((JsObject)usa["reforms"]!).Get("slavery")) < 2 &&
            Owns(state, Ids.Usa, Ids.Ric) && Owns(state, Ids.Usa, Ids.Nol);
    }

    private static object? CivilWar(State state)
    {
        var union = Helpers.C(state, Ids.Usa)!;
        var south = new List<string> { Ids.Ric, Ids.Nol };
        if (Owns(state, Ids.Usa, Ids.Tex)) south.Add(Ids.Tex);
        SpawnNation(state, Ids.Csa, "Confederate States", "Confederate", "#8b8b6b", "american",
            "dem", Ids.Con, south, Ids.Usa);
        var share = Helpers.PopOf(state, Ids.Csa) /
            Math.Max(1, Helpers.PopOf(state, Ids.Csa) + Helpers.PopOf(state, Ids.Usa));
        var armies = ((List<object?>)state.G["armies"]!).Cast<JsObject>().ToList();
        var pool = new List<(JsObject Army, JsObject Unit)>();
        foreach (var army in armies)
            if (Js.StrictEquals(army.Get("o"), Ids.Usa) && !Js.Truthy(army.Get("naval")) &&
                !Js.Truthy(army.Get("reb")))
                foreach (var item in (List<object?>)army["u"]!)
                {
                    var unit = (JsObject)item!;
                    if (!Js.Truthy(unit.Get("mob"))) pool.Add((army, unit));
                }
        var taken = new HashSet<int>();
        var left = Math.Round(pool.Count * share);
        while (left > 0 && taken.Count < pool.Count)
        {
            var index = (int)Math.Floor(Helpers.Rng(state) * pool.Count);
            if (taken.Add(index)) left--;
        }
        var given = pool.Where((_, index) => taken.Contains(index)).Select(entry => entry.Unit).ToList();
        foreach (var army in armies)
            if (Js.StrictEquals(army.Get("o"), Ids.Usa))
                army["u"] = ((List<object?>)army["u"]!).Where(item => !given.Contains(item)).ToList();
        var kept = armies.Where(army => ((List<object?>)army["u"]!).Count > 0 ||
            !Js.StrictEquals(army.Get("o"), Ids.Usa) || Js.Truthy(army.Get("naval"))).ToList();
        var active = kept.Cast<object?>().ToList();
        state.G["armies"] = active;
        var half = (int)Math.Ceiling(given.Count / 2.0);
        var first = Military.NewArmy(state, Ids.Csa, Ids.Ric, false);
        first["u"] = given.Take(half).Cast<object?>().ToList();
        var secondLocation = Helpers.ProvsOf(state, Ids.Csa)
            .Any(province => Js.StrictEquals(province.Get("id"), Ids.Nol)) ? Ids.Nol : Ids.Ric;
        var second = Military.NewArmy(state, Ids.Csa, secondLocation, false);
        second["u"] = given.Skip(half).Cast<object?>().ToList();
        foreach (var army in new[] { first, second })
            if (((List<object?>)army["u"]!).Count > 0) active.Add(army);
        var war = Diplomacy.DeclareWar(state, Ids.Usa, Ids.Csa,
            new JsObject { ["k"] = "annex", ["tag"] = Ids.Csa, ["hist"] = 1.0 });
        if (war is not null) war["civil"] = 1.0;
        if (Js.Truthy(union.Get("ai"))) Military.Mobilize(state, union);
        Money.Msg(state, "war", "The Southern states secede: civil war in America.");
        return null;
    }
}
