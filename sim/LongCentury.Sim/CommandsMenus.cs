#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Commands
{
    /// <summary>B609: the old Economy page's import policy buttons (src/ui.js importpolicy).</summary>
    private static JsObject ImportPolicyOrder(JsObject country, JsObject command)
    {
        if (command.Get("policy") is not string policy || policy is not ("balanced" or "industry" or "essentials"))
            return Refuse("Unknown import policy.");
        country["importPolicy"] = policy;
        return new() { ["ok"] = true, ["txt"] = "Import policy updated." };
    }

    /// <summary>B609: the old Research page's "Modernize" order (src/ui.js upg).</summary>
    private static JsObject UpgradeOrder(State state, JsObject country, JsObject command)
    {
        var province = command.Get("province") is string id ? Helpers.P(state, id) : null;
        var tag = country.Get("tag");
        if (province is null || !Js.StrictEquals(province.Get("o"), tag) || !Js.StrictEquals(province.Get("ctl"), tag))
            return Refuse("We do not control this province.");
        var index = command.Get("factory") is double n ? (int)n : -1;
        if (province.Get("factories") is not List<object?> list || index < 0 || index >= list.Count ||
            list[index] is not JsObject factory || !Projects.UpgCan(country, province, factory))
            return Refuse("These works cannot be modernized now.");
        Projects.StartUpgrade(state, country, province, factory, true);
        return new() { ["ok"] = true, ["txt"] = "Work begins to modernize the works." };
    }
}
