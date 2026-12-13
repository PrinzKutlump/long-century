#nullable enable
using Godot;
using Godot.Collections;
using LongCentury.Sim;

/// <summary>Owns one campaign across title and game scene changes.</summary>
public partial class CampaignHost : Node
{
    private CommandBridge _campaign = null!;

    public override void _Ready()
    {
        // NG4 (#1322): the campaign is a C# month-0 state. The embedded Jan 1836 snapshot stays in the assembly
        // until the parity gate passes, but New game no longer reads it.
        _campaign = new CommandBridge(State.NewGame(7));
        GetTree().NodeAdded += AttachScreen;
    }

    public override void _ExitTree() => GetTree().NodeAdded -= AttachScreen;

    public Dictionary GetCampaignView() => AsDictionary(_campaign.View());

    /// <summary>The canonical core text of the live campaign (docs/PARITY.md), for the headless host test.</summary>
    public string GetCampaignCore() => _campaign.CoreText();

    private void AttachScreen(Node screen)
    {
        if (screen.GetParent() != GetTree().Root) return;

        if (screen.SceneFilePath == "res://ui/title.tscn" && OS.IsDebugBuild())
            screen.Call("configure", Callable.From<Dictionary, Dictionary>(ApplyTestCommand));

        if (screen.SceneFilePath == "res://ui/shell.tscn")
            screen.Connect(SignalName.Ready, Callable.From(() => screen.Call("set_campaign_view", GetCampaignView())),
                (uint)ConnectFlags.OneShot);
    }

    private Dictionary ApplyTestCommand(Dictionary order)
    {
        if (!OS.IsDebugBuild() || !order.TryGetValue("kind", out var kind) || kind.AsString() != "cheat")
            return new Dictionary { ["ok"] = false, ["cheat"] = 0 };

        var command = _campaign.Issue();
        command["kind"] = "cheat";
        command["testBuild"] = true;
        return AsDictionary(_campaign.Apply(command));
    }

    private static Dictionary AsDictionary(JsObject? data) => data is null
        ? new Dictionary()
        : Json.ParseString(Canon.Write(data)).AsGodotDictionary();
}
