#nullable enable
using System.Linq;

namespace LongCentury.Sim;

/// <summary>The frozen summary returned by campaignView() in src/turn.js.</summary>
public sealed record CampaignView(int Month, string Country, string Name, double Treasury,
    CampaignView.DecisionSummary? Decision)
{
    public sealed record DecisionSummary(string Title, int Month);

    internal static JsObject? ToScreenData(State state)
    {
        var summary = FromState(state);
        if (summary is null) return null;

        var view = new JsObject
        {
            ["month"] = (double)summary.Month,
            ["country"] = summary.Country,
            ["name"] = summary.Name,
            ["treasury"] = summary.Treasury,
        };
        CampaignNewsView.Populate(state, view);
        CampaignViewSheets.PopulateCountry(state, view);
        CampaignViewWorld.PopulateWorld(state, view);
        CampaignViewMenus.Populate(state, view);
        var country = Helpers.C(state, summary.Country)!;
        // flagOf (src/flags.js:30) shows the formed nation's flag; the top bar needs that tag.
        var formed = country.Get("formed");
        if (Js.Truthy(formed)) view["formed"] = formed;
        if (country.Get("rel") is JsObject && country.Get("truce") is JsObject)
        {
            var facts = new JsObject();
            foreach (var (tag, row) in state.Nations)
                if (tag != summary.Country && row is JsObject nation && Js.Truthy(nation.Get("alive")))
                    facts[tag] = Diplomacy.Facts(state, country, tag);
            view["diplomacy"] = new JsObject
            {
                ["casusBelli"] = Diplomacy.ClaimsForScreen(state, country).Cast<object?>().ToList(),
                ["facts"] = facts,
            };
        }
        return view;
    }

    public static CampaignView? FromState(State state)
    {
        if (state.Player is not string player || Helpers.C(state, player) is not { } country)
            return null;

        var decision = state.G.Get("card") is JsObject card
            ? new DecisionSummary(Js.Str(card.Get("title")), (int)Js.Num(card.Get("t")))
            : null;
        return new CampaignView(state.T, Js.Str(country.Get("tag")), Js.Str(country.Get("n")),
            Js.Num(country.Get("tr")), decision);
    }
}
