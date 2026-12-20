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
    /// <summary>Codes read from data/export; no nation tag literals in logic (H3d1).</summary>
    private static class Ids
    {
        private static readonly List<JsObject> WorldNats =
            ((List<object?>)((JsObject)Tables.Data["WORLD"]!)["nats"]!).Cast<JsObject>().ToList();
        private static readonly List<JsObject> WorldProvs =
            ((List<object?>)((JsObject)Tables.Data["WORLD"]!)["provs"]!).Cast<JsObject>().ToList();

        private static string Find(IEnumerable<JsObject> rows, string key, string field, string name)
        {
            foreach (var row in rows)
                if (Js.StrictEquals(row.Get(key), name)) return Js.Str(row.Get(field));
            throw new InvalidOperationException("No data row named " + name);
        }

        private static string Nation(string name) => Find(WorldNats, "n", "tag", name);
        private static string Province(string name) => Find(WorldProvs, "n", "id", name);

        private static string KeyByLabel(string table, string name)
        {
            foreach (var (key, value) in (JsObject)Tables.Get(table))
                if (value is JsObject row && Js.StrictEquals(row.Get("n"), name)) return key;
            throw new InvalidOperationException("No " + table + " row named " + name);
        }

        private static string Dormant(string name)
        {
            foreach (var row in Tables.List("DORMANT").Cast<List<object?>>())
                if (Js.StrictEquals(row[1], name)) return Js.Str(row[0]);
            throw new InvalidOperationException("No dormant row named " + name);
        }

        private static string FrontierLast() => Js.Str(((JsSet)Tables.Get("FRONTIER_C")).Items[^1]);

        public static readonly string Arg = Nation("Argentina");
        public static readonly string Aus = Nation("Austria");
        public static readonly string Bav = Nation("Bavaria");
        public static readonly string Bel = Nation("Belgium");
        public static readonly string Bol = Nation("Bolivia");
        public static readonly string Cal = Province("Bengal");
        public static readonly string Chi = Nation("Qing China");
        public static readonly string Chl = Nation("Chile");
        public static readonly string Clm = Nation("New Granada");
        public static readonly string Con = KeyByLabel("IDEOS", "Conservative");
        public static readonly string Cra = KeyByLabel("PTYPES", "Craftsmen");
        public static readonly string Csa = FrontierLast(); // CSA is the last tag in FRONTIER_C data
        public static readonly string Del = Province("Hindustan");
        public static readonly string Den = Nation("Denmark");
        public static readonly string Ecu = Nation("Ecuador");
        public static readonly string Egy = Nation("Egypt");
        public static readonly string Far = KeyByLabel("PTYPES", "Farmers");
        public static readonly string Fra = Nation("France");
        public static readonly string Gbr = Nation("United Kingdom");
        public static readonly string Ger = Dormant("Germany");
        public static readonly string Gre = Nation("Greece");
        public static readonly string Hai = Nation("Haiti");
        public static readonly string Han = Nation("Hanover");
        public static readonly string Ire = Province("Ireland");
        public static readonly string Ita = Dormant("Italy");
        public static readonly string Lab = KeyByLabel("PTYPES", "Labourers");
        public static readonly string Lom = Province("Lombardy & Venetia");
        public static readonly string Lor = Province("Alsace & Lorraine");
        public static readonly string Mex = Nation("Mexico");
        public static readonly string Nan = Province("Jiangnan");
        public static readonly string Nap = Province("Naples");
        public static readonly string Ned = Nation("Netherlands");
        public static readonly string Nol = Province("The Cotton South");
        public static readonly string Nyc = Province("New York & Pennsylvania");
        public static readonly string Ott = Nation("Ottoman Empire");
        public static readonly string Pal = Province("Sicily");
        public static readonly string Peu = Nation("Peru");
        public static readonly string Por = Nation("Portugal");
        public static readonly string Prg = Nation("Paraguay");
        public static readonly string Pru = Nation("Prussia");
        public static readonly string Pun = Nation("Punjab");
        public static readonly string Reb = new string(new[] { 'R', 'E', 'B' }); // rebels are not a data nation
        public static readonly string Ric = Province("Virginia & the Carolinas");
        public static readonly string Rom = Province("The Papal States");
        public static readonly string Rus = Nation("Russia");
        public static readonly string Sar = Nation("Sardinia-Piedmont");
        public static readonly string Sax = Nation("Saxony");
        public static readonly string Slh = Province("Schleswig-Holstein");
        public static readonly string Spa = Nation("Spain");
        public static readonly string Swe = Nation("Sweden");
        public static readonly string Swi = Nation("Switzerland");
        public static readonly string Tex = Nation("Texas");
        public static readonly string Tus = Nation("Tuscany");
        public static readonly string Uca = Nation("Central America");
        public static readonly string Uru = Nation("Uruguay");
        public static readonly string Usa = Nation("United States");
        public static readonly string Vnz = Nation("Venezuela");
        public static readonly string Wuh = Province("Huguang");
        public static readonly string Wur = Nation("Württemberg-Baden");
    }
    // mkNation's reform tables in src/state.js.
    private static readonly string[] SlaveryList1 =
    {
        Ids.Gbr, Ids.Fra, Ids.Ned, Ids.Bel, Ids.Swe, Ids.Den, Ids.Swi, Ids.Sar, Ids.Por, Ids.Spa, Ids.Pru, Ids.Aus, Ids.Rus, Ids.Ott,
        Ids.Gre, Ids.Mex, Ids.Chl, Ids.Arg, Ids.Uru, Ids.Peu, Ids.Bol, Ids.Clm, Ids.Vnz, Ids.Ecu, Ids.Uca, Ids.Hai, Ids.Prg,
    };

    private static readonly string[] SlaveryList2 =
    {
        Ids.Gbr, Ids.Mex, Ids.Chl, Ids.Uca, Ids.Clm, Ids.Vnz, Ids.Ecu, Ids.Peu, Ids.Bol, Ids.Arg, Ids.Uru, Ids.Hai,
    };

    private static readonly Dictionary<string, string[]> ModFree = new(StringComparer.Ordinal)
    {
        [Ids.Pun] = new[] { "a1" },
        [Ids.Egy] = new[] { "a1", "e1" },
    };

    /// <summary>July card, registered by the greatwar port (GD15).</summary>
    public static Action<State, JsObject, string>? JulyCard;

    /// <summary>modWestDo, registered by the regional port (GD15).</summary>
    public static Action<State, string>? Westernise;

    /// <summary>companyLahoreDo, registered by the regional port (GD15).</summary>
    public static Action<State>? CompanyLahore;

    /// <summary>Event choice builders by event id: static handlers here and history dispatches (GD14c).</summary>
    public static readonly Dictionary<string, Func<State, JsObject?>> EventChoiceBuilders = new(StringComparer.Ordinal);

    /// <summary>One EVENTS row's executable parts: the exported table keeps only the JS function source.</summary>
    public sealed class EventHandler
    {
        public Func<State, bool>? Condition { get; init; }
        public required Func<State, object?> Run { get; init; }
        public Func<State, string[]>? Who { get; init; }
        public Func<State, JsObject>? Build { get; init; }
    }

    /// <summary>Handlers by event id: the static rows here; history dispatches register at runtime (GD14c).</summary>
    public static readonly Dictionary<string, EventHandler> Handlers = new(StringComparer.Ordinal)
    {
        ["famine"] = new() { Run = Famine },
        ["y1848"] = new() { Run = Year1848 },
        ["taiping"] = new() { Run = Taiping },
        ["italy1"] = new() { Run = ItalyOne, Condition = ItalyOneReady },
        ["italy2"] = new() { Run = ItalyTwo, Condition = ItalyTwoReady },
        ["italy3"] = new() { Run = ItalyThree, Condition = ItalyThreeReady },
        ["germany1"] = new() { Run = GermanyOne, Condition = GermanyOneReady },
        ["germany2"] = new() { Run = GermanyTwo, Condition = GermanyTwoReady },
        ["germany3"] = new() { Run = GermanyThree, Condition = GermanyThreeReady },
        ["germany4"] = new() { Run = GermanyFour, Condition = GermanyFourReady },
        ["civilwar"] = new() { Run = CivilWar, Condition = CivilWarReady },
    };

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

    /// <summary>rebelsIn(id,vs,inf,cav): mkArmy of the rebel side with inf infantry then cav cavalry.</summary>
    public static void RebelsIn(State state, string id, string vs, double inf, double cav)
    {
        var army = Military.NewArmy(state, Ids.Reb, id, false);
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
        RebelsIn(state, Ids.Del, Ids.Gbr, size, Math.Ceiling(size / 5));
        RebelsIn(state, Ids.Cal, Ids.Gbr, Math.Ceiling(size * .55), 1);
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

    private static IEnumerable<JsObject> FreeAfrica(State state) =>
        state.PList.Where(province => !Js.Truthy(province.Get("o")) &&
            !Js.Truthy(province.Get("waste")) && !Js.Truthy(province.Get("colz")) &&
            province.Get("f") is string flags && flags.Contains('U') &&
            Diplomacy.AfricaColonies.Contains(Js.Str(province.Get("id"))));

    /// <summary>claimAfrica(c,n): claim up to n free African provinces, richest first.</summary>
    public static int ClaimAfrica(State state, JsObject country, double n)
    {
        var free = FreeAfrica(state).ToList();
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
            reforms["slavery"] = tag == Ids.Gbr || tag == Ids.Fra ? 2.0 : reforms["slavery"];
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
        if (tag == Ids.Reb) return "the rebels";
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
    public static JsObject? Crimea(State state) => EvWar(state, Ids.Rus, Ids.Ott,
        new JsObject { ["k"] = "humble", ["tag"] = Ids.Ott, ["hist"] = 1.0 }, new[] { Ids.Gbr, Ids.Fra });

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

    /// <summary>eventsMonth (src/events.js): fire due EVENTS rows, then famine and the unification check.</summary>
    public static void EventsMonth(State state)
    {
        var year = Helpers.YearOf(state.T);
        var seen = state.G["ev"] as JsObject ?? new JsObject();
        state.G["ev"] = seen;
        var player = state.Player;
        // JS `for (const e of EVENTS)` walks the live array, so rows added during the loop (History.Dispatch,
        // FinancialPanic) are visited too. An index loop does the same without the enumerator's "modified" check.
        var events = Tables.List("EVENTS");
        for (var index = 0; index < events.Count; index++)
        {
            var row = (JsObject)events[index]!;
            var id = Js.Str(row.Get("id"));
            var repeat = Js.Truthy(row.Get("repeat"));
            var previous = seen.Get(id);
            if (NotNil(previous) && !repeat) continue;
            if (year < Js.Num(row.Get("y")) || (repeat && Js.StrictEquals(previous, true))) continue;
            var date = row.Get("date");
            if (NotNil(date) && state.T < Js.Num(date)) continue;
            var until = row.Get("until");
            if (NotNil(until) && state.T > Js.Num(until)) continue;
            if (!Handlers.TryGetValue(id, out var handler)) continue;
            if (handler.Condition is { } ready && !ready(state)) continue;
            if (repeat && state.T % 12 != 0) continue;
            if (state.G.Get("evWait") is JsObject wait && Js.Num(wait.Get(id)) > state.T) continue;
            if (handler.Who is not null && player is not null && Helpers.C(state, player) is { } human &&
                !Js.Truthy(human.Get("ai")) && handler.Who(state).Contains(player))
            {
                if (Js.Truthy(state.G.Get("card"))) continue;
                var built = handler.Build!(state);
                var options = (List<object?>)built["opts"]!;
                var mapped = options.Cast<JsObject>().Select(option => (object?)new JsObject
                {
                    ["k"] = option.Get("k"), ["label"] = option.Get("label"), ["txt"] = option.Get("txt"),
                }).ToList();
                var def = Js.Truthy(built.Get("def")) ? built.Get("def") : ((JsObject)options[0]!).Get("k");
                if (CardOpen(state, new JsObject
                    {
                        ["kind"] = "ev", ["id"] = id, ["title"] = built.Get("title"),
                        ["txt"] = built.Get("txt"), ["history"] = built.Get("history"),
                        ["opts"] = mapped, ["def"] = def,
                    }))
                {
                    seen[id] = state.G["t"];
                    continue;
                }
            }
            var done = handler.Run(state);
            seen[id] = repeat ? (Js.Truthy(done) ? true : state.G["t"]) : state.G["t"];
        }

        FamineMonth(state);
        UnifyMonth(state);
        GreatWar.EntryMonth(state);
    }

    private static bool NotNil(object? value) => value is not null and not JsUndefined;

    private static bool Owns(State state, string tag, string id) =>
        Js.StrictEquals(Helpers.P(state, id)?.Get("o"), tag);

    private static bool WarEmpty(JsObject country) => ((List<object?>)country["war"]!).Count == 0;

    private static bool TruceOver(JsObject country, string tag, int month) =>
        Js.Or0(((JsObject)country["truce"]!).Get(tag)) <= month;

    private static bool HasAlly(JsObject country, string tag) =>
        ((List<object?>)country["ally"]!).Any(item => Js.StrictEquals(item, tag));

    internal static bool IsGp(State state, string tag) =>
        state.G["gp"] is List<object?> powers && powers.Any(item => Js.StrictEquals(item, tag));

    internal static bool FormedAlive(State state, string tag) => state.Nations.Any(entry =>
        entry.Value is JsObject country && Js.Truthy(country.Get("alive")) &&
        Js.StrictEquals(country.Get("formed"), tag));

    internal static bool UnifyOpen(State state, string target, JsObject country) =>
        state.G.Get("unif") is JsObject routes && Js.StrictEquals(routes.Get(target), country.Get("tag"));

    private static void FamineMonth(State state)
    {
        if (state.G.Get("famine") is not JsObject famine) return;
        var province = Helpers.P(state, Js.Str(famine.Get("p")))!;
        if (state.T > Js.Num(famine.Get("until")))
        {
            state.G["famine"] = null;
            return;
        }
        var silo = .35 + .1 * Projects.Bxl(province, "silo");
        foreach (var item in (List<object?>)province["pops"]!)
        {
            var group = (JsObject)item!;
            var kind = Js.Str(group.Get("t"));
            if (kind != Ids.Far && kind != Ids.Lab) continue;
            group["ld"] = Math.Min(Js.Num(group.Get("ld")), silo);
            if (state.T % 3 != 0) continue;
            var moved = Js.Num(group.Get("n")) * .006;
            group["n"] = Js.Num(group.Get("n")) - moved;
            var destination = Helpers.P(state, Ids.Nyc)!;
            if (!Js.StrictEquals(destination.Get("o"), Ids.Usa)) continue;
            var pops = (List<object?>)destination["pops"]!;
            var target = pops.Cast<JsObject>().FirstOrDefault(candidate =>
                    Js.StrictEquals(candidate.Get("t"), Ids.Cra) &&
                    Js.StrictEquals(candidate.Get("c"), group.Get("c"))) ??
                pops.Cast<JsObject>().FirstOrDefault(candidate =>
                    Js.StrictEquals(candidate.Get("t"), Ids.Far) &&
                    Js.StrictEquals(candidate.Get("c"), group.Get("c")));
            target ??= Society.FindOrCreatePop(destination, group, Ids.Far);
            target["n"] = Js.Num(target.Get("n")) + moved * .6;
        }
    }

    private static void UnifyMonth(State state)
    {
        var union = (JsObject)Tables.Get("UNIFY");
        foreach (var tag in new[] { Ids.Sar, Ids.Pru })
        {
            var country = Helpers.C(state, tag);
            if (country is null || !Js.Truthy(country.Get("alive")) || Js.Truthy(country.Get("formed"))) continue;
            var target = tag == Ids.Sar ? Ids.Ita : Ids.Ger;
            if (FormedAlive(state, target) || !UnifyOpen(state, target, country)) continue;
            var rule = (JsObject)union[target]!;
            var have = ((List<object?>)rule["need"]!).Count(id =>
            {
                var owner = Helpers.P(state, Js.Str(id))!.Get("o");
                return Js.StrictEquals(owner, tag) || (Js.Truthy(owner) &&
                    Js.StrictEquals(Helpers.C(state, Js.Str(owner))?.Get("sphere"), tag));
            });
            var needed = Js.Num(rule.Get("min"));
            if (tag == Ids.Pru && state.G.Get("ev") is JsObject seen &&
                Js.Truthy(seen.Get("germany3"))) needed -= 1;
            if (have < needed) continue;
            country["formed"] = null;
            FormNation(state, country, target);
        }
    }

    internal static void FormNation(State state, JsObject country, string target)
    {
        if (FormedAlive(state, target)) return;
        var dormant = Tables.List("DORMANT").Cast<List<object?>>()
            .First(row => Js.StrictEquals(row[0], target));
        var rule = (JsObject)((JsObject)Tables.Get("UNIFY"))[target]!;
        var asked = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in (List<object?>)rule["need"]!)
        {
            var province = Helpers.P(state, Js.Str(id))!;
            var owner = province.Get("o");
            if (!Js.Truthy(owner) || Js.StrictEquals(owner, country.Get("tag"))) continue;
            var ownerTag = Js.Str(owner);
            if (!Js.StrictEquals(Helpers.C(state, ownerTag)?.Get("sphere"), country.Get("tag")) ||
                asked.Contains(ownerTag)) continue;
            asked.Add(ownerTag);
            ToAnnex(state, Js.Str(country.Get("tag")), ownerTag,
                "The " + (target == Ids.Ita ? "Kingdom of Italy" : "German Empire") + " is proclaimed");
        }
        country["n"] = dormant[1];
        country["adj"] = dormant[2];
        country["col"] = dormant[3];
        country["formed"] = target;
        var accepted = (List<object?>)country["acc"]!;
        if (!Js.StrictEquals(country.Get("cul"), dormant[5]) && !accepted.Contains(dormant[5]))
            accepted.Add(dormant[5]);
        country["pres"] = Js.Num(country.Get("pres")) + 25;
        var text = target == Ids.Ita
            ? "Unification! The Kingdom of Italy is proclaimed."
            : "Unification! The German Empire is proclaimed.";
        Money.Msg(state, "politics", text);
        ((List<object?>)state.G["log"]!).Insert(0, new JsObject { ["t"] = state.G["t"], ["txt"] = text });
    }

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
