#nullable enable
using System;
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>OC-T08 (B477): adjacency invariants on the loaded map.</summary>
public sealed class WorldTests
{
    [Fact]
    public void AdjIsSymmetric()
    {
        var map = World.Map;
        foreach (var (from, neighbours) in map.Adj)
        {
            foreach (var to in neighbours)
            {
                Assert.True(
                    map.Adj.TryGetValue(to, out var back) && back.Contains(from),
                    $"Adj[{from}] lists {to}, but Adj[{to}] does not list {from}");
            }
        }
    }

    [Fact]
    public void OrderHasNoDuplicates()
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in World.Map.Order)
            Assert.True(seen.Add(id), $"duplicate province in Order: {id}");
    }

    [Fact]
    public void EveryAdjKeyIsInOrder()
    {
        var map = World.Map;
        var order = new HashSet<string>(map.Order, StringComparer.Ordinal);
        foreach (var id in map.Adj.Keys)
            Assert.True(order.Contains(id), $"Adj key {id} is missing from Order");
    }
}
