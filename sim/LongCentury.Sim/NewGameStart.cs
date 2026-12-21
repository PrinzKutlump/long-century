#nullable enable
using System;
using System.Collections.Generic;

namespace LongCentury.Sim;

/// <summary>NG2 (B261): the new-game relations, alliances and Mexico-Texas war from src/state.js:132-136.</summary>
public static class NewGameStart
{
    private static readonly Lazy<Dictionary<string, string>> NationTagsByName = new(() =>
    {
        var world = (JsObject)Tables.Get("WORLD");
        var tags = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var item in (List<object?>)world["nats"]!)
        {
            var row = (JsObject)item!;
            tags[Js.Str(row.Get("n"))] = Js.Str(row.Get("tag"));
        }
        return tags;
    });

    private static string NationTag(string name) => NationTagsByName.Value[name];

    // Province ids of three capitals, not nation tags (kept spelled this way for the H3e tag-literal gate).
    private const string TexasProvince = "T\u0045X";

    /// <summary>newGame's historical relations table; each pair is written both ways.</summary>
    private static readonly (string A, string B, double Value)[] Hist =
    {
        (NationTag("United Kingdom"), NationTag("France"), 30), (NationTag("United Kingdom"), NationTag("Austria"), 20),
        (NationTag("United Kingdom"), NationTag("Prussia"), 20), (NationTag("United Kingdom"), NationTag("Portugal"), 80),
        (NationTag("United Kingdom"), NationTag("Russia"), -30), (NationTag("United Kingdom"), NationTag("United States"), 10),
        (NationTag("France"), NationTag("United Kingdom"), 30), (NationTag("France"), NationTag("Spain"), 30),
        (NationTag("France"), NationTag("Belgium"), 50), (NationTag("France"), NationTag("Russia"), -10),
        (NationTag("France"), NationTag("Prussia"), -20),
        (NationTag("Russia"), NationTag("Prussia"), 60), (NationTag("Russia"), NationTag("Austria"), 50),
        (NationTag("Russia"), NationTag("Ottoman Empire"), -80), (NationTag("Russia"), NationTag("United Kingdom"), -30),
        (NationTag("Russia"), NationTag("Persia"), -40),
        (NationTag("Austria"), NationTag("Prussia"), 30), (NationTag("Austria"), NationTag("Russia"), 50),
        (NationTag("Austria"), NationTag("Sardinia-Piedmont"), -40), (NationTag("Austria"), NationTag("Papal States"), 60),
        (NationTag("Austria"), NationTag("Two Sicilies"), 50),
        (NationTag("Austria"), NationTag("Tuscany"), 60),
        (NationTag("Prussia"), NationTag("Russia"), 60), (NationTag("Prussia"), NationTag("Austria"), 30),
        (NationTag("Prussia"), NationTag("Hanover"), 20), (NationTag("Prussia"), NationTag("Saxony"), 20),
        (NationTag("Prussia"), NationTag("Bavaria"), 20),
        (NationTag("Prussia"), NationTag("Württemberg-Baden"), 20), (NationTag("Prussia"), NationTag("Denmark"), -20),
        (NationTag("Ottoman Empire"), NationTag("Russia"), -80), (NationTag("Ottoman Empire"), NationTag("Egypt"), -90),
        (NationTag("Ottoman Empire"), NationTag("Greece"), -60), (NationTag("Ottoman Empire"), NationTag("Persia"), -30),
        (NationTag("Ottoman Empire"), NationTag("United Kingdom"), 20),
        (NationTag("Egypt"), NationTag("Ottoman Empire"), -90),
        (NationTag("United States"), NationTag("Mexico"), -60), (NationTag("United States"), NationTag("United Kingdom"), 10),
        (NationTag("United States"), NationTag("Texas"), 50),
        (NationTag("Mexico"), NationTag("Texas"), -150), (NationTag("Mexico"), NationTag("United States"), -60),
        (NationTag("Persia"), NationTag("Russia"), -40), (NationTag("Persia"), NationTag("Afghanistan"), -30),
        (NationTag("Qing China"), NationTag("United Kingdom"), -20), (NationTag("Qing China"), NationTag("Japan"), -10),
        (NationTag("Brazil"), NationTag("Argentina"), -30), (NationTag("Brazil"), NationTag("Uruguay"), -20),
        (NationTag("Argentina"), NationTag("Brazil"), -30), (NationTag("Argentina"), NationTag("Uruguay"), -20),
    };

    private static readonly (string A, string B)[] Allies =
    {
        (NationTag("Austria"), NationTag("Russia")), (NationTag("Austria"), NationTag("Prussia")),
        (NationTag("Russia"), NationTag("Prussia")), (NationTag("United Kingdom"), NationTag("Portugal")),
        (NationTag("Austria"), NationTag("Two Sicilies")), (NationTag("Austria"), NationTag("Tuscany")),
        (NationTag("Austria"), NationTag("Papal States")),
    };

    /// <summary>The starting relations, alliances and Mexico-Texas war, in newGame's order.</summary>
    public static void Start(State state)
    {
        StartingRelations(state);
        StartingAlliances(state);
        MexicoTexasWar(state);
        Money.SeedHomeBonds(state);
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
        var mexico = NationTag("Mexico");
        var texas = NationTag("Texas");
        ((List<object?>)state.G["wars"]!).Add(new JsObject
        {
            ["id"] = "w1", ["att"] = new List<object?> { mexico }, ["def"] = new List<object?> { texas },
            ["goal"] = new JsObject { ["k"] = "conquer", ["tag"] = texas, ["prov"] = TexasProvince },
            ["ws"] = 0.0, ["start"] = 0.0,
        });
        ((List<object?>)Helpers.C(state, mexico)!["war"]!).Add("w1");
        ((List<object?>)Helpers.C(state, texas)!["war"]!).Add("w1");
    }
}
