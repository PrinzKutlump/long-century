#nullable enable
using System.Collections.Generic;

namespace LongCentury.Sim;

/// <summary>NG2 (B261): the new-game relations, alliances and Mexico-Texas war from src/state.js:132-136.</summary>
public static class NewGameStart
{
    /// <summary>newGame's historical relations table; each pair is written both ways.</summary>
    private static readonly (string A, string B, double Value)[] Hist =
    {
        ("GBR", "FRA", 30), ("GBR", "AUS", 20), ("GBR", "PRU", 20), ("GBR", "POR", 80),
        ("GBR", "RUS", -30), ("GBR", "USA", 10),
        ("FRA", "GBR", 30), ("FRA", "SPA", 30), ("FRA", "BEL", 50), ("FRA", "RUS", -10), ("FRA", "PRU", -20),
        ("RUS", "PRU", 60), ("RUS", "AUS", 50), ("RUS", "OTT", -80), ("RUS", "GBR", -30), ("RUS", "PER", -40),
        ("AUS", "PRU", 30), ("AUS", "RUS", 50), ("AUS", "SAR", -40), ("AUS", "PAP", 60), ("AUS", "SIC", 50),
        ("AUS", "TUS", 60),
        ("PRU", "RUS", 60), ("PRU", "AUS", 30), ("PRU", "HAN", 20), ("PRU", "SAX", 20), ("PRU", "BAV", 20),
        ("PRU", "WUR", 20), ("PRU", "DEN", -20),
        ("OTT", "RUS", -80), ("OTT", "EGY", -90), ("OTT", "GRE", -60), ("OTT", "PER", -30), ("OTT", "GBR", 20),
        ("EGY", "OTT", -90),
        ("USA", "MEX", -60), ("USA", "GBR", 10), ("USA", "TEX", 50),
        ("MEX", "TEX", -150), ("MEX", "USA", -60),
        ("PER", "RUS", -40), ("PER", "AFG", -30),
        ("CHI", "GBR", -20), ("CHI", "JAP", -10),
        ("BRA", "ARG", -30), ("BRA", "URU", -20),
        ("ARG", "BRA", -30), ("ARG", "URU", -20),
    };

    private static readonly (string A, string B)[] Allies =
    {
        ("AUS", "RUS"), ("AUS", "PRU"), ("RUS", "PRU"), ("GBR", "POR"),
        ("AUS", "SIC"), ("AUS", "TUS"), ("AUS", "PAP"),
    };

    /// <summary>The starting relations, alliances and Mexico-Texas war, in newGame's order.</summary>
    public static void Start(State state)
    {
        StartingRelations(state);
        StartingAlliances(state);
        MexicoTexasWar(state);
    }

    /// <summary>newGame src/state.js:129 and :132-134: every pair starts at 0, then the historical values.</summary>
    public static void StartingRelations(State state)
    {
        var nations = state.Nations;
        foreach (var a in nations.Keys)
        {
            if (Helpers.C(state, a) is not { } country) continue;
            if (country.Get("rel") is not JsObject relations) country["rel"] = relations = new JsObject();
            foreach (var b in nations.Keys)
                if (b != a) relations[b] = 0.0;
        }

        foreach (var (a, b, value) in Hist)
        {
            if (Helpers.C(state, a) is not { } left || Helpers.C(state, b) is not { } right) continue;
            ((JsObject)left["rel"]!)[b] = value;
            ((JsObject)right["rel"]!)[a] = value;
        }
    }

    /// <summary>newGame src/state.js:135: the seven starting alliances, written both ways.</summary>
    public static void StartingAlliances(State state)
    {
        foreach (var (a, b) in Allies)
        {
            if (Helpers.C(state, a) is not { } left || Helpers.C(state, b) is not { } right) continue;
            ((List<object?>)left["ally"]!).Add(b);
            ((List<object?>)right["ally"]!).Add(a);
        }
    }

    /// <summary>newGame src/state.js:136: the Mexico-Texas war, with its id on both war lists.</summary>
    public static void MexicoTexasWar(State state)
    {
        ((List<object?>)state.G["wars"]!).Add(new JsObject
        {
            ["id"] = "w1", ["att"] = new List<object?> { "MEX" }, ["def"] = new List<object?> { "TEX" },
            ["goal"] = new JsObject { ["k"] = "conquer", ["tag"] = "TEX", ["prov"] = "TEX" },
            ["ws"] = 0.0, ["start"] = 0.0,
        });
        ((List<object?>)Helpers.C(state, "MEX")!["war"]!).Add("w1");
        ((List<object?>)Helpers.C(state, "TEX")!["war"]!).Add("w1");
    }
}
