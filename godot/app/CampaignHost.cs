#nullable enable
using Godot;
using Godot.Collections;
using LongCentury.Sim;
using System.Collections.Generic;

/// <summary>Owns one campaign across title and game scene changes.</summary>
public partial class CampaignHost : Node
{
    private State _state = null!;
    private CommandBridge _campaign = null!;
    private readonly GameClock _clock = new();
    private bool _resumeAfterCard;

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
        _clock.Pause();
        _resumeAfterCard = false;
    }

    /// <summary>PLAY1a: starts a fresh campaign as a chosen nation, or warns and keeps the running one.</summary>
    public void StartNewGame(int seed, string player)
    {
        if (!IsKnownNation(player))
        {
            GD.PushWarning("Unknown or empty nation tag: " + (player ?? ""));
            return;
        }
        _state = State.NewGame(seed, player);
        _campaign = new CommandBridge(_state);
        _clock.Pause();
        _resumeAfterCard = false;
    }

    /// <summary>PLAY1a: living nations, Great Powers first, then population largest first, ties by tag.</summary>
    public Godot.Collections.Array ListNations()
    {
        var rows = new List<(string Tag, string Name, bool Civ, bool Great, int Provinces, double Population)>();
        foreach (var (tag, row) in _state.Nations)
        {
            if (row is not JsObject country || !Js.Truthy(country.Get("alive"))) continue;
            rows.Add((tag, Js.Str(country.Get("n")), Js.Truthy(country.Get("civ")),
                Diplomacy.IsGreatPower(_state, tag), Helpers.ProvsOf(_state, tag).Count, Helpers.PopOf(_state, tag)));
        }
        rows.Sort((a, b) =>
        {
            var great = b.Great.CompareTo(a.Great);
            if (great != 0) return great;
            var population = b.Population.CompareTo(a.Population);
            return population != 0 ? population : string.CompareOrdinal(a.Tag, b.Tag);
        });
        var result = new Godot.Collections.Array();
        foreach (var row in rows)
            result.Add(new Dictionary
            {
                ["tag"] = row.Tag, ["name"] = row.Name, ["civ"] = row.Civ, ["great"] = row.Great,
                ["provinces"] = row.Provinces, ["population"] = row.Population,
            });
        return result;
    }

    /// <summary>PLAY1a: stamps and applies a screen order, adding the fresh campaign view on success.</summary>
    public Dictionary ApplyOrder(Dictionary order)
    {
        if (order.TryGetValue("kind", out var kind) && kind.AsString() == "cheat")
            return new Dictionary { ["ok"] = false };
        var command = _campaign.Issue();
        foreach (var (key, value) in order)
        {
            var name = key.AsString();
            if (name is "month" or "serial") continue;
            command[name] = ToJs(value);
        }
        var result = _campaign.Apply(command);
        var output = AsDictionary(result);
        if (Js.Truthy(result.Get("ok"))) output["view"] = GetCampaignView();
        return output;
    }

    /// <summary>PLAY1a: answers the open card and resumes the clock only if it was running when the card arrived.</summary>
    public Dictionary ChooseCard(string optionId)
    {
        if (Events.CardChoose(_state, optionId) is null)
            return new Dictionary { ["ok"] = false };
        if (_resumeAfterCard) _clock.Resume();
        _resumeAfterCard = false;
        return new Dictionary { ["ok"] = true, ["view"] = GetCampaignView() };
    }

    private static bool IsKnownNation(string player)
    {
        if (string.IsNullOrEmpty(player)) return false;
        var world = (JsObject)Tables.Get("WORLD");
        foreach (var item in (List<object?>)world["nats"]!)
            if (item is JsObject row && Js.StrictEquals(row.Get("tag"), player)) return true;
        return false;
    }

    private static object? ToJs(Variant value) => value.VariantType switch
    {
        Variant.Type.Nil => null,
        Variant.Type.Bool => value.AsBool(),
        Variant.Type.Int => (double)value.AsInt64(),
        Variant.Type.Float => value.AsDouble(),
        Variant.Type.String or Variant.Type.StringName => value.AsString(),
        Variant.Type.Dictionary => ToJsObject(value.AsGodotDictionary()),
        Variant.Type.Array => ToJsList(value.AsGodotArray()),
        _ => throw new System.InvalidOperationException("Unsupported order value: " + value.VariantType),
    };

    private static JsObject ToJsObject(Dictionary data)
    {
        var result = new JsObject();
        foreach (var (key, value) in data) result[key.AsString()] = ToJs(value);
        return result;
    }

    private static List<object?> ToJsList(Godot.Collections.Array data)
    {
        var result = new List<object?>();
        foreach (var item in data) result.Add(ToJs(item));
        return result;
    }

    /// <summary>Canonical month-0 core hash, checked against the JS dump by the headless test.</summary>
    public string GetCoreHash() => Canon.Sha256(_state.CoreText());

    /// <summary>The old game's rule for which armies are on the map: ours, our friends', and any in or
    /// beside a province we or a friend control. Display only.</summary>
    private void AddSight(Dictionary view)
    {
        var me = _state.Player;
        if (me is null || _state.Nations[me] is not JsObject mine) return;
        var friends = new Array<string> { me };
        foreach (var tag in (List<object?>)mine["ally"]!) friends.Add((string)tag!);
        foreach (var war in (List<object?>)mine["war"]!)
        {
            var side = War.WarSide(_state, war, me);
            foreach (var tag in _state.Nations.Keys)
                if (War.WarSide(_state, war, tag) == side && !friends.Contains(tag)) friends.Add(tag);
        }
        var seen = new Dictionary();
        foreach (var province in _state.PList)
        {
            if (province.Get("ctl") is not string holder || !friends.Contains(holder)) continue;
            var id = Js.Str(province.Get("id"));
            seen[id] = true;
            if (World.Map.Adj.TryGetValue(id, out var beside))
                foreach (var next in beside) seen[next] = true;
        }
        view["friends"] = friends;
        view["seen"] = seen;
    }

    public Dictionary GetCampaignView()
    {
        // Owner (23 Dec 2026): screens show nation names, not tags. The names ride in the view.
        var view = AsDictionary(_campaign.View());
        var names = new Dictionary();
        foreach (var row in ListNations())
        {
            var nation = (Dictionary)row;
            names[nation["tag"]] = nation["name"];
        }
        view["nationNames"] = names;
        AddSight(view);
        return view;
    }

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
            if (!_clock.Paused) _resumeAfterCard = true;
            _clock.Pause();
            return ClockResult(false, true);
        }
        if (_clock.MonthsDue(elapsedSeconds) == 0)
            return ClockResult(false, false);
        var advanced = Turn.AdvanceCampaign(_state, _state.T, headless: false) is not null;
        if (advanced && _state.T > 0 && _state.T % 12 == 0)
            Autosave();
        var card = Js.Truthy(_state.G.Get("card"));
        if (card)
        {
            _resumeAfterCard = !_clock.Paused;
            _clock.Pause();
        }
        return ClockResult(advanced, card);
    }

    /// <summary>B597: the old game's red End button. Runs one month now; the clock is not changed.</summary>
    public Dictionary EndMonth()
    {
        if (Js.Truthy(_state.G.Get("card"))) return ClockResult(false, true);
        var advanced = Turn.AdvanceCampaign(_state, _state.T, headless: false) is not null;
        if (advanced && _state.T > 0 && _state.T % 12 == 0)
            Autosave();
        var card = Js.Truthy(_state.G.Get("card"));
        if (card)
        {
            _resumeAfterCard = !_clock.Paused;
            _clock.Pause();
        }
        return ClockResult(advanced, card);
    }

    private Dictionary ClockResult(bool advanced, bool card) => new()
    {
        ["advanced"] = advanced,
        ["card"] = card,
        ["view"] = advanced || card ? GetCampaignView() : new Dictionary(),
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
