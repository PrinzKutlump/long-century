#nullable enable
using System;

namespace LongCentury.Sim;

/// <summary>AI3a (#1486, B375): the difficulty setting stored on State.G. The horizon numbers live in AiEvaluateSettings.</summary>
public static class Difficulty
{
    private const string Normal = "normal";

    public static readonly string[] Levels = ["easy", "normal", "hard"];

    /// <summary>Reads state.G.difficulty; missing or unknown means normal.</summary>
    public static string Get(State state)
    {
        var value = state.G.Get("difficulty");
        return value is string level && Array.IndexOf(Levels, level) >= 0 ? level : Normal;
    }

    /// <summary>Writes state.G.difficulty; an unknown level throws ArgumentException.</summary>
    public static void Set(State state, string level)
    {
        if (Array.IndexOf(Levels, level) < 0)
            throw new ArgumentException($"Unknown difficulty '{level}'.", nameof(level));
        state.G["difficulty"] = level;
    }
}
