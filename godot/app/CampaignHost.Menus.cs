using Godot.Collections;
using LongCentury.Sim;

public partial class CampaignHost
{
    /// <summary>B609: the figures behind one of the Works, Economy and Research menus; empty without a player.</summary>
    public Dictionary MenuData(string page) => AsDictionary(MenuViews.Build(_state, page));
}
