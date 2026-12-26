#nullable enable
using Godot;
using Godot.Collections;
using LongCentury.Sim;
using System;

/// <summary>C4: when the campaign is over (January 1936, or the player's nation is gone) and when a month
/// failed with an error. In both cases time stays stopped. Screen state only: nothing here is saved.</summary>
public partial class CampaignHost
{
    /// <summary>Months from January 1836 to January 1936 (OBJ_END of the old game).</summary>
    private const int LastMonth = 1200;

    private string _ending = "";  // "", "end" or "fall"
    private string _failedText = "";
    private bool _failed;  // a month stopped halfway: the state must not be played on or saved
    private bool _breakNextMonth;

    private bool Stopped => _failed || _ending.Length > 0;

    // Call only while no month is running.
    private void CheckEnding()
    {
        var player = _state.Player;
        if (player is not null && _state.Nations[player] is JsObject country && !Js.Truthy(country.Get("alive")))
            _ending = "fall";
        else
            _ending = player is not null && _state.T >= LastMonth ? "end" : "";
        if (Stopped) ClockStop();
    }

    // A new or loaded campaign has replaced the state.
    private void ResetEnding()
    {
        _failed = false;
        _failedText = "";
        _breakNextMonth = false;
        _clock.Pause();
        _resumeAfterCard = false;
        CheckEnding();
    }

    private void FailMonth(Exception error)
    {
        _failed = true;
        _failedText = BuildFailedText(error);
        ClockStop();
        GD.PushError("Month failed: " + error);
        _finished = ClockResult(false, false, "");
        _finished["failed"] = true;
    }

    /// <summary>The text the error page's Copy button hands over. Nothing is saved or sent.</summary>
    public string FailedText() => _failedText;

    private string BuildFailedText(Exception error)
    {
        var version = ProjectSettings.GetSetting("application/config/version", "").AsString();
        var lines = new System.Collections.Generic.List<string>
        {
            "Version " + version,
            "Nation " + (_state.Player ?? ""),
            "Date " + Helpers.DateStr(_state.T),
        };
        var seed = _state.G.Get("seed");
        if (seed is not (null or JsUndefined)) lines.Add("Seed " + Js.Str(seed));
        var detail = error.ToString();
        if (detail.Length > 4000) detail = detail.Substring(0, 4000);
        lines.Add(detail);
        return string.Join("\n", lines);
    }

    private Dictionary Refusal(string key) => new() { ["ok"] = false, ["why"] = Tr(key) };

    /// <summary>Test builds only: puts the running campaign where an ending or an error can be seen.</summary>
    public void DebugEnding(string what)
    {
        if (!OS.IsDebugBuild()) return;
        Settle();
        if (what == "last_month") _state.G["t"] = LastMonth - 1.0;
        else if (what == "fall" && _state.Player is { } player) ((JsObject)_state.Nations[player]!)["alive"] = false;
        else if (what == "break") _breakNextMonth = true;
        if (what == "fall") CheckEnding();
    }
}
