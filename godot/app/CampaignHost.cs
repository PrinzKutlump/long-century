#nullable enable
using Godot;
using Godot.Collections;
using LongCentury.Sim;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

/// <summary>Owns one campaign across title and game scene changes.</summary>
public partial class CampaignHost : Node
{
    private State _state = null!;
    private CommandBridge _campaign = null!;
    private readonly GameClock _clock = new();
    private bool _resumeAfterCard;
    private State? _startWorld;
    // The month runs on a worker thread so the screen keeps moving. Only one side touches the state at a time:
    // every method that reads or writes it calls Settle() first, which waits for the month to finish.
    private Task<(bool Advanced, string View)>? _month;
    private Dictionary? _finished;
    private object? _sentCard;  // the open card the screen already has

    public override void _Ready()
    {
        // NG4 (B268): month 0 comes from the C# new-game build; the JS snapshot stays embedded until the parity gate.
        _state = State.NewGame(7);
        _campaign = new CommandBridge(_state);
        GetTree().NodeAdded += AttachScreen;
    }

    public override void _ExitTree()
    {
        Settle();
        WaitForSaveWrite();  // leaving the tree must not cut a write still on its way to the disk
        GetTree().NodeAdded -= AttachScreen;
    }

    /// <summary>Starts a fresh campaign from the C# new-game build (NG3), for the title and the host test.</summary>
    public void StartNewGame(int seed)
    {
        Autosave();
        DropMonth();
        _state = State.NewGame(seed);
        _campaign = new CommandBridge(_state);
        _campaignId = NewCampaignId();
        _loadedSlot = "";
        _dirty = false;
        ResetEnding();
    }

    /// <summary>PLAY1a: starts a fresh campaign as a chosen nation, or warns and keeps the running one.</summary>
    public void StartNewGame(int seed, string player)
    {
        if (!IsKnownNation(player))
        {
            GD.PushWarning("Unknown or empty nation tag: " + (player ?? ""));
            return;
        }
        Autosave();
        DropMonth();
        _state = State.NewGame(seed, player);
        _campaign = new CommandBridge(_state);
        _campaignId = NewCampaignId();
        _loadedSlot = "";
        _dirty = false;
        ResetEnding();
    }

    /// <summary>PLAY1a: living nations, Great Powers first, then population largest first, ties by tag.</summary>
    public Godot.Collections.Array ListNations()
    {
        // The title page lists the 1836 world, also after returning from a running campaign.
        var state = _startWorld ??= State.NewGame(7);
        var ranked = (List<object?>)state.G["rank"]!;
        var armies = (List<object?>)state.G["armies"]!;
        var rows = new List<(string Tag, string Name, bool Civ, bool Great, int Provinces, double Population, JsObject Country)>();
        foreach (var (tag, row) in state.Nations)
        {
            if (row is not JsObject country || !Js.Truthy(country.Get("alive"))) continue;
            rows.Add((tag, Js.Str(country.Get("n")), Js.Truthy(country.Get("civ")),
                Diplomacy.IsGreatPower(state, tag), Helpers.ProvsOf(state, tag).Count, Helpers.PopOf(state, tag), country));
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
                ["rank"] = ranked.FindIndex(x => Js.StrictEquals(x, row.Tag)) + 1,
                // Land brigades, factory levels and literacy: what the nation choice compares.
                ["brigades"] = armies.OfType<JsObject>()
                    .Where(a => Js.StrictEquals(a.Get("o"), row.Tag) && !Js.Truthy(a.Get("reb")) && !Js.Truthy(a.Get("naval")))
                    .Sum(a => (a.Get("u") as List<object?>)?.Count ?? 0),
                ["factories"] = Helpers.Sum(Helpers.ProvsOf(state, row.Tag), p =>
                    Helpers.Sum((p.Get("factories") as List<object?> ?? new()).OfType<JsObject>(), f => Js.Or0(f.Get("lv")))),
                ["literacy"] = Js.Or0((row.Country.Get("stat") as JsObject)?.Get("lit")),
            });
        return result;
    }

    /// <summary>PLAY1a: stamps and applies a screen order, adding the fresh campaign view on success.</summary>
    public Dictionary ApplyOrder(Dictionary order)
    {
        if (order.TryGetValue("kind", out var kind) && kind.AsString() == "cheat")
            return new Dictionary { ["ok"] = false };
        Settle();
        if (_failed) return Refusal("END_BROKEN_ORDER");
        if (_ending.Length > 0) return Refusal("END_OVER_ORDER");
        var command = _campaign.Issue();
        foreach (var (key, value) in order)
        {
            var name = key.AsString();
            if (name is "month" or "serial") continue;
            command[name] = ToJs(value);
        }
        var result = _campaign.Apply(command);
        var output = AsDictionary(result);
        if (Js.Truthy(result.Get("ok"))) _dirty = true;
        CheckEnding();
        if (Js.Truthy(result.Get("ok"))) output["view"] = GetCampaignView();
        return output;
    }

    /// <summary>B620: the price of one more building of this kind in each of the player's provinces.</summary>
    public Dictionary BuildQuotes(string kind)
    {
        Settle();
        if (Stopped || _state.Player is not { } me || _state.Nations[me] is not JsObject country ||
            (kind != "rail" && !((JsObject)Tables.Get("BLD")).ContainsKey(kind)))
            return new Dictionary();
        return AsDictionary(Buildings.BuildQuotes(_state, country, kind));
    }

    /// <summary>O4: the kinds the build page can quote: rail and every building, factory good and great work.</summary>
    public Dictionary QuoteKinds()
    {
        return AsDictionary(Buildings.QuoteKinds());
    }

    /// <summary>O4: the price of one more factory of this good in each of the player's provinces.</summary>
    public Dictionary FactoryQuotes(string good)
    {
        Settle();
        if (Stopped || _state.Player is not { } me || _state.Nations[me] is not JsObject country ||
            !((JsObject)Tables.Get("RECIPE")).ContainsKey(good))
            return new Dictionary();
        return AsDictionary(Buildings.FactoryQuotes(_state, country, good));
    }

    /// <summary>O4: every great work with its effect, months, price and, when blocked, the reason.</summary>
    public Dictionary GreatWorkQuotes()
    {
        Settle();
        if (Stopped || _state.Player is not { } me || _state.Nations[me] is not JsObject country)
            return new Dictionary();
        return AsDictionary(Buildings.GreatWorkQuotes(_state, country));
    }

    /// <summary>PLAY1a: answers the open card and resumes the clock only if it was running when the card arrived.</summary>
    public Dictionary ChooseCard(string optionId)
    {
        Settle();
        if (Stopped || Events.CardChoose(_state, optionId) is null)
            return new Dictionary { ["ok"] = false };
        _dirty = true;
        if (_resumeAfterCard) _clock.Resume();
        _resumeAfterCard = false;
        CheckEnding();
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
    public string GetCoreHash()
    {
        Settle();
        return Canon.Sha256(_state.CoreText());
    }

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
        var enemies = new Array<string>();
        foreach (var tag in _state.Nations.Keys)
            if (War.Hostile(_state, me, tag)) enemies.Add(tag);
        view["enemies"] = enemies;
        view["friends"] = friends;
        view["seen"] = seen;
    }

    public Dictionary GetCampaignView()
    {
        Settle();
        return ViewFrom(Canon.Write(_campaign.View()));
    }

    private Dictionary ViewFrom(string json)
    {
        var view = Json.ParseString(json).AsGodotDictionary();
        // Owner (23 Dec 2026): screens show nation names, not tags. The names ride in the view.
        var names = new Dictionary();
        foreach (var (tag, row) in _state.Nations)
            if (row is JsObject country && Js.Truthy(country.Get("alive")))
                names[tag] = Js.Str(country.Get("n"));
        view["nationNames"] = names;
        AddSight(view);
        if (_state.Player is { } player && _state.Nations[player] is JsObject mine)
            view["tariffMax"] = Commands.TariffCapPercent(mine);
        view["ending"] = _ending;
        if (_ending.Length > 0) view.Remove("decision");  // nothing is left to decide
        return view;
    }

    /// <summary>CLK2b: current speed and paused flag of the UI clock.</summary>
    public Dictionary ClockState() => new()
    {
        ["speed"] = _clock.Speed, ["paused"] = _clock.Paused, ["ending"] = _ending, ["failed"] = _failed,
    };

    public void ClockSetSpeed(int speed) => _clock.SetSpeed(speed);

    public void ClockPause() => _clock.Pause();

    public void ClockResume()
    {
        if (!Stopped) _clock.Resume();
    }

    /// <summary>War or danger: stops the clock, so an open card no longer restarts it when answered.</summary>
    public void ClockStop()
    {
        _clock.Pause();
        _resumeAfterCard = false;
    }

    /// <summary>CLK2b: one clock call that finishes any month it starts. A visible card pauses and blocks advancing.</summary>
    public Dictionary ClockStep(double elapsedSeconds)
    {
        _sentCard = null;
        var step = ClockPoll(elapsedSeconds);
        if (!step.ContainsKey("started")) return step;
        Settle();
        return TakeFinished();
    }

    /// <summary>ClockStep for the screen: starts a due month in the background and returns at once;
    /// a later call hands back the result.</summary>
    public Dictionary ClockPoll(double elapsedSeconds)
    {
        if (_month is not null)
        {
            if (!_month.IsCompleted) return ClockResult(false, false, "");
            Settle();
        }
        if (_finished is not null) return TakeFinished();
        if (Stopped) return ClockResult(false, false, "");
        if (Js.Truthy(_state.G.Get("card")))
        {
            if (!_clock.Paused) _resumeAfterCard = true;
            _clock.Pause();
            // Send it once: rebuilding the whole screen every frame while a card waits made the game crawl.
            if (ReferenceEquals(_sentCard, _state.G.Get("card"))) return ClockResult(false, false, "");
            _sentCard = _state.G.Get("card");
            return ClockResult(false, true, Canon.Write(_campaign.View()));
        }
        if (_clock.MonthsDue(elapsedSeconds) == 0)
            return ClockResult(false, false, "");
        var state = _state;
        var campaign = _campaign;
        var breaks = _breakNextMonth;
        _month = Task.Run(() =>
        {
            if (breaks) throw new System.InvalidOperationException("Month broken on purpose by a test.");
            var advanced = Turn.AdvanceCampaign(state, state.T, headless: false) is not null;
            var draw = advanced || Js.Truthy(state.G.Get("card"));
            return (advanced, draw ? Canon.Write(campaign.View()) : "");
        });
        var started = ClockResult(false, false, "");
        started["started"] = true;
        return started;
    }

    // Waits for a running month, then does what must happen on the main thread.
    private void Settle()
    {
        if (_month is null) return;
        var month = _month;
        _month = null;
        bool advanced;
        string view;
        try
        {
            (advanced, view) = month.GetAwaiter().GetResult();
        }
        catch (System.Exception error)
        {
            FailMonth(error);
            return;
        }
        _dirty = true;
        CheckEnding();
        var card = _ending.Length == 0 && Js.Truthy(_state.G.Get("card"));
        if (card)
        {
            _resumeAfterCard = !_clock.Paused;
            _clock.Pause();
        }
        _finished = ClockResult(advanced, card, view);
        if (advanced && (_state.T == 1 || _state.T % 12 == 0))
            Autosave();
    }

    private Dictionary TakeFinished()
    {
        var result = _finished!;
        _finished = null;
        if (result["card"].AsBool()) _sentCard = _state.G.Get("card");
        return result;
    }

    // A new or loaded campaign replaces the state, so an old month's result is thrown away.
    private void DropMonth()
    {
        Settle();
        _finished = null;
    }

    private Dictionary ClockResult(bool advanced, bool card, string view) => new()
    {
        ["advanced"] = advanced,
        ["card"] = card,
        ["view"] = view.Length > 0 ? ViewFrom(view) : new Dictionary(),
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

        Settle();
        var command = _campaign.Issue();
        command["kind"] = "cheat";
        command["testBuild"] = true;
        _dirty = true;
        return AsDictionary(_campaign.Apply(command));
    }

    private static Dictionary AsDictionary(JsObject? data) => data is null
        ? new Dictionary()
        : Json.ParseString(Canon.Write(data)).AsGodotDictionary();
}
