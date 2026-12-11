#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Diplomacy
{
    public static string NextWarId(State state)
    {
        var current = state.G.Get("nextWarId");
        var next = 100.0;
        if (current is null or JsUndefined)
        {
            foreach (var war in List(state.G, "wars").Cast<JsObject>())
            {
                var id = Js.Str(war.Get("id"));
                var suffix = id.Length > 0 ? id[1..] : "";
                if (!double.TryParse(suffix, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ||
                    !Js.Truthy(value)) value = 0;
                next = Math.Max(next, value + 1);
            }
        }
        else next = Js.Num(current);

        state.G["nextWarId"] = next + 1;
        return "w" + Js.Str(next);
    }

    public static void JoinWar(State state, JsObject war, string tag, int side)
    {
        var country = Helpers.C(state, tag);
        if (country is null || !Js.Truthy(country.Get("alive"))) return;
        var memberships = List(country, "war");
        var id = war.Get("id");
        if (memberships.Contains(id)) return;

        List(war, side == 1 ? "att" : "def").Add(tag);
        memberships.Add(id);
    }

    public static void PaymentsMonth(State state)
    {
        var month = Number(state.G, "t");
        foreach (var (_, item) in state.Nations)
        {
            var subject = (JsObject)item!;
            if (subject["subjectAgreement"] is not JsObject agreement || !Js.Truthy(subject.Get("alive")) ||
                Number(agreement, "until") <= month || !Js.StrictEquals(subject.Get("overlord"), agreement.Get("ruler"))) continue;
            var ruler = Helpers.C(state, Js.Str(agreement.Get("ruler")));
            if (ruler is null || !Js.Truthy(ruler.Get("alive"))) continue;

            var amount = Payment(ruler, Number(agreement, "share"));
            ruler["tr"] = Number(ruler, "tr") - amount;
            subject["tr"] = Number(subject, "tr") + amount;
        }

        foreach (var (_, item) in state.Nations)
        {
            var payer = (JsObject)item!;
            if (!Js.Truthy(payer.Get("alive")) || payer["owes"] is not List<object?> agreements ||
                agreements.Count == 0) continue;
            var active = agreements.Cast<JsObject>().Where(agreement => Number(agreement, "until") > month &&
                Helpers.C(state, Js.Str(agreement.Get("to"))) is { } recipient && Js.Truthy(recipient.Get("alive"))).ToArray();
            payer["owes"] = active.Cast<object?>().ToList();

            foreach (var agreement in active)
            {
                var recipient = Helpers.C(state, Js.Str(agreement.Get("to")))!;
                var amount = Payment(payer, Number(agreement, "share"));
                payer["tr"] = Number(payer, "tr") - amount;
                recipient["tr"] = Number(recipient, "tr") + amount;
            }
        }

        static double Payment(JsObject payer, double share) =>
            Math.Min(Math.Max(0, Number(payer, "tr")), Js.Or0(Object(payer, "stat").Get("inc")) * share);
    }
}
