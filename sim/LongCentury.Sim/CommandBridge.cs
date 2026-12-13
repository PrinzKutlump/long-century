#nullable enable
namespace LongCentury.Sim;

/// <summary>
/// One entry point for the Godot screens before the live CampaignView (#998): a fixture-backed state, the frozen
/// campaign view (src/turn.js campaignView) and the single ExecCommand order route. Screens read <see cref="View"/>
/// and send every order through <see cref="Apply"/>; they never touch the state itself.
/// </summary>
public sealed class CommandBridge
{
    private readonly State _state;

    public CommandBridge(State state) => _state = state;

    /// <summary>Builds the bridge from a core state dump (the fixture), as tools/state_dump.mjs writes it.</summary>
    public static CommandBridge FromCore(string coreJson) => new(State.FromCore(coreJson));

    /// <summary>
    /// campaignView() from src/turn.js: the frozen screen snapshot. A fresh copy each call, so a screen cannot change
    /// the campaign through it. Null when no player is set.
    /// </summary>
    public JsObject? View()
    {
        if (_state.Player is not string player || _state.Nations.Get(player) is not JsObject country)
            return null;

        var view = new JsObject
        {
            ["month"] = (double)_state.T,
            ["country"] = country.Get("tag"),
            ["name"] = country.Get("n"),
            ["treasury"] = country.Get("tr"),
        };
        view["decision"] = _state.G.Get("card") is JsObject card
            ? new JsObject { ["title"] = card.Get("title"), ["month"] = card.Get("t") }
            : null;
        return view;
    }

    /// <summary>issueCampaignCommand(actor): the month and next serial for a new order.</summary>
    public JsObject Issue(string? actor = null) => Commands.IssueCampaignCommand(_state, actor);

    /// <summary>
    /// applyCampaignCommand(command): runs the order through ExecCommand for the player, or for a scenario actor when
    /// one is named. The result is ExecCommand's own object; refusals leave the state and the serial alone.
    /// </summary>
    public JsObject Apply(JsObject? command, string? actor = null, bool auto = false) =>
        Commands.ExecCommand(_state, actor ?? _state.Player, command, auto);
}
