#nullable enable
namespace LongCentury.Sim;

/// <summary>
/// Exposes the campaign view and command route to Godot screens using an active state or a loaded fixture.
/// </summary>
public sealed class CommandBridge
{
    private readonly State _state;

    public CommandBridge(State state) => _state = state;

    /// <summary>Builds the bridge from a core state dump (the fixture), as tools/state_dump.mjs writes it.</summary>
    public static CommandBridge FromCore(string coreJson) => new(State.FromCore(coreJson));

    /// <summary>Returns a fresh snapshot of the current campaign, or null when no player is set.</summary>
    public JsObject? View() => CampaignView.ToScreenData(_state);

    /// <summary>The canonical core text of the live state (docs/PARITY.md), for the headless Godot host test.</summary>
    public string CoreText() => _state.CoreText();

    /// <summary>issueCampaignCommand(actor): the month and next serial for a new order.</summary>
    public JsObject Issue(string? actor = null) => Commands.IssueCampaignCommand(_state, actor);

    /// <summary>
    /// applyCampaignCommand(command): runs the order through ExecCommand for the player, or for a scenario actor when
    /// one is named. The result is ExecCommand's own object; refusals leave the state and the serial alone.
    /// </summary>
    public JsObject Apply(JsObject? command, string? actor = null, bool auto = false) =>
        Commands.ExecCommand(_state, actor ?? _state.Player, command, auto);
}
