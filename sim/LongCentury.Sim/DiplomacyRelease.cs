#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Diplomacy
{
    /// <summary>
    /// releaseOptions(them) (src/diplo.js:139): the dormant nations that can be released from each enemy, in JS order.
    /// One entry per culture that has more than 40% of a province's population, with the JS field order.
    /// </summary>
    public static List<JsObject> ReleaseOptions(State state, IEnumerable<object?> them)
    {
        var options = new List<JsObject>();
        foreach (var value in them)
        {
            var tag = Js.Str(value);
            if (Helpers.C(state, tag) is not { } country || !Js.Truthy(country.Get("alive"))) continue;
            var total = Math.Max(1, Helpers.PopOf(state, tag));
            var land = Helpers.ProvsOf(state, tag);
            var accepted = country["acc"] as List<object?> ?? [];
            var cultures = new List<string>();
            foreach (var p in land)
                foreach (var pop in List(p, "pops").Cast<JsObject>())
                {
                    var culture = Js.Str(pop.Get("c"));
                    if (Js.StrictEquals(culture, Js.Str(country.Get("cul"))) || accepted.Contains(pop.Get("c"))) continue;
                    if (!cultures.Contains(culture)) cultures.Add(culture);
                }
            foreach (var code in cultures)
            {
                var dormant = ReleaseNation(code);
                if (dormant is null ||
                    (Helpers.C(state, Js.Str(dormant[0])) is { } active && Js.Truthy(active.Get("alive")))) continue;
                var population = 0.0;
                var provinces = 0;
                foreach (var p in land)
                {
                    var size = Number(p, "pop");
                    var matching = Helpers.Sum(
                        List(p, "pops").Cast<JsObject>().Where(pop => Js.StrictEquals(pop.Get("c"), code)),
                        pop => Number(pop, "n"));
                    if (!(matching / Math.Max(1, size) > .4)) continue;
                    population += size;
                    provinces++;
                }
                if (provinces == 0) continue;
                options.Add(new JsObject
                {
                    ["from"] = tag,
                    ["cul"] = code,
                    ["name"] = dormant[1],
                    ["pop"] = population,
                    ["n"] = (double)provinces,
                    ["share"] = population / total,
                });
            }
        }
        return options;
    }
}
