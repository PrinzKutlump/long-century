#nullable enable
using System;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class UnrestMovementsTests
{
    private static State StateWithMil(string mil) => State.FromCore("""
        {"t":0,"seed":7,"player":"TST",
         "c":{"TST":{"tag":"TST","n":"Testland","gov":"const","ideo":"CON","cul":"test","acc":[],"war":[],
           "stat":{"pop":1000},"reforms":{"parties":0},"alive":true,"cap":"P","tariff":0.2}},
         "prov":{"P":{"id":"P","n":"Test Province","o":"TST","ctl":"TST","pop":1000,"un":0,"core":["TST"],"build":[],
           "pops":[{"t":"FAR","c":"test","n":1000,"mil":MIL,"id":{"LIB":1}}]}},
         "armies":[],"msgs":[],"price":{"grain":2},"ext":{},"nextArmyId":1,"saveSchema":3,"ruleset":"classic"}
        """.Replace("MIL", mil));

    [Fact]
    public void EveryIdeologyHasRowAimAndName()
    {
        foreach (var item in Tables.List("IK"))
        {
            var id = Js.Str(item);
            var row = UnrestMovements.Rows.SingleOrDefault(entry => entry.Key == "I:" + id);
            Assert.False(string.IsNullOrEmpty(row.Key));
            Assert.False(string.IsNullOrEmpty(row.Aim));
            Assert.Equal(row.Aim, UnrestMovements.AimOf("I:" + id));
            Assert.False(string.IsNullOrEmpty(UnrestMovements.Name("I:" + id)));
        }
        Assert.Equal("secede", UnrestMovements.AimOf("N:english"));
        Assert.Contains(UnrestMovements.Rows, row => row.Key == "N:<culture>" && row.Aim == "secede");
    }

    [Fact]
    public void SharedConstantsAndMilitancyFloorMatchPoliticsBehaviour()
    {
        Assert.Equal(5.5, UnrestMovements.MilitancyFloor);
        Assert.Equal(80.0, UnrestMovements.UprisingFloor);
        Assert.Equal(0.004, UnrestMovements.UprisingShare);
        Assert.Equal(0.15, UnrestMovements.WarShare);
        Assert.Equal(60, UnrestMovements.CooldownMonths);
        Assert.Equal(60.0, UnrestMovements.StrengthPerUnit);
        Assert.Equal(4, UnrestMovements.MinUnits);
        Assert.Equal(60, UnrestMovements.MaxUnits);
        Assert.Equal(3, UnrestMovements.MaxProvinces);

        var quiet = StateWithMil("5.4");
        Assert.Empty(Politics.Movements(quiet, Helpers.C(quiet, "TST")!));
        var angry = StateWithMil("5.6");
        var movement = Assert.Single(Politics.Movements(angry, Helpers.C(angry, "TST")!));
        Assert.Equal("I:LIB", movement.Key);
    }
}
