#nullable enable
using System.IO;
using System.IO.Compression;
using Godot;
using Godot.Collections;
using LongCentury.Sim;

/// <summary>Owns one campaign across title and game scene changes.</summary>
public partial class CampaignHost : Node
{
    private CommandBridge _campaign = null!;

    public override void _Ready()
    {
        // Frozen JS month zero, seed 7. Regenerate with tools/state_dump.mjs 7 0 --start and gzip -n.
        using var resource = typeof(CampaignHost).Assembly.GetManifestResourceStream("Campaign1836")
            ?? throw new FileNotFoundException("The January 1836 campaign was not embedded.");
        using var archive = new GZipStream(resource, CompressionMode.Decompress);
        using var reader = new StreamReader(archive);
        _campaign = CommandBridge.FromCore(reader.ReadToEnd());
        GetTree().NodeAdded += AttachScreen;
    }

    public override void _ExitTree() => GetTree().NodeAdded -= AttachScreen;

    public Dictionary GetCampaignView() => AsDictionary(_campaign.View());

    private void AttachScreen(Node screen)
    {
        if (screen.GetParent() != GetTree().Root) return;

        if (screen.SceneFilePath == "res://ui/title.tscn" && OS.IsDebugBuild())
            screen.Call("configure", Callable.From<Dictionary, Dictionary>(ApplyTestCommand));

        if (screen.SceneFilePath == "res://ui/shell.tscn")
            screen.Connect(SignalName.Ready, Callable.From(() => screen.Call("set_campaign_view", GetCampaignView())),
                (uint)ConnectFlags.OneShot);
    }

    private Dictionary ApplyTestCommand(Dictionary order)
    {
        if (!OS.IsDebugBuild() || !order.TryGetValue("kind", out var kind) || kind.AsString() != "cheat")
            return new Dictionary { ["ok"] = false, ["cheat"] = 0 };

        var command = _campaign.Issue();
        command["kind"] = "cheat";
        command["testBuild"] = true;
        return AsDictionary(_campaign.Apply(command));
    }

    private static Dictionary AsDictionary(JsObject? data) => data is null
        ? new Dictionary()
        : Json.ParseString(Canon.Write(data)).AsGodotDictionary();
}
