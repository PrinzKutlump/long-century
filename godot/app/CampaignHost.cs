#nullable enable
using Godot;
using Godot.Collections;
using LongCentury.Sim;

/// <summary>Owns one campaign across title and game scene changes.</summary>
public partial class CampaignHost : Node
{
    private State _state = null!;
    private CommandBridge _campaign = null!;
    private readonly GameClock _clock = new();

    public override void _Ready()
    {
        // NG4 (B268): month 0 comes from the C# new-game build; the JS snapshot stays embedded until the parity gate.
        _state = State.NewGame(7);
        _campaign = new CommandBridge(_state);
        GetTree().NodeAdded += AttachScreen;
    }

    public override void _ExitTree() => GetTree().NodeAdded -= AttachScreen;

    /// <summary>Starts a fresh campaign from the C# new-game build (NG3), for the title and the host test.</summary>
    public void StartNewGame(int seed)
    {
        _state = State.NewGame(seed);
        _campaign = new CommandBridge(_state);
    }

    /// <summary>Canonical month-0 core hash, checked against the JS dump by the headless test.</summary>
    public string GetCoreHash() => Canon.Sha256(_state.CoreText());

    public Dictionary GetCampaignView() => AsDictionary(_campaign.View());

    /// <summary>CLK2b: current speed and paused flag of the UI clock.</summary>
    public Dictionary ClockState() => new() { ["speed"] = _clock.Speed, ["paused"] = _clock.Paused };

    public void ClockSetSpeed(int speed) => _clock.SetSpeed(speed);

    public void ClockPause() => _clock.Pause();

    public void ClockResume() => _clock.Resume();

    /// <summary>CLK2b: one clock call. A visible card always pauses and blocks advancing.</summary>
    public Dictionary ClockStep(double elapsedSeconds)
    {
        if (Js.Truthy(_state.G.Get("card")))
        {
            _clock.Pause();
            return ClockResult(false, true);
        }
        if (_clock.MonthsDue(elapsedSeconds) == 0)
            return ClockResult(false, false);
        var advanced = Turn.AdvanceCampaign(_state, _state.T, headless: false) is not null;
        var card = Js.Truthy(_state.G.Get("card"));
        if (card) _clock.Pause();
        return ClockResult(advanced, card);
    }

    private Dictionary ClockResult(bool advanced, bool card) => new()
    {
        ["advanced"] = advanced,
        ["card"] = card,
        ["view"] = GetCampaignView(),
    };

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
