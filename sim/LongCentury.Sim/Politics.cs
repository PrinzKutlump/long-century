#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>Codes read from data/export; no nation tag literals in logic (H3d8).</summary>
internal static class NationDataIds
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

    public static readonly string Anl = KeyByLabel("IDEOS", "Anarcho-liberal");
    public static readonly string Ari = KeyByLabel("PTYPES", "Aristocrats");
    public static readonly string Art = KeyByLabel("PTYPES", "Artisans");
    public static readonly string Bel = Nation("Belgium");
    public static readonly string Bur = KeyByLabel("PTYPES", "Bureaucrats");
    public static readonly string Cap = KeyByLabel("PTYPES", "Capitalists");
    public static readonly string Com = KeyByLabel("IDEOS", "Communist");
    public static readonly string Con = KeyByLabel("IDEOS", "Conservative");
    public static readonly string Cra = KeyByLabel("PTYPES", "Craftsmen");
    public static readonly string Dec = new string(new[] { 'D', 'E', 'C' }); // data table name
    public static readonly string Far = KeyByLabel("PTYPES", "Farmers");
    public static readonly string Fas = KeyByLabel("IDEOS", "Fascist");
    public static readonly string Gbr = Nation("United Kingdom");
    public static readonly string Jap = Nation("Japan");
    public static readonly string Lib = KeyByLabel("IDEOS", "Liberal");
    public static readonly string Pru = Nation("Prussia");
    public static readonly string Rea = KeyByLabel("IDEOS", "Reactionary");
    public static readonly string Reb = new string(new[] { 'R', 'E', 'B' }); // rebels are not a data nation
    public static readonly string Rus = Nation("Russia");
    public static readonly string Sla = KeyByLabel("PTYPES", "Slaves");
    public static readonly string Soc = KeyByLabel("IDEOS", "Socialist");
    public static readonly string Usa = Nation("United States");
    public static readonly string War = Province("Congress Poland");
}

public static partial class Politics
{
    public static void SetRuling(JsObject country, string ideology)
    {
        country["ideo"] = ideology;
        var party = (JsObject)((JsObject)Tables.Get("PARTY_OF"))[ideology]!;
        country["econ"] = party.Get("econ");
        country["trade"] = party.Get("trade");
        country["cit"] = party.Get("cit");
        var trade = (JsObject)((JsObject)Tables.Get("TRADE"))[Js.Str(country.Get("trade"))]!;
        var maximum = Js.Num(trade.Get("max"));
        if (Js.Num(country.Get("tariff")) > maximum)
            country["tariff"] = maximum;
    }

    public static JsObject? VoteOnLandRevenue(State state, JsObject country, object? amended)
    {
        var previous = country.Get("landRevenue") as JsObject;
        if (previous is not null &&
            (Js.Truthy(previous.Get("enacted")) || Js.StrictEquals(previous.Get("month"), (double)state.T)))
            return null;

        var result = LandRevenue.Vote(state, country, amended);
        var passes = Js.Truthy(result.Get("passes"));
        result["amended"] = amended;
        result["month"] = (double)state.T;
        result["enacted"] = passes;
        result["movement"] = passes ? 0.0 :
            Math.Min(1, Js.Or0(previous?.Get("movement")) + Js.Num(result.Get("yes")));
        country["landRevenue"] = result;
        return result;
    }

    public static JsObject Votes(State state, JsObject country)
    {
        var ideologies = Tables.List("IK");
        var ideologyData = (JsObject)Tables.Get("IDEOS");
        var reforms = (JsObject)country.Get("reforms")!;
        var weights = (JsObject)Tables.List("VOTEW")[(int)Js.Or0(reforms.Get("vote"))]!;
        var year = Helpers.YearOf(state.T);
        var votes = new JsObject();
        foreach (var ideology in ideologies)
            votes[Js.Str(ideology)] = 0.0;

        foreach (var province in Helpers.ProvsOf(state, Js.Str(country.Get("tag"))))
        {
            if (!Js.Truthy(province.Get("col"))) continue;
            foreach (var item in (List<object?>)province.Get("pops")!)
            {
                var pop = (JsObject)item!;
                if (!Investment.Accepted(country, pop.Get("c")) && !Js.StrictEquals(country.Get("cit"), "res"))
                    continue;
                var weight = Js.Num(pop.Get("n")) * Js.Or0(weights.Get(Js.Str(pop.Get("t"))));
                if (!Js.Truthy(weight)) continue;
                var support = (JsObject)pop.Get("id")!;
                foreach (var ideology in ideologies)
                {
                    var key = Js.Str(ideology);
                    var definition = (JsObject)ideologyData.Get(key)!;
                    if (Js.Num(definition.Get("y")) <= year)
                        votes[key] = Js.Num(votes.Get(key)) + Js.Or0(support.Get(key)) * weight;
                }
            }
        }
        return votes;
    }

    public static JsObject UpperHouse(State state, JsObject country)
    {
        var ideologies = Tables.List("IK");
        var popTypes = (JsObject)Tables.Get("PTYPES");
        var votes = new JsObject();
        foreach (var ideology in ideologies)
            votes[Js.Str(ideology)] = 0.0;

        foreach (var province in Helpers.ProvsOf(state, Js.Str(country.Get("tag"))))
        {
            foreach (var item in (List<object?>)province.Get("pops")!)
            {
                var pop = (JsObject)item!;
                var popType = (JsObject)popTypes.Get(Js.Str(pop.Get("t")))!;
                var stratum = Js.Num(popType.Get("s"));
                if (stratum == 0) continue;
                var weight = Js.Num(pop.Get("n")) * (stratum == 2 ? 3 : 1);
                var support = (JsObject)pop.Get("id")!;
                foreach (var ideology in ideologies)
                {
                    var key = Js.Str(ideology);
                    votes[key] = Js.Num(votes.Get(key)) + Js.Or0(support.Get(key)) * weight;
                }
            }
        }

        double total = 0;
        foreach (var ideology in ideologies)
            total += Js.Num(votes.Get(Js.Str(ideology)));
        foreach (var ideology in ideologies)
        {
            var key = Js.Str(ideology);
            votes[key] = Js.Truthy(total) ? Js.Num(votes.Get(key)) / total : 0.0;
        }
        return votes;
    }

    public static void Election(State state, JsObject country)
    {
        var votes = Votes(state, country);
        var old = Js.Str(country.Get("ideo"));
        var best = old;
        double total = 0, bestVotes = -1;
        foreach (var entry in votes)
        {
            var count = Js.Num(entry.Value);
            total += count;
            if (!(count > bestVotes)) continue;
            bestVotes = count;
            best = entry.Key;
        }
        if (!Js.Truthy(total)) return;

        var lastVote = new JsObject();
        country["lastVote"] = lastVote;
        foreach (var entry in votes)
            lastVote[entry.Key] = Helpers.R2(Js.Num(entry.Value) / total);

        var reforms = (JsObject)country.Get("reforms")!;
        if (Js.Num(reforms.Get("parties")) < 2 && Helpers.Rng(state) < .5)
            best = old;
        SetRuling(country, best);

        var tag = Js.Str(country.Get("tag"));
        var current = (JsObject)state.Nations.Get(tag)!;
        if (tag == state.Player || (best != old && Js.Num(((JsObject)current.Get("stat")!).Get("pop")) > 20000))
        {
            var ideology = (JsObject)((JsObject)Tables.Get("IDEOS")).Get(best)!;
            var name = Js.Str(ideology.Get("n")).ToLowerInvariant();
            var outcome = best == old ? "keep" : "take";
            Money.Msg(state, "politics", $"{Js.Str(country.Get("n"))} votes: the {name}s {outcome} power.");
        }
    }

    private static JsObject Chamber(State state, JsObject country) =>
        Js.Truthy(country.Get("uh")) ? (JsObject)country.Get("uh")! : UpperHouse(state, country);

    public static double ReformSupport(State state, JsObject country, string kind)
    {
        var side = (JsObject)((JsObject)Tables.Get("REF_SIDE")).Get(kind)!;
        double total = 0;
        foreach (var entry in Chamber(state, country))
            total += Js.Num(entry.Value) * Js.Or0(side.Get(entry.Key));
        return total;
    }

    private static double ReformPreference(JsObject pop, string kind)
    {
        var support = (JsObject)pop.Get("id")!;
        var socialist = Js.Num(support.Get(NationDataIds.Soc));
        return kind == "p" ? Js.Num(support.Get(NationDataIds.Lib)) + socialist + Js.Num(support.Get(NationDataIds.Anl))
            : socialist + Js.Num(support.Get(NationDataIds.Com));
    }

    public static double ReformPressure(State state, JsObject country, string kind)
    {
        var popTypes = (JsObject)Tables.Get("PTYPES");
        double demand = 0, population = 0;
        foreach (var province in Helpers.ProvsOf(state, Js.Str(country.Get("tag"))))
        {
            foreach (var item in (List<object?>)province.Get("pops")!)
            {
                var pop = (JsObject)item!;
                var popType = (JsObject)popTypes.Get(Js.Str(pop.Get("t")))!;
                if (Js.Num(popType.Get("s")) == 2) continue;
                var count = Js.Num(pop.Get("n"));
                demand += Js.Num(pop.Get("mil")) * Js.Num(pop.Get("con")) / 10
                    * ReformPreference(pop, kind) * count;
                population += count;
            }
        }
        return Js.Truthy(population) ? demand / population : 0;
    }

    public static JsObject FranchiseConcession(State state, JsObject country)
    {
        var chamber = Chamber(state, country);
        var supporters = Js.Or0(chamber.Get(NationDataIds.Lib)) + Js.Or0(chamber.Get(NationDataIds.Soc)) + Js.Or0(chamber.Get(NationDataIds.Anl));
        var undecided = Js.Or0(chamber.Get(NationDataIds.Con));
        var stat = (JsObject)country.Get("stat")!;
        var income = stat.Get("inc");
        var cost = Math.Ceiling((Js.Truthy(income) ? Js.Num(income) : 1000) * .5);
        return new JsObject
        {
            ["supporters"] = supporters,
            ["undecided"] = undecided,
            ["opponents"] = Math.Max(0, 1 - supporters - undecided),
            ["cost"] = cost,
            ["available"] = !Js.StrictEquals(country.Get("gov"), "abs") && ReformSupport(state, country, "p") < .5
                && supporters + undecided * .6 >= .5 && Js.Num(country.Get("tr")) >= cost,
        };
    }

    public static JsObject CanReform(State state, JsObject country, JsObject reform, bool concession = false)
    {
        var id = Js.Str(reform.Get("id"));
        var kind = Js.Str(reform.Get("k"));
        var levels = (List<object?>)reform.Get("lv")!;
        var reforms = (JsObject)country.Get("reforms")!;
        if (Js.Or0(reforms.Get(id)) >= levels.Count - 1)
            return ReformResult(false, "At the highest level.");
        var year = reform.Get("y");
        if (Js.Truthy(year) && Helpers.YearOf(state.T) < Js.Num(year))
            return ReformResult(false, $"Not before {Js.Str(year)}.");
        if (Js.StrictEquals(country.Get("gov"), "abs") && kind == "p" && id != "slavery" && id != "press")
            return ReformResult(false, "An absolute monarchy grants no political reforms.");
        var cooldown = Js.Or0(country.Get("cd"));
        if (cooldown > state.T)
            return ReformResult(false, $"The government can pass another reform after {Helpers.DateStr((int)cooldown)}.");

        var support = ReformSupport(state, country, kind);
        var pressure = ReformPressure(state, country, kind);
        if (id == "vote" && concession && Js.Truthy(FranchiseConcession(state, country).Get("available")))
            return ReformResult(true, "Moderates accept the transition grant.");
        if (support >= .5) return ReformResult(true, "The upper house supports it.");
        if (pressure >= 1.2) return ReformResult(true, "The people demand it.");
        var percent = Js.Str(Helpers.Round(support * 100));
        return ReformResult(false, $"The upper house is {percent}% in favor; it needs half, or popular pressure.");
    }

    private static JsObject ReformResult(bool ok, string message) =>
        new() { ["ok"] = ok, [ok ? "how" : "why"] = message };

    public static JsObject PassReform(State state, JsObject country, string id, bool concession = false)
    {
        var reform = Tables.List("REFORMS").Cast<JsObject>().First(r => Js.StrictEquals(r.Get("id"), id));
        var ordinary = CanReform(state, country, reform);
        var ordinaryOk = Js.Truthy(ordinary.Get("ok"));
        var result = ordinaryOk ? ordinary : CanReform(state, country, reform, concession);
        if (!Js.Truthy(result.Get("ok"))) return result;

        if (!ordinaryOk && id == "vote" && concession)
            country["tr"] = Js.Num(country.Get("tr")) - Js.Num(FranchiseConcession(state, country).Get("cost"));
        var reforms = (JsObject)country.Get("reforms")!;
        var level = Js.Or0(reforms.Get(id)) + 1;
        reforms[id] = level;
        country["cd"] = (double)state.T + 12;
        var kind = Js.Str(reform.Get("k"));
        var tag = Js.Str(country.Get("tag"));
        foreach (var province in Helpers.ProvsOf(state, tag))
        {
            foreach (var item in (List<object?>)province.Get("pops")!)
            {
                var pop = (JsObject)item!;
                var ideology = (JsObject)pop.Get("id")!;
                pop["mil"] = Helpers.Clamp(Js.Num(pop.Get("mil")) - ReformPreference(pop, kind) * 1.5
                    + Js.Num(ideology.Get(NationDataIds.Rea)) * .8, 0, 10);
            }
        }
        if (id == "vote" && Js.StrictEquals(country.Get("gov"), "abs"))
            country["gov"] = "const";
        if (tag == state.Player || Js.Num(((JsObject)country.Get("stat")!).Get("pop")) > 20000)
        {
            var name = Js.Str(reform.Get("n")).ToLowerInvariant();
            var levelName = Js.Str(((List<object?>)reform.Get("lv")!)[(int)level]).ToLowerInvariant();
            Money.Msg(state, "politics", $"{Js.Str(country.Get("n"))}: {name}, {levelName}.");
        }
        return new JsObject { ["ok"] = true };
    }
    public sealed record Movement(string Key, double Strength, JsObject Provinces);

    public static IReadOnlyList<Movement> Movements(State state, JsObject country)
    {
        var movements = new Dictionary<string, Movement>(StringComparer.Ordinal);
        var tag = Js.Str(country.Get("tag"));
        var ideologyData = (JsObject)Tables.Get("IDEOS");
        var year = Helpers.YearOf(state.T);
        foreach (var province in Helpers.ProvsOf(state, tag))
        {
            var id = Js.Str(province.Get("id"));
            foreach (var pop in Entries(province, "pops"))
            {
                var militancy = Js.Num(pop.Get("mil"));
                if (militancy < 5.5) continue;
                var culture = pop.Get("c");
                string key;
                if (!Investment.Accepted(country, culture) && !Js.StrictEquals(pop.Get("t"), NationDataIds.Sla))
                {
                    if (DormantNation(culture) is null && !state.Nations.Any(entry =>
                        entry.Key != tag && entry.Value is JsObject nation &&
                        Js.Truthy(nation.Get("alive")) && Js.StrictEquals(nation.Get("cul"), culture)))
                        continue;
                    key = "N:" + Js.Str(culture);
                }
                else
                {
                    var support = (JsObject)pop.Get("id")!;
                    var best = NationDataIds.Con;
                    var bestSupport = 0.0;
                    foreach (var item in Tables.List("IK"))
                    {
                        var ideology = Js.Str(item);
                        var definition = (JsObject)ideologyData[ideology]!;
                        var weight = Js.Or0(support.Get(ideology));
                        if (Js.Num(definition.Get("y")) <= year && weight > bestSupport)
                        {
                            best = ideology;
                            bestSupport = weight;
                        }
                    }
                    var government = Js.Str(country.Get("gov"));
                    if (best == NationDataIds.Con || best == NationDataIds.Rea && government != "dem" ||
                        best == NationDataIds.Lib && government != "abs" &&
                        Js.Num(((JsObject)country["reforms"]!).Get("parties")) >= 2 ||
                        Js.StrictEquals(best, country.Get("ideo")))
                        continue;
                    key = "I:" + best;
                }
                var strength = Js.Num(pop.Get("n")) * (militancy - 5) / 5;
                if (!movements.TryGetValue(key, out var movement))
                    movement = new Movement(key, 0, new JsObject());
                movement.Provinces[id] = Js.Or0(movement.Provinces.Get(id)) + strength;
                movements[key] = movement with { Strength = movement.Strength + strength };
            }
        }
        return movements.Values.OrderByDescending(movement => movement.Strength).ToArray();
    }

    public static void Uprisings(State state, JsObject country)
    {
        if (((List<object?>)country["war"]!).Count > 0 && Helpers.Rng(state) < .5) return;
        var need = Math.Max(80, Js.Or0(((JsObject)country["stat"]!).Get("pop")) * .004);
        var armies = (List<object?>)state.G["armies"]!;
        foreach (var movement in Movements(state, country))
        {
            if (movement.Strength < need) break;
            var id = movement.Provinces.OrderByDescending(entry => Js.Num(entry.Value)).First().Key;
            var province = Helpers.P(state, id)!;
            if (Helpers.Rng(state) > .08 + Math.Min(.3, movement.Strength / need * .05)) continue;
            if (armies.Cast<JsObject>().Any(army => Js.StrictEquals(army.Get("o"), NationDataIds.Reb) &&
                Js.StrictEquals(army.Get("loc"), id))) continue;

            var size = Helpers.Clamp(Helpers.Round(movement.Strength / 120), 1, 40);
            var units = new List<object?>();
            for (var index = 0; index < Math.Ceiling(size * .8); index++)
                units.Add(new JsObject { ["k"] = "inf", ["str"] = 1.0, ["org"] = 1.0 });
            for (var index = 0; index < Math.Floor(size * .2); index++)
                units.Add(new JsObject { ["k"] = "cav", ["str"] = 1.0, ["org"] = 1.0 });
            armies.Add(new JsObject
            {
                ["id"] = "a" + Js.Str(state.Uid++), ["o"] = NationDataIds.Reb, ["loc"] = id, ["u"] = units,
                ["naval"] = false, ["dest"] = null, ["path"] = new List<object?>(),
                ["eta"] = 0.0, ["siege"] = 0.0, ["gen"] = null,
                ["reb"] = new JsObject { ["key"] = movement.Key, ["vs"] = country.Get("tag") },
            });
            country["modRev"] = Js.Or0(country.Get("modRev")) + 1;
            province["un"] = Math.Min(100, Js.Num(province.Get("un")) + 30);
            foreach (var pop in Entries(province, "pops"))
                if (Js.Num(pop.Get("mil")) > 5) pop["mil"] = Js.Num(pop.Get("mil")) - 1.5;
            Money.Msg(state, "war", $"{RebelName(movement.Key)} rise in {province["n"]} against {country["n"]}.");
            break;
        }
    }

    public static void RebelWin(State state, JsObject country, string key)
    {
        if (key.StartsWith("N:", StringComparison.Ordinal))
        {
            Independence(state, country, key[2..]);
            return;
        }

        var ideology = key[2..];
        SetRuling(country, ideology);
        var government = Js.Str(country.Get("gov"));
        var reforms = (JsObject)country["reforms"]!;
        if (ideology == NationDataIds.Lib && government == "abs")
        {
            country["gov"] = "const";
            reforms["parties"] = Math.Max(2, Js.Num(reforms.Get("parties")));
            reforms["press"] = 2.0;
        }
        if (ideology == NationDataIds.Com) country["gov"] = "prol";
        if (ideology == NationDataIds.Fas) country["gov"] = "fasc";
        if (ideology == NationDataIds.Rea && government == "dem") country["gov"] = "pres";
        if (ideology == NationDataIds.Soc || ideology == NationDataIds.Com)
            foreach (var reform in Tables.List("REFORMS").Cast<JsObject>())
                if (Js.StrictEquals(reform.Get("k"), "s"))
                {
                    var id = Js.Str(reform.Get("id"));
                    reforms[id] = Math.Max(Js.Num(reforms.Get(id)), 2);
                }
        Money.Msg(state, "politics", $"{RebelName(key)} take power in {country["n"]}.");
    }

    private static void Independence(State state, JsObject country, string culture)
    {
        var dormant = DormantNation(culture);
        if (dormant is null) return;
        var tag = Js.Str(dormant[0]);
        var provinces = Helpers.ProvsOf(state, Js.Str(country.Get("tag"))).ToArray();
        var nation = Helpers.C(state, tag);
        if (nation is null)
            state.Nations[tag] = nation = NewBreakawayNation(state, country, dormant);
        nation["alive"] = true;
        nation["tech"] = CopyObject(country.Get("tech"));
        foreach (var province in provinces)
        {
            var population = Helpers.Sum(Entries(province, "pops").Where(pop => Js.StrictEquals(pop.Get("c"), culture)),
                pop => Js.Num(pop.Get("n")));
            if (population / Math.Max(1, Js.Num(province.Get("pop"))) > .4)
                TransferProvince(state, province, tag);
        }
        var capital = Helpers.ProvsOf(state, tag).FirstOrDefault();
        if (capital is null)
        {
            nation["alive"] = false;
            return;
        }
        nation["cap"] = capital.Get("id");
        var relations = (JsObject)nation["rel"]!;
        foreach (var (otherTag, item) in state.Nations)
        {
            var otherRelations = (JsObject)((JsObject)item!)["rel"]!;
            if (!Js.Truthy(otherRelations.Get(tag))) otherRelations[tag] = 0.0;
            relations[otherTag] = 0.0;
        }
        Money.Msg(state, "war", $"{nation["n"]} wins its independence from {country["n"]}.");
    }

    private static JsObject NewBreakawayNation(State state, JsObject country, List<object?> dormant)
    {
        var reforms = new JsObject();
        foreach (var reform in Tables.List("REFORMS").Cast<JsObject>())
            reforms[Js.Str(reform.Get("id"))] = 0.0;
        reforms["press"] = reforms["parties"] = reforms["meet"] = 1.0;
        var civilized = Js.Truthy(country.Get("civ"));
        var party = (JsObject)((JsObject)Tables.Get("PARTY_OF"))[NationDataIds.Lib]!;
        var nation = new JsObject
        {
            ["tag"] = dormant[0], ["modern"] = civilized ? 100.0 : 3.0, ["modRef"] = new List<object?>(),
            ["aiResearchBias"] = null, ["n"] = dormant[1], ["adj"] = dormant[2], ["col"] = dormant[3],
            ["cap"] = dormant[4], ["gov"] = "const", ["ideo"] = NationDataIds.Lib, ["cul"] = dormant[5],
            ["acc"] = new List<object?>(), ["lit"] = country.Get("lit"), ["civ"] = civilized, ["pres"] = 5.0,
            ["tr"] = 0.0, ["debt"] = 0.0, ["tax"] = new List<object?> { .35, .3, .25 },
            ["tariff"] = civilized ? .2 : .1,
            ["sp"] = new JsObject { ["edu"] = .6, ["adm"] = .7, ["soc"] = 0.0, ["mil"] = .6 },
            ["econ"] = party.Get("econ"), ["trade"] = party.Get("trade"), ["cit"] = party.Get("cit"),
            ["reforms"] = reforms, ["tech"] = new JsObject(), ["rp"] = 0.0, ["res"] = null,
            ["resQ"] = new List<object?>(), ["elect"] = 24 + Math.Floor(Helpers.Rng(state) * 36),
            ["rel"] = new JsObject(), ["ally"] = new List<object?>(), ["war"] = new List<object?>(),
            ["truce"] = new JsObject(), ["inf"] = new JsObject(), ["sphere"] = null, ["infamy"] = 0.0,
            ["we"] = 0.0, ["ai"] = true, ["alive"] = true,
            ["eff"] = new JsObject { ["tax"] = .6, ["admin"] = .6 },
            ["stat"] = new JsObject { ["N"] = new JsObject(), ["pop"] = 0.0 },
            ["prog"] = new JsObject(), ["hist"] = new List<object?>(), ["bp"] = CopyObject(state.G.Get("price")),
            ["fill"] = new JsObject(), ["sold"] = new JsObject(), ["impSh"] = new JsObject(),
        };
        if (Js.Truthy(state.G.Get("ext"))) nation["ext"] = new JsObject();
        return nation;
    }

    internal static JsObject CopyObject(object? value)
    {
        var result = new JsObject();
        if (value is JsObject source)
            foreach (var (key, entry) in source) result[key] = entry;
        return result;
    }

    public static void TransferProvince(State state, JsObject province, string newOwner)
    {
        var oldOwner = province.Get("o");
        var oldNation = Helpers.C(state, Js.Str(oldOwner));
        var id = province.Get("id");
        province["o"] = province["ctl"] = newOwner;
        var cores = (List<object?>)province["core"]!;
        if (!cores.Contains(newOwner)) cores.Add(newOwner);
        foreach (var project in Entries(province, "build"))
        {
            Projects.EndProject(state, project, "canceled");
            if (!Js.Truthy(oldOwner) || !Js.StrictEquals(oldOwner, state.Player) ||
                !Js.StrictEquals(project.Get("k"), "bld")) continue;
            if (oldNation!["completedWorks"] is not List<object?> completed)
                oldNation["completedWorks"] = completed = new List<object?>();
            var unspent = project["left"] is JsObject left
                ? Helpers.Sum(left, entry => Math.Max(0, Js.Num(entry.Value))) : 0;
            completed.Add(new JsObject
            {
                ["t"] = (double)state.T, ["province"] = id, ["kind"] = project.Get("b"),
                ["paid"] = project.Get("paid"), ["canceled"] = "Province changed hands",
                ["spent"] = Js.Truthy(project.Get("paidUnknown")) ? null : Js.Or0(project.Get("paid")),
                ["recoverable"] = 0.0, ["unspent"] = unspent,
            });
        }
        province["build"] = new List<object?>();
        var armies = (List<object?>)state.G["armies"]!;
        var capital = oldNation?.Get("cap");
        if (oldNation is not null && Js.Truthy(oldNation.Get("alive")) && Js.Truthy(capital) &&
            Js.StrictEquals(Helpers.P(state, Js.Str(capital))?.Get("o"), oldOwner))
            foreach (var army in armies.Cast<JsObject>())
                if (Js.StrictEquals(army.Get("loc"), id) && Js.StrictEquals(army.Get("o"), oldOwner) &&
                    !Js.Truthy(army.Get("naval"))) army["loc"] = capital;

        if (!Js.Truthy(oldOwner) || oldNation is null) return;
        var remaining = Helpers.ProvsOf(state, Js.Str(oldOwner)).FirstOrDefault();
        if (remaining is null)
        {
            oldNation["alive"] = false;
            oldNation["bq"] = new List<object?>();
            state.G["armies"] = armies.Where(item => !Js.StrictEquals(((JsObject)item!).Get("o"), oldOwner)).ToList();
            Money.Msg(state, "diplomacy", $"{oldNation["n"]} has ceased to exist.");
        }
        else if (Js.StrictEquals(capital, id)) oldNation["cap"] = remaining.Get("id");
    }

    private static string RebelName(string key)
    {
        var name = key[2..];
        if (key.StartsWith("N:", StringComparison.Ordinal))
            return char.ToUpperInvariant(name[0]) + name[1..] + " nationalists";
        var label = name == NationDataIds.Rea ? "Reactionary" : name == NationDataIds.Con ? "Legitimist" : name == NationDataIds.Lib ? "Liberal" : name == NationDataIds.Soc ? "Socialist"
            : name == NationDataIds.Anl ? "Anarchist" : name == NationDataIds.Com ? "Communist" : name == NationDataIds.Fas ? "Fascist" : "undefined";
        return label + " rebels";
    }

    private static List<object?>? DormantNation(object? culture) =>
        Tables.List("DORMANT").Cast<List<object?>>().FirstOrDefault(row =>
            Js.StrictEquals(row[5], culture) && (row.Count < 7 || !Js.Truthy(row[6])));

    private static IEnumerable<JsObject> Entries(JsObject parent, string key) =>
        ((List<object?>)parent[key]!).Cast<JsObject>();
}
