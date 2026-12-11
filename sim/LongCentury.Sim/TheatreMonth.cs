#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Theatre
{
    public static void Synchronize(State state)
    {
        if (!Js.Truthy(state.G.Get("th"))) state.G["th"] = new JsObject();
        var player = state.G.Get("player");
        if (Js.Truthy(player) && Helpers.C(state, Js.Str(player)) is not null) SyncFleets(state, Js.Str(player));

        void Identify(JsObject leader)
        {
            if (Js.Truthy(leader.Get("id"))) return;
            var serial = Js.Or0(state.G.Get("gid")) + 1;
            state.G["gid"] = serial;
            leader["id"] = "g" + Js.Str(serial);
        }

        foreach (var (_, value) in state.Nations)
        {
            var leaders = ((JsObject)value!)["leaders"] as List<object?>;
            if (leaders is null) continue;
            foreach (var leader in leaders.Cast<JsObject>()) Identify(leader);
        }

        foreach (var army in AllArmies(state).Cast<JsObject>())
        {
            if (army["gen"] is JsObject leader) Identify(leader);
            if (Js.Truthy(army.Get("naval")) || Js.Truthy(army.Get("reb"))) continue;
            if (Js.Truthy(army.Get("xf")) && ArmyPath(army).Count == 0) army["xf"] = null;
            var assignment = army.Get("th");
            if (!Js.StrictEquals(assignment, "res") && FindRegion(assignment) is null)
                army["th"] = ProvinceRegions.Value.TryGetValue(Location(army), out var region) ? region : JsUndefined.Value;
        }
    }

    public static void Month(State state)
    {
        foreach (var (_, value) in state.Nations)
        {
            var country = (JsObject)value!;
            if (!Js.Truthy(country.Get("alive"))) continue;
            Synchronize(state);
            RunLandOrders(state, country);
        }
        if (state.G["thr"] is JsObject reports)
        {
            foreach (var (_, entry) in reports)
            {
                var regions = (JsObject)entry!;
                foreach (var (id, report) in regions.ToArray())
                    if (Js.Num(((JsObject)report!).Get("t")) < Js.Num(state.G.Get("t")) - 24) regions.Remove(id);
            }
        }

        foreach (var (_, value) in state.Nations)
        {
            var country = (JsObject)value!;
            if (Js.Truthy(country.Get("alive")) && !Js.Truthy(country.Get("ai"))) RunNavalOrders(state, country);
        }
    }
}
