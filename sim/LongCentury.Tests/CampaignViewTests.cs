#nullable enable
using System;
using System.Diagnostics;
using System.IO;
using LongCentury.Sim;
using Xunit;
using Xunit.Abstractions;

namespace LongCentury.Tests;

public sealed class CampaignViewTests(ITestOutputHelper output)
{
    [Fact]
    public void ViewCapturesTheCurrentStateAndDoesNotChangeWithIt()
    {
        var state = State.FromCore("""
            {"t":1200,"player":"AAA","prov":{},"c":{"AAA":{"tag":"AAA","n":"Test country","tr":12.5}},
             "card":{"title":"A decree","t":1200}}
            """);
        var original = CampaignView.FromState(state);
        Assert.Equal(new CampaignView(1200, "AAA", "Test country", 12.5,
            new CampaignView.DecisionSummary("A decree", 1200)), original);

        state.G["t"] = 1201.0;
        Assert.IsType<JsObject>(state.Nations["AAA"])["tr"] = 25.0;
        state.G["card"] = null;
        Assert.Equal(new CampaignView(1201, "AAA", "Test country", 25, null), CampaignView.FromState(state));
        Assert.Equal(12.5, original!.Treasury);
        Assert.Equal("A decree", original.Decision!.Title);
    }

    [Fact]
    public void NoPlayerHasNoView()
    {
        Assert.Null(CampaignView.FromState(State.FromCore("""{"t":0,"player":null,"prov":{},"c":{}}""")));
    }

    [Fact]
    public void SeedSevenViewAndAdvanceAt1936()
    {
        var snapshotPath = Environment.GetEnvironmentVariable("LC_CAMPAIGN_1936");
        // The dedicated CI timing job supplies the full Node 22 checkpoint.
        if (snapshotPath is null) return;

        const int month = 1200;
        const int samples = 12;
        const double budgetMs = 130;
        var checkpoint = File.ReadAllText(snapshotPath);
        var state = State.FromCore(checkpoint);
        var fixturePath = Path.Join(Data.FindExportDir(AppContext.BaseDirectory), "..", "..",
            "godot", "tests", "fixtures", "campaign_view_seed7.json");
        var fixture = Assert.IsType<JsObject>(Canon.Parse(File.ReadAllText(fixturePath)));
        Assert.Equal((double)month, fixture["month"]);
        Assert.Equal(new CampaignView(month, Js.Str(fixture["country"]),
            Js.Str(fixture["name"]), Js.Num(fixture["treasury"]), null), CampaignView.FromState(state));
        Assert.Null(fixture["decision"]);

        for (var sample = 0; sample < 3; sample++)
            AdvanceAndMeasure(state);

        var campaign = State.FromCore(checkpoint);
        double totalMs = 0;
        for (var sample = 0; sample < samples; sample++)
            totalMs += AdvanceAndMeasure(campaign);

        var meanMs = totalMs / samples;
        output.WriteLine($"1936 campaign advance and view: {meanMs:F2} ms/month ({samples} samples)");
        Assert.True(meanMs <= budgetMs, $"1936 campaign advance and view took {meanMs:F2} ms/month (budget {budgetMs:F0} ms).");
    }

    private static double AdvanceAndMeasure(State campaign)
    {
        if (Js.Truthy(campaign.G.Get("card"))) Events.CardDefault(campaign);
        var month = campaign.T;
        var start = Stopwatch.GetTimestamp();
        var result = Turn.AdvanceCampaign(campaign, month, headless: false);
        var view = CampaignView.FromState(campaign);
        var elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        Assert.NotNull(result);
        Assert.Equal(month + 1, view!.Month);
        return elapsed;
    }
}
