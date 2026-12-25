#if DEBUG
#nullable enable
using Godot;
using LongCentury.Sim;

/// <summary>Test builds only, for every_button_test.gd (C9, #2215): puts the campaign where a button can be pressed
/// without playing decades first. Nothing in the game calls these.</summary>
public partial class CampaignHost
{
    /// <summary><paramref name="attacker"/> declares war on the player.</summary>
    public void DebugWar(string attacker)
    {
        if (!OS.IsDebugBuild() || _state.Player is not { } player) return;
        Settle();
        // "cong": straight to war, with no congress of the Powers first.
        Diplomacy.DeclareWar(_state, attacker, player, new JsObject { ["k"] = "humble", ["cong"] = true });
    }

    /// <summary>Sets one field of a nation: debt, research points and the like.</summary>
    public void DebugSet(string tag, string field, Variant value)
    {
        if (!OS.IsDebugBuild()) return;
        Settle();
        if (_state.Nations[tag] is JsObject country) country[field] = ToJs(value);
    }
}
#endif
