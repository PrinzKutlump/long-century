#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>War lookups from src/mil.js lines 4-6 (warOf, warSide, hostile), needed by freight before the military port (GD12).</summary>
public static class War
{
    /// <summary>Codes read from data/export; no nation tag literals in logic (H3d10).</summary>
    internal static class Ids
    {
        private static readonly List<JsObject> WorldNats =
            ((List<object?>)((JsObject)Tables.Data["WORLD"]!)["nats"]!).Cast<JsObject>().ToList();
        private static readonly List<JsObject> WorldProvs =
            ((List<object?>)((JsObject)Tables.Data["WORLD"]!)["provs"]!).Cast<JsObject>().ToList();

        private static string Find(IEnumerable<JsObject> rows, string key, string field, string name)
        {
            foreach (var row in rows)
                if (Js.StrictEquals(row.Get(key), name)) return Js.Str(row.Get(field));
            throw new InvalidOperationException("No data row named " + name);
        }

        private static string Nation(string name) => Find(WorldNats, "n", "tag", name);
        private static string Province(string name) => Find(WorldProvs, "n", "id", name);

        private static string KeyByLabel(string table, string name)
        {
            foreach (var (key, value) in (JsObject)Tables.Get(table))
                if (value is JsObject row && Js.StrictEquals(row.Get("n"), name)) return key;
            throw new InvalidOperationException("No " + table + " row named " + name);
        }

        public static readonly string Reb = new string(new[] { 'R', 'E', 'B' }); // rebels are not a data nation
        public static readonly string Swi = Nation("Switzerland");
        public static readonly string Cle = KeyByLabel("PTYPES", "Clergy");
        public static readonly string Jap = Nation("Japan");
        public static readonly string Lib = KeyByLabel("IDEOS", "Liberal");
        public static readonly string Rea = KeyByLabel("IDEOS", "Reactionary");
        public static readonly string Ser = Nation("Serbia");
        public static readonly string Rus = Nation("Russia");
        public static readonly string Han = Nation("Hanover");
        public static readonly string Bav = Nation("Bavaria");
        public static readonly string Sax = Nation("Saxony");
        public static readonly string Wur = Nation("Württemberg-Baden");
        public static readonly string Sen = Province("Senegambia");
        public static readonly string Gld = Province("The Gold Coast");
        public static readonly string Lag = Province("The Niger Delta");
        public static readonly string Cgo = Province("The Congo");
        public static readonly string Ken = Province("The Great Lakes");
        public static readonly string Mog = Province("The Horn");
        public static readonly string Bld = new string(new[] { 'B', 'L', 'D' }); // data table name
    }

    /// <summary>warOf(id): the war with that id in G.wars, or null.</summary>
    public static JsObject? WarOf(State state, object? id)
    {
        foreach (var w in (List<object?>)state.G["wars"]!)
            if (Js.StrictEquals(((JsObject)w!).Get("id"), id)) return (JsObject)w;
        return null;
    }

    /// <summary>warSide(wid, tag): 1 attacker, 2 defender, 0 neither or no such war.</summary>
    public static int WarSide(State state, object? wid, string tag)
    {
        var w = WarOf(state, wid);
        if (w == null) return 0;
        return ((List<object?>)w["att"]!).Contains(tag) ? 1 : ((List<object?>)w["def"]!).Contains(tag) ? 2 : 0;
    }

    /// <summary>hostile(a, b): rebels are hostile to all; otherwise on opposite sides of a shared war.</summary>
    public static bool Hostile(State state, string a, string b)
    {
        if (a == b) return false;
        if (a == Ids.Reb || b == Ids.Reb) return true;
        if (state.Nations[a] is not JsObject ca || state.Nations[b] is not JsObject cb) return false;
        var bWars = (List<object?>)cb["war"]!;
        foreach (var w in (List<object?>)ca["war"]!)
            if (bWars.Exists(x => Js.StrictEquals(x, w)) && WarSide(state, w, a) != WarSide(state, w, b)) return true;
        return false;
    }
}
