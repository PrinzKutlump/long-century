#nullable enable
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class SaveDifficultyTests
{
    private static State NewState(string? difficulty = null)
    {
        var state = new State(new JsObject
        {
            ["t"] = 0.0,
            ["seed"] = 7.0,
            ["player"] = null,
            ["prov"] = new JsObject(),
            ["c"] = new JsObject(),
        });
        if (difficulty is not null) Difficulty.Set(state, difficulty);
        return state;
    }

    [Fact]
    public void HardSurvivesSaveAndLoad()
    {
        var state = NewState("hard");
        var bytes = Save.Serialize(state, "slot1");
        var loaded = Save.Deserialize(bytes).State;
        Assert.Equal("hard", Difficulty.Get(loaded));
        Assert.Equal(AiEvaluateSettings.Long, AiEvaluateSettings.Horizon(loaded));
    }

    [Fact]
    public void UnsetSaveLoadsAsNormal()
    {
        var state = NewState();
        var bytes = Save.Serialize(state, "slot1");
        var loaded = Save.Deserialize(bytes).State;
        Assert.Equal("normal", Difficulty.Get(loaded));
        Assert.Equal(AiEvaluateSettings.Medium, AiEvaluateSettings.Horizon(loaded));
    }

    [Fact]
    public void EasySurvivesSaveAndLoad()
    {
        var state = NewState("easy");
        var bytes = Save.Serialize(state, "slot1");
        var loaded = Save.Deserialize(bytes).State;
        Assert.Equal("easy", Difficulty.Get(loaded));
        Assert.Equal(AiEvaluateSettings.Short, AiEvaluateSettings.Horizon(loaded));
    }
}
