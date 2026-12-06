#nullable enable

namespace LongCentury.Sim;

public static class Politics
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
}
