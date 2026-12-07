#nullable enable
using System;
using System.Collections.Generic;

namespace LongCentury.Sim;

public static partial class Military
{
    public static bool CanEnterLand(State state, string tag, JsObject province, string? rebellionTarget = null)
    {
        if (Js.Truthy(province.Get("waste"))) return false;
        var owner = province.Get("o");
        if (!string.IsNullOrEmpty(rebellionTarget)) return Js.StrictEquals(owner, rebellionTarget);
        if (!Js.Truthy(owner) || Js.StrictEquals(owner, tag)) return true;

        var other = Js.Str(owner);
        var country = Helpers.C(state, tag);
        if (country is not null)
        {
            if (((List<object?>)country["ally"]!).Contains(other)) return true;
            if (Helpers.C(state, other) is { } ally)
                foreach (var id in (List<object?>)country["war"]!)
                    if (War.WarSide(state, id, tag) == War.WarSide(state, id, other) &&
                        ((List<object?>)ally["war"]!).Contains(id)) return true;
        }

        return War.Hostile(state, tag, other);
    }

    public static List<string>? FindLandPath(State state, JsObject army, string destination)
    {
        var start = Js.Str(army.Get("loc"));
        if (start == destination) return new List<string>();
        var tag = Js.Str(army.Get("o"));
        var rebellionTarget = (army["reb"] as JsObject)?["vs"] as string;
        var units = ((List<object?>)army["u"]!).Count;
        var distances = new Dictionary<string, double>(StringComparer.Ordinal) { [start] = 0 };
        var previous = new Dictionary<string, string>(StringComparer.Ordinal);
        var visited = new HashSet<string>(StringComparer.Ordinal);
        // The reference uses a stable sort, so neighbours discovered first win ties.
        var queue = new PriorityQueue<string, (double Distance, int Order)>();
        var order = 0;
        queue.Enqueue(start, (0, order++));
        while (queue.TryDequeue(out var current, out var priority))
        {
            if (!visited.Add(current)) continue;
            if (current == destination)
            {
                var path = new List<string>();
                for (var location = destination; location != start; location = previous[location])
                    path.Add(location);
                path.Reverse();
                return path;
            }

            foreach (var next in World.Map.Adj[current])
            {
                if (visited.Contains(next)) continue;
                var province = Helpers.P(state, next)!;
                if (!CanEnterLand(state, tag, province, rebellionTarget)) continue;
                var overcrowding = next != destination && units > SupplyLimit(province) * 1.5 ? 1.5 : 0;
                var distance = priority.Distance + (LandTerrainTime(province) + overcrowding);
                if (distances.TryGetValue(next, out var best) && distance >= best) continue;
                distances[next] = distance;
                previous[next] = current;
                queue.Enqueue(next, (distance, order++));
            }
        }

        return null;
    }

    private static double LandTerrainTime(JsObject province)
    {
        var terrain = (JsObject)((JsObject)Tables.Get("TERRAIN")!)[Js.Str(province.Get("t"))]!;
        var rail = 1 + .15 * Num(province.Get("rail")) + .06 * Projects.Bxl(province, "depot");
        return Num(terrain.Get("move")) / rail;
    }
}
