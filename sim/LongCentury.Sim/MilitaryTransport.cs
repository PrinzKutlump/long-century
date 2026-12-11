#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Military
{
    public static double TransportCapacity(State state, string tag)
    {
        var units = BattleArray(state.G, "armies").Cast<JsObject>()
            .Where(a => Js.StrictEquals(a.Get("o"), tag) && Js.Truthy(a.Get("naval"))).SelectMany(BattleUnits);
        return Helpers.Sum(units, u => Js.Or0(BattleUnitDefinition(u).Get("cap")) * Num(u.Get("str")));
    }

    internal static List<string>? MovementPath(State state, JsObject army, string destination) =>
        FindMovementPath(state, army, destination, landOnly: false);

    public static bool OrderMove(State state, JsObject army, string destination)
    {
        var route = MovementPath(state, army, destination);
        if (route is null) return false;
        army["path"] = route.Cast<object?>().ToList();
        army["dest"] = destination;
        if (!PrepareMovementLeg(state, army)) return false;
        army["eta"] = route.Count > 0 ? MovementEdgeTime(state, army, route[0]) : 0.0;
        return true;
    }

    public static JsObject SeaCheck(State state, JsObject army, string destination)
    {
        var path = FindMovementPath(state, army, destination, landOnly: false);
        var start = Js.Str(army.Get("loc"));
        var port = path is null ? null : DeparturePort(start, path);
        var need = BrigadeCount(army);
        if (path is not null)
        {
            var result = new JsObject { ["ok"] = 1.0, ["path"] = path.Cast<object?>().ToList() };
            if (port is null) return result;
            result["sea"] = 1.0;
            result["port"] = port;
            result["need"] = (double)need;
            result["have"] = CapacityAt(state, army, port);
            return result;
        }

        var hypothetical = FindMovementPath(state, army, destination, landOnly: false, ignoreCapacity: true);
        port = hypothetical is null ? null : DeparturePort(start, hypothetical);
        if (port is null)
            return new JsObject { ["ok"] = 0.0, ["txt"] = "No way through: the road is blocked by wasteland or foreign land." };
        var have = CapacityAt(state, army, port);
        var name = Js.Str(Helpers.P(state, port)!.Get("n"));
        return new JsObject
        {
            ["ok"] = 0.0, ["port"] = port, ["need"] = (double)need, ["have"] = have,
            ["txt"] = FormattableString.Invariant($"Crossing water from {name} needs room for {need} brigades; the transports there have room for {Math.Floor(have)}. Build transports in that port."),
        };
    }

    private static string? DeparturePort(string start, IEnumerable<string> path)
    {
        foreach (var next in path)
        {
            if (!World.Map.Adj[start].Contains(next)) return start;
            start = next;
        }
        return null;
    }

    private static double CapacityAt(State state, JsObject army, string port) =>
        PortCapacity(BattleArray(state.G, "armies").Cast<JsObject>(), Js.Str(army.Get("o")), port, army);

    private static bool IsOpposedLanding(State state, JsObject army, JsObject province)
    {
        var owner = province.Get("o");
        var controller = province.Get("ctl");
        return Js.Truthy(owner) && War.Hostile(state, Js.Str(army.Get("o")), Js.Str(Js.Truthy(controller) ? controller : owner));
    }

    private static bool PrepareMovementLeg(State state, JsObject army)
    {
        if (Js.Truthy(army.Get("naval"))) return true;
        var location = Js.Str(army.Get("loc"));
        var path = BattleArray(army, "path");
        var embarked = Js.Truthy(army.Get("tr"));
        if (path.Count == 0 || !Js.Truthy(path[0]) || World.Map.Adj[location].Contains(Js.Str(path[0])))
        {
            if (embarked)
            {
                army["tr"] = null;
                if (IsOpposedLanding(state, army, Helpers.P(state, location)!)) army["lnd"] = 2.0;
            }
            return true;
        }
        if (embarked) return true;

        var need = BrigadeCount(army);
        var have = CapacityAt(state, army, location);
        if (have >= need - .01)
        {
            army["tr"] = new JsObject { ["p"] = location, ["n"] = (double)need };
            return true;
        }

        army["path"] = new List<object?>();
        army["dest"] = null;
        army["eta"] = 0.0;
        if (IsPlayerBattleArmy(state, army))
        {
            var name = Js.Str(Helpers.P(state, location)!.Get("n"));
            Money.Msg(state, "war", FormattableString.Invariant(
                $"The army cannot sail from {name}: it needs room for {need} brigades and the transports there have room for {Math.Floor(have)}."));
        }
        return false;
    }

    internal static double MovementEdgeTime(State state, JsObject army, string next)
    {
        var location = Js.Str(army.Get("loc"));
        if (World.Map.Adj[location].Contains(next)) return LandEdgeTime(state, army, next);

        var lane = World.Map.SeaAdj[location].FindIndex(edge => edge.To == next);
        var months = lane >= 0 ? World.Map.SeaAdj[location][lane].M : 1.0;
        var path = BattleArray(army, "path");
        var lands = path.Count < 2 || path[1] is null || World.Map.Adj[next].Contains(Js.Str(path[1]));
        return months + (!Js.Truthy(army.Get("naval")) && lands &&
            IsOpposedLanding(state, army, Helpers.P(state, next)!) ? 1 : 0);
    }
}
