#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// Event helpers from src/events.js (GD14a, split of #747). Card choices, the nation factory, eventsMonth and the
/// EVENTS rows are ported in GD14b; this file holds only the helpers that need no unported module.
/// </summary>
public static class Events
{
    // mkNation's reform tables in src/state.js.
    private static readonly string[] SlaveryList1 =
    {
        "GBR", "FRA", "NED", "BEL", "SWE", "DEN", "SWI", "SAR", "POR", "SPA", "PRU", "AUS", "RUS", "OTT",
        "GRE", "MEX", "CHL", "ARG", "URU", "PEU", "BOL", "CLM", "VNZ", "ECU", "UCA", "HAI", "PRG",
    };

    private static readonly string[] SlaveryList2 =
    {
        "GBR", "MEX", "CHL", "UCA", "CLM", "VNZ", "ECU", "PEU", "BOL", "ARG", "URU", "HAI",
    };

    private static readonly Dictionary<string, string[]> ModFree = new(StringComparer.Ordinal)
    {
        ["PUN"] = new[] { "a1" },
        ["EGY"] = new[] { "a1", "e1" },
    };

    /// <summary>July card, registered by the greatwar port (GD15).</summary>
    public static Action<State, JsObject, string>? JulyCard;

    /// <summary>modWestDo, registered by the regional port (GD15).</summary>
    public static Action<State, string>? Westernise;

    /// <summary>companyLahoreDo, registered by the regional port (GD15).</summary>
    public static Action<State>? CompanyLahore;

    /// <summary>Event choice builders by event id: static handlers here and history dispatches (GD14c).</summary>
    public static readonly Dictionary<string, Func<State, JsObject?>> EventChoiceBuilders = new(StringComparer.Ordinal);

    public static bool Alive(State state, string tag) =>
        Helpers.C(state, tag) is { } country && Js.Truthy(country.Get("alive"));

    /// <summary>annexAll(winner,loser): every province of the loser changes hands.</summary>
    public static void AnnexAll(State state, string winner, string loser)
    {
        foreach (var province in Helpers.ProvsOf(state, loser).ToList())
            Politics.TransferProvince(state, province, winner);
    }

    /// <summary>plebisciteDo(to,id): the province joins when it has another owner and the target is alive.</summary>
    public static bool PlebisciteDo(State state, string to, string id)
    {
        var province = Helpers.P(state, id)!;
        var owner = province.Get("o");
        if (!Js.Truthy(owner) || Js.StrictEquals(owner, to) || !Alive(state, to)) return false;
        Politics.TransferProvince(state, province, to);
        Money.Msg(state, "politics",
            $"A plebiscite joins {Js.Str(province.Get("n"))} to {Js.Str(Helpers.C(state, to)!.Get("n"))}.");
        return true;
    }

    /// <summary>annexSphereDo(lord,t): annex a sphere member and add five infamy.</summary>
    public static void AnnexSphereDo(State state, string lord, string tag)
    {
        var lordCountry = Helpers.C(state, lord);
        var member = Helpers.C(state, tag);
        if (lordCountry is null || member is null || !Js.Truthy(lordCountry.Get("alive")) ||
            !Js.Truthy(member.Get("alive"))) return;
        AnnexAll(state, lord, tag);
        lordCountry["infamy"] = Js.Num(lordCountry.Get("infamy")) + 5;
        Money.Msg(state, "diplomacy",
            $"{Js.Str(member.Get("n"))} is annexed by {Js.Str(lordCountry.Get("n"))}.");
    }

    /// <summary>rebelsIn(id,vs,inf,cav): mkArmy("REB",...) with inf infantry then cav cavalry.</summary>
    public static void RebelsIn(State state, string id, string vs, double inf, double cav)
    {
        var army = Military.NewArmy(state, "REB", id, false);
        var units = new List<object?>();
        AddUnits(units, "inf", inf);
        AddUnits(units, "cav", cav);
        army["u"] = units;
        army["reb"] = new JsObject { ["key"] = "I:REA", ["vs"] = vs };
        ((List<object?>)state.G["armies"]!).Add(army);
    }

    private static void AddUnits(List<object?> units, string kind, double count)
    {
        for (double i = 0; i < count; i++)
            units.Add(new JsObject { ["k"] = kind, ["str"] = 1.0, ["org"] = 1.0 });
    }

    /// <summary>mutiny(sz): the Delhi and Calcutta risings.</summary>
    public static void Mutiny(State state, double size)
    {
        if (size <= 0) return;
        RebelsIn(state, "DEL", "GBR", size, Math.Ceiling(size / 5));
        RebelsIn(state, "CAL", "GBR", Math.Ceiling(size * .55), 1);
    }

    /// <summary>landPow(t): strength of the country's land armies, rebels and fleets left out.</summary>
    public static double LandPow(State state, string tag) => Military.TotalLandStrength(state, tag);

    /// <summary>stayOut(w,tags): remove tags from a war, except its two original sides.</summary>
    public static void StayOut(State state, JsObject? war, IEnumerable<string> tags)
    {
        if (war is null) return;
        var attackers = (List<object?>)war["att"]!;
        var defenders = (List<object?>)war["def"]!;
        foreach (var tag in tags)
        {
            var country = Helpers.C(state, tag);
            if (country is null || Js.StrictEquals(attackers.FirstOrDefault(), tag) ||
                Js.StrictEquals(defenders.FirstOrDefault(), tag)) continue;
            if (!attackers.Any(item => Js.StrictEquals(item, tag)) &&
                !defenders.Any(item => Js.StrictEquals(item, tag))) continue;
            attackers = attackers.Where(item => !Js.StrictEquals(item, tag)).ToList();
            defenders = defenders.Where(item => !Js.StrictEquals(item, tag)).ToList();
            war["att"] = attackers;
            war["def"] = defenders;
            var memberships = (List<object?>)country["war"]!;
            country["war"] = memberships
                .Where(item => !Js.StrictEquals(item, war.Get("id"))).ToList();
        }
    }

    /// <summary>claimAfrica(c,n): claim up to n free African provinces, richest first.</summary>
    public static int ClaimAfrica(State state, JsObject country, double n)
    {
        var free = state.PList.Where(province => !Js.Truthy(province.Get("o")) &&
            !Js.Truthy(province.Get("waste")) && !Js.Truthy(province.Get("colz")) &&
            province.Get("f") is string flags && flags.Contains('U') &&
            Diplomacy.AfricaColonies.Contains(Js.Str(province.Get("id")))).ToList();
        World.JsSort(free, (a, b) => Js.Num(b.Get("pop")) - Js.Num(a.Get("pop")));
        var claimed = 0;
        foreach (var province in free)
        {
            if (claimed >= n) break;
            province["colz"] = new JsObject { ["tag"] = country.Get("tag"), ["left"] = 12.0 };
            claimed++;
        }
        return claimed;
    }

    /// <summary>mkNation (src/state.js): the nation object in JS key order.</summary>
    public static JsObject MkNation(State state, JsObject spec)
    {
        var civ = Js.Truthy(spec.Get("civ"));
        var reforms = new JsObject();
        foreach (var reform in Tables.List("REFORMS").Cast<JsObject>())
            reforms[Js.Str(reform.Get("id"))] = 0.0;
        var gov = Js.Str(spec.Get("gov"));
        if (gov is "const" or "dem")
        {
            reforms["press"] = 1.0;
            reforms["parties"] = 1.0;
            reforms["meet"] = 1.0;
        }
        if (gov == "dem")
        {
            reforms["vote"] = 2.0;
            reforms["press"] = 2.0;
            reforms["parties"] = 3.0;
            reforms["system"] = 1.0;
        }
        var tag = Js.Str(spec.Get("tag"));
        if (SlaveryList1.Contains(tag))
            reforms["slavery"] = tag is "GBR" or "FRA" ? 2.0 : reforms["slavery"];
        if (SlaveryList2.Contains(tag)) reforms["slavery"] = 2.0;

        var known = new JsObject();
        var counts = (List<object?>)spec["tech"]!;
        var fields = new[] { "army", "navy", "com", "cul", "ind" };
        for (var i = 0; i < fields.Length; i++)
        {
            var matching = Tables.List("TECHS").Cast<JsObject>()
                .Where(tech => Js.StrictEquals(tech.Get("f"), fields[i])).ToList();
            World.JsSort(matching, (a, b) => Js.Num(a.Get("y")) - Js.Num(b.Get("y")));
            foreach (var tech in matching.Take((int)Js.Num(counts[i])))
                known[Js.Str(tech.Get("id"))] = 1.0;
        }

        var party = (JsObject)((JsObject)Tables.Get("PARTY_OF"))[Js.Str(spec.Get("ideo"))]!;
        var government = (JsObject)((JsObject)Tables.Get("GOVS"))[gov]!;
        var elect = Js.Truthy(government.Get("elect"))
            ? 24 + Math.Floor(Helpers.Rng(state) * 36) : 0.0;
        var modStart = Tables.Get("MOD_START") is JsObject starts &&
            starts.TryGetValue(tag, out var start) && start is not null and not JsUndefined
            ? Js.Num(start) : 3.0;
        var modRef = civ
            ? new List<object?>()
            : new List<object?>(ModFree.TryGetValue(tag, out var free) ? free : Array.Empty<string>());
        var nation = new JsObject
        {
            ["tag"] = tag, ["modern"] = civ ? 100.0 : modStart, ["modRef"] = modRef,
            ["aiResearchBias"] = Js.Truthy(spec.Get("aiResearchBias")) ? spec.Get("aiResearchBias") : null,
            ["n"] = spec.Get("n"), ["adj"] = spec.Get("adj"), ["col"] = spec.Get("col"),
            ["cap"] = spec.Get("cap"), ["gov"] = gov, ["ideo"] = Js.Str(spec.Get("ideo")),
            ["cul"] = spec.Get("cul"),
            ["acc"] = new List<object?>(((List<object?>)spec["acc"]!).ToList()),
            ["lit"] = spec.Get("lit"), ["civ"] = civ, ["pres"] = spec.Get("pres"),
            ["tr"] = 0.0, ["debt"] = 0.0, ["tax"] = new List<object?> { .35, .3, .25 },
            ["tariff"] = civ ? .2 : .1,
            ["sp"] = new JsObject { ["edu"] = .6, ["adm"] = .7, ["soc"] = 0.0, ["mil"] = .6 },
            ["econ"] = party.Get("econ"), ["trade"] = party.Get("trade"), ["cit"] = party.Get("cit"),
            ["reforms"] = reforms, ["tech"] = known, ["rp"] = 0.0, ["res"] = null,
            ["resQ"] = new List<object?>(), ["elect"] = elect,
            ["rel"] = new JsObject(), ["ally"] = new List<object?>(), ["war"] = new List<object?>(),
            ["truce"] = new JsObject(), ["inf"] = new JsObject(), ["sphere"] = null, ["infamy"] = 0.0,
            ["we"] = 0.0, ["ai"] = true, ["alive"] = true,
            ["eff"] = new JsObject { ["tax"] = .6, ["admin"] = .6 },
            ["stat"] = new JsObject { ["N"] = new JsObject(), ["pop"] = 0.0 },
            ["prog"] = new JsObject(), ["hist"] = new List<object?>(),
            ["bp"] = Politics.CopyObject(state.G.Get("price")),
            ["fill"] = new JsObject(), ["sold"] = new JsObject(), ["impSh"] = new JsObject(),
        };
        if (Js.Truthy(state.G.Get("ext"))) nation["ext"] = new JsObject();
        return nation;
    }

    /// <summary>spawnNation(tag,n,adj,col,cul,gov,ideo,provs,from) from src/events.js.</summary>
    public static JsObject SpawnNation(State state, string tag, string name, string adj, string col, string cul,
        string gov, string ideo, IReadOnlyList<string> provinces, string from)
    {
        var source = Helpers.C(state, from)!;
        var nation = MkNation(state, new JsObject
        {
            ["tag"] = tag, ["n"] = name, ["adj"] = adj, ["col"] = col, ["cap"] = provinces[0],
            ["gov"] = gov, ["ideo"] = ideo, ["cul"] = cul, ["acc"] = new List<object?>(),
            ["lit"] = source.Get("lit"), ["civ"] = source.Get("civ"), ["pres"] = 10.0,
            ["tech"] = new List<object?> { 0.0, 0.0, 0.0, 0.0, 0.0 },
        });
        nation["alive"] = true;
        state.Nations[tag] = nation;
        nation["tech"] = Politics.CopyObject(source["tech"]);
        nation["reforms"] = Politics.CopyObject(source["reforms"]);
        foreach (var (otherTag, item) in state.Nations)
        {
            var other = (JsObject)item!;
            ((JsObject)other["rel"]!)[tag] = 0.0;
            ((JsObject)nation["rel"]!)[otherTag] = 0.0;
        }
        foreach (var id in provinces) Politics.TransferProvince(state, Helpers.P(state, id)!, tag);
        nation["ai"] = !Js.StrictEquals(tag, state.Player);
        var income = ((JsObject)source["stat"]!).Get("inc");
        nation["tr"] = (Js.Truthy(income) ? Js.Num(income) : 1000) * 3;
        nation["stat"] = new JsObject { ["N"] = new JsObject(), ["pop"] = Helpers.PopOf(state, tag) };
        return nation;
    }

    /// <summary>humanSeat(t): the tag is the human player's living, non-AI nation.</summary>
    public static bool HumanSeat(State state, string tag) =>
        !string.IsNullOrEmpty(tag) && tag == state.Player && Helpers.C(state, tag) is { } country &&
        !Js.Truthy(country.Get("ai"));

    /// <summary>nameOf(t): "the rebels" for REB, else the nation name.</summary>
    public static string NameOf(State state, string tag)
    {
        if (tag == "REB") return "the rebels";
        return Helpers.C(state, tag) is { } country ? Js.Str(country.Get("n")) : tag;
    }

    /// <summary>cardOpen(c): the player has no AI and no open card.</summary>
    public static bool CardOpen(State state, JsObject card)
    {
        var player = state.Player;
        if (string.IsNullOrEmpty(player) || Helpers.C(state, player) is not { } country ||
            Js.Truthy(country.Get("ai")) || Js.Truthy(state.G.Get("card"))) return false;
        var value = new JsObject { ["t"] = state.G["t"] };
        foreach (var (key, entry) in card) value[key] = entry;
        state.G["card"] = value;
        Money.Msg(state, "politics", "A decision awaits: " + Js.Str(value.Get("title")) + ".");
        return true;
    }

    /// <summary>cardChoose(k): records the choice and runs the branch for its kind.</summary>
    public static JsObject? CardChoose(State state, string key)
    {
        if (state.G.Get("card") is not JsObject card) return null;
        var option = ((List<object?>)card["opts"]!).Cast<JsObject>()
            .FirstOrDefault(candidate => Js.StrictEquals(candidate.Get("k"), key));
        if (option is null) return null;
        state.G["card"] = null;
        var choices = state.G["choices"] as List<object?> ?? new List<object?>();
        state.G["choices"] = choices;
        choices.Add(new JsObject
        {
            ["t"] = state.G["t"],
            ["id"] = Js.Truthy(card.Get("id")) ? card.Get("id") : card.Get("kind"),
            ["title"] = card.Get("title"), ["k"] = option.Get("k"), ["label"] = option.Get("label"),
            ["history"] = card.Get("history"),
        });
        var kind = Js.Str(card.Get("kind"));
        if (kind == "cong")
            Diplomacy.ResolveCongress(state, (JsObject)card["ctx"]!, Js.Str(option.Get("k")));
        else if (kind == "july")
            JulyCard?.Invoke(state, card, Js.Str(option.Get("k")));
        else if (kind == "dec")
            DecRun(state, (JsObject)card["ctx"]!, Js.Str(option.Get("k")));
        else
        {
            var builder = EventChoiceBuilders.TryGetValue(Js.Str(card.Get("id")), out var found) ? found : null;
            var built = builder?.Invoke(state);
            if (built?["opts"] is List<object?> builtOptions)
            {
                var chosen = builtOptions.Cast<JsObject>()
                    .FirstOrDefault(candidate => Js.StrictEquals(candidate.Get("k"), option.Get("k")));
                if (chosen?["run"] is Action run) run();
            }
        }
        return option;
    }

    /// <summary>cardDefault(): the card's default option, else its first.</summary>
    public static void CardDefault(State state)
    {
        if (state.G.Get("card") is not JsObject card) return;
        var options = ((List<object?>)card["opts"]!).Cast<JsObject>().ToList();
        var chosen = options.FirstOrDefault(candidate => Js.StrictEquals(candidate.Get("k"), card.Get("def")))
            ?? options[0];
        CardChoose(state, Js.Str(chosen.Get("k")));
    }

    /// <summary>askHuman(tag,ctx,title,txt,yes,no): opens a yes/no card for the human seat.</summary>
    public static bool AskHuman(State state, string tag, JsObject context, string title, string text,
        (string Label, string Text) yes, (string Label, string Text) no)
    {
        if (!HumanSeat(state, tag)) return false;
        return CardOpen(state, new JsObject
        {
            ["kind"] = "dec", ["ctx"] = context, ["title"] = title, ["txt"] = text, ["def"] = "yes",
            ["opts"] = new List<object?>
            {
                new JsObject { ["k"] = "yes", ["label"] = yes.Label, ["txt"] = yes.Text },
                new JsObject { ["k"] = "no", ["label"] = no.Label, ["txt"] = no.Text },
            },
        });
    }

    private static List<object?> WarSide(JsObject war, string side) => (List<object?>)war[side]!;

    /// <summary>pullIn(w,t,side): asks the human, otherwise joins the war at once.</summary>
    public static void PullIn(State state, JsObject war, string tag, int side)
    {
        var attacker = Js.Str(WarSide(war, "att")[0]);
        var defender = Js.Str(WarSide(war, "def")[0]);
        var ally = side == 1 ? attacker : defender;
        var context = new JsObject
        {
            ["a"] = "join", ["w"] = war.Get("id"), ["t"] = tag, ["side"] = (double)side,
        };
        if (AskHuman(state, tag, context, "Called into a war",
            NameOf(state, attacker) + " and " + NameOf(state, defender) + " are at war, and " +
            NameOf(state, ally) + " calls on us.",
            ("Join the war", "We enter the war on " + NameOf(state, ally) + "'s side, as an allied nation would."),
            ("Stay out", "We stay neutral. No war, no gains."))) return;
        Diplomacy.JoinWar(state, war, tag, side);
    }

    /// <summary>toSphere(t,lord).</summary>
    public static void ToSphere(State state, string tag, string lord)
    {
        if (!Alive(state, tag)) return;
        var context = new JsObject { ["a"] = "sphere", ["t"] = tag, ["lord"] = lord };
        if (AskHuman(state, tag, context, "A great neighbour offers its leadership",
            NameOf(state, lord) + " claims leadership over us.",
            ("Accept", "We enter " + NameOf(state, lord) + "'s sphere."),
            ("Refuse", "We stay as we are."))) return;
        var country = Helpers.C(state, tag)!;
        country["sphere"] = lord;
        country["overlord"] = null;
    }

    /// <summary>toAnnex(lord,t,why).</summary>
    public static void ToAnnex(State state, string lord, string tag, string? why)
    {
        if (!Alive(state, tag)) return;
        var title = string.IsNullOrEmpty(why) ? "Union with " + NameOf(state, lord) : why;
        var context = new JsObject { ["a"] = "annex", ["lord"] = lord, ["t"] = tag };
        if (AskHuman(state, tag, context, title, NameOf(state, lord) + " asks us to join it outright.",
            ("Join " + NameOf(state, lord),
                "Our lands and people join " + NameOf(state, lord) + " and our state ends."),
            ("Remain independent", "We keep our state. Nothing changes."))) return;
        AnnexAll(state, lord, tag);
    }

    /// <summary>decRun(ctx,k): applies a yes/no decision card's "yes" branch.</summary>
    public static void DecRun(State state, JsObject context, string key)
    {
        if (key != "yes") return;
        var tag = Js.Str(context.Get("t"));
        var lord = Js.Str(context.Get("lord"));
        switch (Js.Str(context.Get("a")))
        {
            case "join":
                var wars = state.G["wars"] as List<object?> ?? new List<object?>();
                var war = wars.Cast<JsObject>()
                    .FirstOrDefault(candidate => Js.StrictEquals(candidate.Get("id"), context.Get("w")));
                if (war is not null && Alive(state, tag))
                    Diplomacy.JoinWar(state, war, tag, (int)Js.Num(context.Get("side")));
                break;
            case "sphere":
                if (Alive(state, tag))
                {
                    var country = Helpers.C(state, tag)!;
                    country["sphere"] = context.Get("lord");
                    country["overlord"] = null;
                }
                break;
            case "annex":
                if (Alive(state, tag) && Alive(state, lord)) AnnexAll(state, lord, tag);
                break;
            case "plebiscite":
                PlebisciteDo(state, Js.Str(context.Get("to")), Js.Str(context.Get("id")));
                break;
            case "annexSphere":
                AnnexSphereDo(state, lord, tag);
                break;
            case "westernise":
                Westernise?.Invoke(state, tag);
                break;
            case "companyLahore":
                CompanyLahore?.Invoke(state);
                break;
        }
    }

    /// <summary>plebiscite(to,id): asks the owner, then joins the province on "Hold the vote".</summary>
    public static bool Plebiscite(State state, string to, string id)
    {
        var province = Helpers.P(state, id)!;
        var owner = province.Get("o");
        if (!Js.Truthy(owner) || Js.StrictEquals(owner, to)) return false;
        var context = new JsObject { ["a"] = "plebiscite", ["to"] = to, ["id"] = id };
        var name = Js.Str(province.Get("n"));
        if (AskHuman(state, Js.Str(owner), context, "A plebiscite in " + name,
            "The people of " + name + " are asked whether they wish to join " + NameOf(state, to) + ".",
            ("Hold the vote", "The province joins " + NameOf(state, to) + "."),
            ("Refuse the vote", "We keep the province."))) return true;
        return PlebisciteDo(state, to, id);
    }

    /// <summary>evWar(a,d,goal,joinD,joinA): declare and pull in the listed joiners at 80% each.</summary>
    public static JsObject? EvWar(State state, string attacker, string defender, object? goal,
        string[]? joinDefenders = null, string[]? joinAttackers = null)
    {
        var war = Diplomacy.DeclareWar(state, attacker, defender, goal);
        if (war is null) return null;
        foreach (var tag in joinDefenders ?? Array.Empty<string>())
            if (Alive(state, tag) && !WarSide(war, "att").Any(item => Js.StrictEquals(item, tag)) &&
                Helpers.Rng(state) < .8) PullIn(state, war, tag, 2);
        foreach (var tag in joinAttackers ?? Array.Empty<string>())
            if (Alive(state, tag) && !WarSide(war, "def").Any(item => Js.StrictEquals(item, tag)) &&
                Helpers.Rng(state) < .8) PullIn(state, war, tag, 1);
        return war;
    }

    /// <summary>crimea(): the 1853 war.</summary>
    public static JsObject? Crimea(State state) => EvWar(state, "RUS", "OTT",
        new JsObject { ["k"] = "humble", ["tag"] = "OTT", ["hist"] = 1.0 }, new[] { "GBR", "FRA" });

    /// <summary>incOf(c): stat.inc, or 1000.</summary>
    public static double IncOf(JsObject country) =>
        country["stat"] is JsObject stat && Js.Truthy(stat.Get("inc")) ? Js.Num(stat.Get("inc")) : 1000;

    /// <summary>pay(c,x): take x from the treasury.</summary>
    public static void Pay(JsObject country, double amount) =>
        country["tr"] = Js.Num(country.Get("tr")) - amount;

    /// <summary>ev(id): the EVENTS row with this id.</summary>
    public static JsObject? Ev(State state, string id) => Tables.List("EVENTS").Cast<JsObject>()
        .FirstOrDefault(row => Js.StrictEquals(row.Get("id"), id));

    /// <summary>evAt(id,n): clear the event and keep it from firing for n months.</summary>
    public static void EvAt(State state, string id, double months)
    {
        var seen = state.G["ev"] as JsObject ?? new JsObject();
        state.G["ev"] = seen;
        var wait = state.G["evWait"] as JsObject ?? new JsObject();
        state.G["evWait"] = wait;
        seen.Remove(id);
        wait[id] = Js.Num(state.G.Get("t")) + months;
    }
}
