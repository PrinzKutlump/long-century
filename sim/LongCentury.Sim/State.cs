#nullable enable
using System;
using System.Collections.Generic;

namespace LongCentury.Sim;

/// <summary>
/// The game state: the JS global <c>G</c> (src/state.js) as an ordered JS-style object, plus the id counter <c>UID</c>.
/// Port first: keys, key order and values are exactly the JS ones, so <see cref="CoreText"/> can be compared byte for
/// byte with tools/state_dump.mjs (docs/PARITY.md).
/// </summary>
public sealed class State
{
    public const int ModelRev = 5;          // MODEL_REV
    public const int SaveSchema = 3;        // SAVE_SCHEMA
    public const string SaveRuleset = "classic";

    /// <summary>SAVE_SKIP in src/state.js: caches and derived fields that are never saved.</summary>
    public static readonly HashSet<string> SaveSkip = new(StringComparer.Ordinal)
    {
        "grainFreight", "plist", "_n", "_craUn", "_a", "_gross", "_art", "_im", "_inc",
        "_ari", "_cap", "_gdp", "_govPay", "_works", "_mint", "_sfIn", "_sfOut",
        "employerAccount", "_causes", "_bqDoneMonth", "_playerState",
    };

    /// <summary>SAVE_OWN_ONLY: saved only on objects whose owner <c>o</c> is the player.</summary>
    public static readonly HashSet<string> SaveOwnOnly = new(StringComparer.Ordinal) { "localMarket", "landUse" };

    public JsObject G { get; }

    /// <summary>UID, the next army or fleet id (saved as <c>nextArmyId</c>).</summary>
    public double Uid { get; set; } = 1;

    /// <summary>G.plist: the provinces in world order (a cache, not saved).</summary>
    public List<JsObject> PList { get; } = new();

    /// <summary>Provinces grouped by owner tag (Helpers.ProvsOf); null until built, reset by RebuildPList.</summary>
    internal Dictionary<string, List<JsObject>>? OwnerCache;
    internal int OwnerCacheVersion = -1;

    public State(JsObject g)
    {
        G = g;
        RebuildPList();
    }

    public JsObject Prov => (JsObject)G["prov"]!;
    public JsObject Nations => (JsObject)G["c"]!;
    public int T => (int)(double)G["t"]!;
    public string? Player => G["player"] as string;

    /// <summary>
    /// G.plist in the order of G.prov's keys. newGame and unpack build both in WORLD.provs order, and province ids are
    /// not index-like, so the two orders agree (checked against the month-0 dump in ParityTests).
    /// </summary>
    public void RebuildPList()
    {
        PList.Clear();
        OwnerCache = null;
        if (G["prov"] is JsObject prov)
            foreach (var (_, p) in prov)
            {
                PList.Add((JsObject)p!);
                ((JsObject)p!).IsProvince = true;
            }
    }

    /// <summary>Reads a core or full dump (month-NNNN.json, step-*.json): G plus the trailing nextArmyId, saveSchema and ruleset.</summary>
    public static State FromCore(string coreText)
    {
        var root = Canon.Parse(coreText) as JsObject ?? throw new FormatException("core dump is not an object");
        var uid = root["nextArmyId"] is double id ? id : 1;
        root.Remove("nextArmyId");
        root.Remove("saveSchema");
        root.Remove("ruleset");
        return new State(root) { Uid = uid };
    }

    /// <summary>
    /// newGame(player,seed) (NG3, B261): builds the month-0 state in C# from the exported world data.
    /// <see cref="FromCore"/> stays for the parity tests that start from a JS dump.
    /// </summary>
    public static State NewGame(int seed) => NewGame(seed, War.Ids.Swi);
    public static State NewGame(int seed, string? player) => NewGameBuild.NewGame(seed, player);

    /// <summary>
    /// The canonical core text of docs/PARITY.md: saveJSON() without modelRev, every "ext" key dropped. Same bytes as
    /// tools/state_dump.mjs for the same state.
    /// </summary>
    public string CoreText()
    {
        var save = new JsObject();
        foreach (var (key, value) in G) save[key] = value;
        save["nextArmyId"] = Uid;
        save["saveSchema"] = (double)SaveSchema;
        save["ruleset"] = SaveRuleset;
        return Canon.Write(save, SkipKey);
    }

    /// <summary>
    /// The full state of a step dump (tools/state_dump.mjs --step): the save fields plus the caches in SAVE_SKIP and every
    /// "ext", with only plist left out (it repeats G.prov and is rebuilt). Same layout as <see cref="CoreText"/>.
    /// </summary>
    public string FullText()
    {
        var save = new JsObject();
        foreach (var (key, value) in G) save[key] = value;
        save["nextArmyId"] = Uid;
        save["saveSchema"] = (double)SaveSchema;
        save["ruleset"] = SaveRuleset;
        return Canon.Write(save, static (_, key) => key == "plist");
    }

    private bool SkipKey(JsObject holder, string key)
    {
        if (key == "ext" || SaveSkip.Contains(key)) return true;
        if (!SaveOwnOnly.Contains(key)) return false;
        // JS: this.o !== G.player (strict; a missing o is undefined and never equals the player, even null).
        if (!holder.TryGetValue("o", out var owner)) return true;
        return !Equals(owner, G["player"]);
    }
}
