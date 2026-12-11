#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class DiplomacyTreatiesTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Fact]
    public void GuaranteesInfluenceAndTreatiesMatchFrozenReference()
    {
        var fixture = (JsObject)Canon.Parse(File.ReadAllText(Path.Combine(Here(), "diplomacy-treaties-fixture.json")))!;
        var state = State.FromCore(Canon.Write(fixture["before"]));
        var a = Helpers.C(state, "AAA")!;
        var b = Helpers.C(state, "BBB")!;
        foreach (var value in (List<object?>)fixture["checkpoints"]!)
        {
            var step = (JsObject)value!;
            var expected = State.FromCore(Canon.Write(step["state"]));
            state.G["t"] = expected.G["t"];
            var name = Js.Str(step.Get("name"));
            object? result;
            switch (name)
            {
                case "guarantee preview": result = Diplomacy.GuaranteeAsk(state, a, "BBB"); break;
                case "guarantee": result = Diplomacy.Guarantee(state, a, "BBB"); break;
                case "facts": result = Diplomacy.Facts(state, a, "BBB"); break;
                case "withdraw": Diplomacy.RevokeGuarantee(state, a, "BBB"); result = null; break;
                case "improve": result = Diplomacy.Improve(state, a, "BBB"); break;
                case "influence preview": result = Diplomacy.InfluenceAsk(state, a, "BBB"); break;
                case "influence": result = Diplomacy.Influence(state, a, "BBB"); break;
                case "fiscal compact":
                    b["overlord"] = "AAA";
                    result = Diplomacy.ProposeSubjectAgreement(state, b, a, "fiscal");
                    break;
                case "failed release":
                case "release": result = Diplomacy.ProposeSubjectAgreement(state, b, a, "release"); break;
                case "transit": result = Diplomacy.ProposeCommercialTransit(state, a, b, "grain"); break;
                case "early renewal":
                case "renew": result = Diplomacy.ProposeCommercialTransit(state, a, b, "grain", renew: true); break;
                default: throw new InvalidOperationException(name);
            }
            Assert.Equal(Canon.Write(step["result"]), Canon.Write(result));
            Assert.Equal(expected.FullText(), state.FullText());
        }
    }
}
