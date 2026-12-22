#nullable enable
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace LongCentury.Sim;

/// <summary>
/// A JavaScript-style object: keys keep the order a JS object holds them (docs/PARITY.md, "Key order").
/// Keys that look like array indexes come first in rising numeric order; every other key stays in the order it was first
/// added. Deleting a key and adding it again moves it to the end, as in JS. Values are double, string, bool, null,
/// JsObject or List&lt;object?&gt; (a JS array).
/// </summary>
public sealed class JsObject : IEnumerable<KeyValuePair<string, object?>>
{
    private readonly Dictionary<string, object?> _values = new(8);
    private readonly List<string> _order = new(8);         // non-index keys, in insertion order
    private readonly SortedList<uint, string> _indexKeys = new();
    private int _removed;                                  // tombstones left in _order

    /// <summary>Set on province objects (State.PList): writes to their "o" key bump <see cref="ProvinceOwnerVersion"/>.</summary>
    internal bool IsProvince;

    /// <summary>Counts every change to a province's owner, so cached owner lists know when to rebuild.</summary>
    public static int ProvinceOwnerVersion;

    public int Count => _values.Count;

    public bool ContainsKey(string key) => _values.ContainsKey(key);

    public bool TryGetValue(string key, out object? value) => _values.TryGetValue(key, out value);

    /// <summary>JS property read: a missing key reads as null here (JS undefined).</summary>
    public object? this[string key]
    {
        get => _values.TryGetValue(key, out var value) ? value : null;
        set
        {
            if (IsProvince && key == "o") Interlocked.Increment(ref ProvinceOwnerVersion);
            ref var slot = ref CollectionsMarshal.GetValueRefOrAddDefault(_values, key, out var exists);
            if (!exists)
            {
                if (IsArrayIndex(key, out var index)) _indexKeys.Add(index, key);
                else _order.Add(key);
            }
            slot = value;
        }
    }

    /// <summary>JS property read that keeps undefined apart from null: a missing key gives <see cref="JsUndefined.Value"/>.</summary>
    public object? Get(string key) => _values.TryGetValue(key, out var value) ? value : JsUndefined.Value;

    public bool Remove(string key)
    {
        if (!_values.Remove(key)) return false;
        if (IsProvince && key == "o") Interlocked.Increment(ref ProvinceOwnerVersion);
        if (IsArrayIndex(key, out var index)) _indexKeys.Remove(index);
        else
        {
            _order[_order.IndexOf(key)] = null!;
            if (++_removed > 32 && _removed > _order.Count / 2) Compact();
        }
        return true;
    }

    public IEnumerable<string> Keys
    {
        get
        {
            foreach (var key in _indexKeys.Values) yield return key;
            foreach (var key in _order) if (key != null) yield return key;
        }
    }

    public IEnumerator<KeyValuePair<string, object?>> GetEnumerator()
    {
        foreach (var key in Keys) yield return new KeyValuePair<string, object?>(key, _values[key]);
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>ECMAScript array index: canonical decimal digits (no leading zero) below 2^32 - 1.</summary>
    public static bool IsArrayIndex(string key, out uint index)
    {
        index = 0;
        if (key.Length == 0 || key.Length > 10 || (key.Length > 1 && key[0] == '0')) return false;
        ulong n = 0;
        foreach (var ch in key)
        {
            if (ch < '0' || ch > '9') return false;
            n = n * 10 + (ulong)(ch - '0');
        }
        if (n >= uint.MaxValue) return false;
        index = (uint)n;
        return true;
    }

    private void Compact()
    {
        _order.RemoveAll(key => key == null);
        _removed = 0;
    }
}
