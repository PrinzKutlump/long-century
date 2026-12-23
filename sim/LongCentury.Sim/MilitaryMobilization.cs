#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Military
{
    private static JsObject Mobilization(JsObject country)
    {
        if (country["mob"] is JsObject existing) return existing;
        var mob = new JsObject { ["st"] = 0.0, ["tg"] = new JsObject(), ["tk"] = new JsObject() };
        country["mob"] = mob;
        return mob;
    }

    private static Dictionary<string, int> LandRoom(State state, string tag)
    {
        var room = new Dictionary<string, int>();
        foreach (var army in ((List<object?>)state.G["armies"]!).Cast<JsObject>())
        {
            if (!Js.StrictEquals(army.Get("o"), tag) || Js.Truthy(army.Get("naval")) || Js.Truthy(army.Get("reb"))) continue;
            var location = Js.Str(army.Get("loc"));
            room[location] = room.GetValueOrDefault(location) + ((List<object?>)army["u"]!).Count;
        }

        return room;
    }

    private static (JsObject Targets, double Units, double Cost) MobilizationPlan(State state, JsObject country)
    {
        var tag = Js.Str(country.Get("tag"));
        var room = LandRoom(state, tag);
        var targets = new JsObject();
        var men = Num(Tables.Get(NationTags.MenTable));
        var rate = .012 * (1 + 2 * Techs.TechFx(country, "mob")) * (Bonuses.ModHas(country, "a3") ? 1.2 : 1);
        var units = 0.0;
        foreach (var province in Helpers.ProvsOf(state, tag))
        {
            if (Js.Truthy(province.Get("waste")) || !Js.StrictEquals(province.Get("ctl"), tag)) continue;
            var population = Investment.Counts(province);
            var workers = Num(population.Get(NationTags.FarPop)) + Num(population.Get(NationTags.LabPop));
            var x = workers * rate / men * (1 + .25 * Projects.Bxl(province, "barracks"));
            var location = Js.Str(province.Get("id"));
            var count = Math.Min(Math.Floor(x) + (x % 1 > .5 ? 1 : 0),
                Math.Max(0, SupplyLimit(province) - room.GetValueOrDefault(location)));
            if (count <= 0) continue;
            targets[location] = count;
            units += count;
        }

        var cost = 0.0;
        var infantry = (JsObject)((JsObject)Tables.Get("UNITS")!)["inf"]!;
        var goods = (JsObject)Tables.Get("GOODS")!;
        var prices = (JsObject)state.G["price"]!;
        foreach (var (good, quantity) in (JsObject)infantry["cost"]!)
        {
            var price = Js.Truthy(prices.Get(good)) ? Num(prices.Get(good)) : Num(((JsObject)goods[good]!).Get("p"));
            cost += Num(quantity) * price * units * .5;
        }

        return (targets, units, cost);
    }

    /// <summary>B606: the figures on the old Mobilization card, with the reason it cannot be ordered.</summary>
    internal static JsObject MobilizationPreview(State state, JsObject country)
    {
        var (_, units, cost) = MobilizationPlan(state, country);
        var status = country.Get("mob") is JsObject mob ? Num(mob.Get("st")) : 0;
        var now = LandRoom(state, Js.Str(country.Get("tag"))).Values.Sum();
        var why = "";
        if (status != 0) why = status == 3 ? "Demobilization is still under way." : "Already mobilized.";
        else if (Js.Truthy(country.Get("mobT")) && Num(state.G.Get("t")) - Num(country.Get("mobT")) < 3)
            why = "The army has only just gone home; wait a few months.";
        else if (units < 1) why = "No province has room to feed more troops.";
        else if (Num(country.Get("tr")) < cost)
            why = $"We cannot afford the uniforms and rifles: £{Helpers.Round(cost).ToString("N0", CultureInfo.InvariantCulture)} needed.";
        return new JsObject
        {
            ["now"] = (double)now, ["units"] = units, ["cost"] = cost,
            ["men"] = units * Num(Tables.Get(NationTags.MenTable)), ["why"] = why,
        };
    }

    public static JsObject Mobilize(State state, JsObject country)
    {
        var (targets, units, cost) = MobilizationPlan(state, country);
        var status = Num(Mobilization(country).Get("st"));
        if (status != 0) return RecruitmentResult(false, status == 3 ? "Demobilization is still under way." : "Already mobilized.");
        var t = Num(state.G.Get("t"));
        if (Js.Truthy(country.Get("mobT")) && t - Num(country.Get("mobT")) < 3)
            return RecruitmentResult(false, "The army has only just gone home; wait a few months.");
        if (units < 1) return RecruitmentResult(false, "No province has room to feed more troops.");
        var treasury = Num(country.Get("tr"));
        if (treasury < cost)
        {
            var amount = Helpers.Round(cost).ToString("N0", CultureInfo.InvariantCulture);
            return RecruitmentResult(false, $"We cannot afford the uniforms and rifles: £{amount} needed.");
        }

        var tag = Js.Str(country.Get("tag"));
        country["tr"] = treasury - cost;
        country["mob"] = new JsObject
        {
            ["st"] = 1.0, ["t0"] = t, ["ph"] = 0.0, ["tg"] = targets,
            ["tk"] = new JsObject(), ["cost"] = cost, ["n"] = units,
        };
        Money.Msg(state, "war", $"{country["n"]} is mobilizing its army.");
        var neighbours = new HashSet<string>();
        foreach (var province in Helpers.ProvsOf(state, tag))
            foreach (var id in World.Map.Adj[Js.Str(province.Get("id"))])
            {
                var owner = Helpers.P(state, id)!.Get("o");
                if (Js.Truthy(owner) && !Js.StrictEquals(owner, tag)) neighbours.Add(Js.Str(owner));
            }

        foreach (var (otherTag, entry) in (JsObject)state.G["c"]!)
        {
            var other = (JsObject)entry!;
            if (otherTag == tag || !Js.Truthy(other.Get("alive")) || other["rel"] is not JsObject relations) continue;
            relations[tag] = Js.Or0(relations.Get(tag)) - (neighbours.Contains(otherTag) ? 8 : 1);
        }

        return RecruitmentResult(true, $"Mobilization ordered: {Js.Str(units)} brigades will be raised over two months.");
    }

    public static JsObject Demobilize(JsObject country)
    {
        var mob = Mobilization(country);
        if (Num(mob.Get("st")) is 0 or 3) return RecruitmentResult(false, "We are not mobilized.");
        mob["st"] = 3.0;
        return RecruitmentResult(true, "Demobilizing: the men go home next month.");
    }

    public static void MobilizationMonth(State state, JsObject country)
    {
        if (country["mob"] is not JsObject mob || !Js.Truthy(mob.Get("st"))) return;
        var tag = Js.Str(country.Get("tag"));
        var player = Js.StrictEquals(tag, state.G.Get("player"));
        if (Num(mob.Get("st")) == 3)
        {
            ReturnMobilizedWorkers(state, country, mob, tag);
            if (player) Money.Msg(state, "war", "Our army is demobilized; the survivors are back at work.");
            return;
        }

        var phase = Num(mob.Get("ph")) + 1;
        mob["ph"] = phase;
        if (Num(mob.Get("st")) == 1)
        {
            RaiseMobilizedUnits(state, mob, tag, phase);
            if (phase >= 2)
            {
                mob["st"] = 2.0;
                if (player) Money.Msg(state, "war", "Mobilization is complete.");
            }
        }

        foreach (var (location, _) in (JsObject)mob["tk"]!)
        {
            var province = Helpers.P(state, location)!;
            if (!Js.StrictEquals(province.Get("o"), tag)) continue;
            foreach (var pop in ((List<object?>)province["pops"]!).Cast<JsObject>())
            {
                var militancy = Num(pop.Get("mil"));
                if (militancy < 5) pop["mil"] = Math.Min(5, militancy + .08);
            }
        }
    }

    private static void RaiseMobilizedUnits(State state, JsObject mob, string tag, double phase)
    {
        var room = LandRoom(state, tag);
        var taken = (JsObject)mob["tk"]!;
        var men = Num(Tables.Get(NationTags.MenTable));
        foreach (var (location, value) in (JsObject)mob["tg"]!)
        {
            var province = Helpers.P(state, location)!;
            if (!Js.StrictEquals(province.Get("ctl"), tag)) continue;
            var prior = taken[location] as List<object?> ?? new List<object?> { 0.0, 0.0, 0.0 };
            taken[location] = prior;
            var target = phase < 2 ? Math.Ceiling(Num(value) / 2) : Num(value);
            var count = Math.Min(target - Num(prior[2]), Math.Max(0, SupplyLimit(province) - room.GetValueOrDefault(location)));
            if (count <= 0) continue;
            var pops = ((List<object?>)province["pops"]!).Cast<JsObject>().ToArray();
            var farmers = pops.Where(pop => Js.StrictEquals(pop.Get("t"), NationTags.FarPop)).ToArray();
            var labourers = pops.Where(pop => Js.StrictEquals(pop.Get("t"), NationTags.LabPop)).ToArray();
            var farmerCount = farmers.Sum(pop => Num(pop.Get("n")));
            var labourerCount = labourers.Sum(pop => Num(pop.Get("n")));
            count = Math.Min(count, Math.Floor((farmerCount + labourerCount) * .9 / men));
            if (count <= 0) continue;
            var total = count * men;
            var farmTake = total * farmerCount / (farmerCount + labourerCount);
            var labourTake = total - farmTake;
            foreach (var pop in farmers) pop["n"] = Num(pop.Get("n")) - farmTake * Num(pop.Get("n")) / farmerCount;
            foreach (var pop in labourers) pop["n"] = Num(pop.Get("n")) - labourTake * Num(pop.Get("n")) / labourerCount;
            prior[0] = Num(prior[0]) + farmTake;
            prior[1] = Num(prior[1]) + labourTake;
            prior[2] = Num(prior[2]) + count;

            var army = StationaryArmy(state, tag, location, false);
            for (var i = 0; i < count; i++)
                ((List<object?>)army["u"]!).Add(new JsObject { ["k"] = "inf", ["str"] = .7, ["org"] = .35, ["mob"] = 1.0, ["h"] = location });
        }
    }

    private static void ReturnMobilizedWorkers(State state, JsObject country, JsObject mob, string tag)
    {
        var armies = ((List<object?>)state.G["armies"]!).Cast<JsObject>().ToArray();
        var home = new JsObject();
        var men = Num(Tables.Get(NationTags.MenTable));
        foreach (var army in armies)
        {
            if (!Js.StrictEquals(army.Get("o"), tag) || Js.Truthy(army.Get("naval")) || Js.Truthy(army.Get("reb"))) continue;
            var units = ((List<object?>)army["u"]!).Cast<JsObject>().ToArray();
            var returning = units.Where(unit => Js.Truthy(unit.Get("mob"))).ToArray();
            if (returning.Length == 0) continue;
            foreach (var unit in returning)
            {
                var location = Js.Str(unit.Get("h"));
                home[location] = Js.Or0(home.Get(location)) + Num(unit.Get("str")) * men;
            }

            var remaining = units.Where(unit => !Js.Truthy(unit.Get("mob"))).Cast<object?>().ToList();
            army["u"] = remaining;
            if (remaining.Count == 0 && army["gen"] is JsObject general)
            {
                LeaderPool(country).Add(general);
                army["gen"] = null;
            }
        }

        state.G["armies"] = armies.Where(army => ((List<object?>)army["u"]!).Count > 0).Cast<object?>().ToList();
        var taken = (JsObject)mob["tk"]!;
        foreach (var (location, count) in home)
        {
            var province = Helpers.P(state, location)!;
            var prior = taken[location] as List<object?> ?? new List<object?> { 1.0, 0.0, 1.0 };
            var farming = Num(prior[0]) / Math.Max(.01, Num(prior[0]) + Num(prior[1]));
            ReturnWorkers(province, NationTags.FarPop, Num(count) * farming);
            var workers = Num(count) * (1 - farming);
            if (workers > 0) ReturnWorkers(province, NationTags.LabPop, workers);
        }

        country["mob"] = new JsObject
        {
            ["st"] = 0.0, ["tg"] = new JsObject(), ["tk"] = new JsObject(),
            ["last"] = new JsObject { ["t0"] = mob.Get("t0"), ["t1"] = state.G.Get("t"), ["n"] = mob.Get("n") },
        };
        country["mobT"] = state.G.Get("t");
    }

    public static void AiMobilize(State state, JsObject country)
    {
        var mob = Mobilization(country);
        var status = Num(mob.Get("st"));
        if (status == 3) return;
        var t = Num(state.G.Get("t"));
        var wars = (List<object?>)country["war"]!;
        if (wars.Count == 0)
        {
            if (status != 0 && t - Num(mob.Get("t0")) >= 2) Demobilize(country);
            return;
        }

        if (status != 0 || t % 2 != 0 || (Js.Truthy(country.Get("mobT")) && t - Num(country.Get("mobT")) < 6)) return;
        var strengths = new JsObject();
        foreach (var army in ((List<object?>)state.G["armies"]!).Cast<JsObject>())
        {
            var units = (List<object?>)army["u"]!;
            if (Js.Truthy(army.Get("naval")) || Js.Truthy(army.Get("reb")) || units.Count == 0) continue;
            var owner = Js.Str(army.Get("o"));
            strengths[owner] = Js.Or0(strengths.Get(owner)) + ArmyStrength(Helpers.C(state, owner), units);
        }

        var tag = Js.Str(country.Get("tag"));
        var foe = 0.0;
        foreach (var id in wars)
        {
            var war = War.WarOf(state, id);
            if (war is null) continue;
            var opponents = (List<object?>)war[War.WarSide(state, id, tag) == 1 ? "def" : "att"]!;
            foreach (var opponent in opponents) foe = Math.Max(foe, Js.Or0(strengths.Get(Js.Str(opponent))));
        }

        if (foe > 0 && foe >= .7 * Js.Or0(strengths.Get(tag))) Mobilize(state, country);
    }

    private static double ArmyStrength(JsObject? country, List<object?> army)
    {
        var units = (JsObject)Tables.Get("UNITS")!;
        var attack = country is null ? 0 : Techs.TechFx(country, "atk");
        var defense = country is null ? 0 : Techs.TechFx(country, "def");
        var navy = country is null ? 0 : Techs.TechFx(country, "nav");
        var total = 0.0;
        foreach (var unit in army.Cast<JsObject>())
        {
            var key = Js.Str(unit.Get("k"));
            var kind = (JsObject)units[key]!;
            var land = Js.Truthy(kind.Get("land"));
            var modifier = 1.0;
            if (country is not null && key == "inf" && Bonuses.ModHas(country, "a1")) modifier = 1.1;
            if (country is not null && key == "art" && !Js.Truthy(country.Get("civ")) && !Bonuses.ModHas(country, "a2")) modifier = .75;
            var a = land ? Num(kind.Get("a")) * (1 + attack) * modifier : Num(kind.Get("a")) * (1 + navy);
            var d = land ? Num(kind.Get("d")) * (1 + defense) * modifier : Num(kind.Get("d")) * (1 + navy);
            total += (a + d) * Num(unit.Get("str")) * (.4 + .6 * Num(unit.Get("org")));
        }

        return total;
    }

    private static void ReturnWorkers(JsObject province, string type, double count)
    {
        var pops = (List<object?>)province["pops"]!;
        var groups = pops.Cast<JsObject>().ToArray();
        var group = groups.Where(pop => Js.StrictEquals(pop.Get("t"), type))
            .OrderByDescending(pop => Num(pop.Get("n"))).FirstOrDefault();
        if (group is null)
        {
            var source = groups.FirstOrDefault(pop => Js.StrictEquals(pop.Get("t"), NationTags.FarPop)) ?? groups.FirstOrDefault();
            var literacy = source is null ? .1 : Num(source.Get("lit"));
            var ideology = new JsObject();
            if (source is null)
            {
                ideology[NationTags.ReaKey] = .6;
                ideology[NationTags.ConKey] = .4;
                foreach (var key in new[] { NationTags.LibKey, NationTags.SocKey, NationTags.AnlKey, NationTags.ComKey, NationTags.FasKey }) ideology[key] = 0.0;
            }
            else if (source["id"] is JsObject sourceIdeology)
                foreach (var (key, value) in sourceIdeology) ideology[key] = value;

            group = new JsObject
            {
                ["t"] = type, ["c"] = source is null ? province.Get("c") : source.Get("c"),
                ["n"] = 0.0, ["lit"] = literacy, ["mil"] = 1.0, ["con"] = Helpers.Clamp(literacy * 4, 0, 10),
                ["cash"] = 0.0, ["inc"] = 0.0, ["ld"] = 1.0, ["ed"] = .5, ["xd"] = .1, ["job"] = 1.0, ["id"] = ideology,
            };
            pops.Add(group);
        }

        group["n"] = Num(group.Get("n")) + count;
    }
}
