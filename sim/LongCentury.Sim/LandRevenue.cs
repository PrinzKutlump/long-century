#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// landRevenueVote, landRevenueRate (src/politics.js, src/econ.js), companyBudget and indiaAdministrator (src/regional.js);
/// GD9h2 #802. Port first: the JS order of sums and the rounding are kept.
/// Note: indiaAdministrator tests the nation tag NationDataIds.Gbr as the frozen JS does (copied as is, not new code).
/// </summary>
public static class LandRevenue
{
    static LandRevenue()
    {
        Steps.Ported["companyBudget"] = (state, args) =>
            CompanyBudget(state, (JsObject)state.Nations[Js.Str(((JsObject)args[0]!).Get("tag"))]!);
    }

    /// <summary>Makes sure the static constructor has registered this file's steps.</summary>
    public static void Register() { }

    /// <summary>landRevenueVote(country, amended): the landholders' vote on the land-revenue reform.</summary>
    public static JsObject Vote(State state, JsObject country, object? amended)
    {
        double landholders = 0, cultivators = 0, towns = 0, staff = 0;
        var tag = country.Get("tag");
        foreach (var p in Helpers.ProvsOf(state, Js.Str(tag)))
        {
            if (!Js.StrictEquals(p.Get("ctl"), tag)) continue;
            var n = Investment.Counts(p);
            landholders += Js.Num(n.Get(NationDataIds.Ari)) * 10;
            cultivators += Js.Num(n.Get(NationDataIds.Far));
            towns += (Js.Num(n.Get(NationDataIds.Cra)) + Js.Num(n.Get(NationDataIds.Art))) * 2 + Js.Num(n.Get(NationDataIds.Cap)) * 8;
            staff += Js.Num(n.Get(NationDataIds.Bur));
        }
        var weight = System.Math.Max(1, landholders + cultivators + towns);
        var amend = Js.Truthy(amended);
        var yes = (landholders * (amend ? .8 : .2) + cultivators * (amend ? .48 : .68) + towns * .61) / weight;
        var administration = Helpers.Clamp(staff / System.Math.Max(1, cultivators * .008), 0, 1);
        var r = new JsObject();
        r["landholders"] = landholders;
        r["cultivators"] = cultivators;
        r["towns"] = towns;
        r["staff"] = staff;
        r["yes"] = yes;
        r["administration"] = administration;
        r["passes"] = yes >= .5;
        return r;
    }

    /// <summary>landRevenueRate(country, province, pop, strength): the change in a rural class's tax rate under the reform.</summary>
    public static double Rate(JsObject country, JsObject province, JsObject pop, double strength)
    {
        if (country.Get("landRevenue") is not JsObject lr || !Js.Truthy(lr.Get("enacted"))) return 0;
        if (!Js.StrictEquals(province.Get("ctl"), country.Get("tag"))) return 0;
        var amended = Js.Truthy(lr.Get("amended"));
        var t = Js.Str(pop.Get("t"));
        if (t == NationDataIds.Far) return -strength * (amended ? .006 : .012);
        if (t == NationDataIds.Ari) return strength * (amended ? .008 : .02);
        return 0;
    }

    /// <summary>indiaAdministrator(province): who runs an Indian district, or null.</summary>
    public static string? IndiaAdministrator(State state, JsObject? province)
    {
        if (province is null || !Js.StrictEquals(province.Get("o"), NationDataIds.Gbr)) return null;
        var districts = (List<object?>)Tables.Get("COMPANY_DISTRICTS");
        if (!districts.Any(d => Js.StrictEquals(d, province.Get("id")))) return null;
        if (!Js.StrictEquals(province.Get("ctl"), NationDataIds.Gbr)) return "Occupied";
        return state.T < Js.Num(Tables.Get("COMPANY_TRANSFER")) ? "East India Company" : "Crown administration";
    }

    /// <summary>companyBudget(country): the East India Company's taxes, its pay to officials and its transfer to the Crown.</summary>
    public static double CompanyBudget(State state, JsObject country)
    {
        var g = state.G;
        var districts = ((List<object?>)Tables.Get("COMPANY_DISTRICTS"))
            .Select(id => Helpers.P(state, Js.Str(id)))
            .Where(p => IndiaAdministrator(state, p) == "East India Company")
            .Select(p => p!)
            .ToList();
        double taxes = 0;
        foreach (var p in districts) taxes += SumPops(p, q => Js.Or0(q.Get("_tax")));
        var retained = taxes * .12;
        var officials = districts.SelectMany(p => ((List<object?>)p["pops"]!).Select(q => (JsObject)q!))
            .Where(q => Js.StrictEquals(q.Get("t"), NationDataIds.Bur)).ToList();
        double population = 0;
        foreach (var q in officials) population += Js.Num(q.Get("n"));
        var prev = country.Get("companyBudget");
        var reserve = (Js.Truthy(prev) ? Js.Or0(((JsObject)prev!).Get("reserve")) : 0) + retained;
        var spent = Js.Truthy(population) ? System.Math.Min(reserve, retained * .75) : 0;
        if (Js.Truthy(population))
            foreach (var q in officials) q["cash"] = Js.Num(q.Get("cash")) + spent * Js.Num(q.Get("n")) / population;
        var transfer = state.T >= Js.Num(Tables.Get("COMPANY_TRANSFER")) ? reserve : 0;
        var cb = new JsObject();
        cb["month"] = Js.Num(g.Get("t"));
        cb["taxes"] = taxes;
        cb["retained"] = retained;
        cb["spent"] = spent;
        cb["remitted"] = taxes - retained;
        cb["reserve"] = reserve - spent - transfer;
        cb["transferred"] = transfer;
        country["companyBudget"] = cb;
        return retained - transfer;
    }

    private static double SumPops(JsObject p, System.Func<JsObject, double> f)
    {
        double s = 0;
        foreach (var q in (List<object?>)p["pops"]!) s += f((JsObject)q!);
        return s;
    }
}
