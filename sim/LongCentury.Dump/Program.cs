// GD8 (#741): the C# side of the lockstep parity diff (tools/parity.py). Writes the same files as tools/state_dump.mjs:
// DIR/month-NNNN.json (canonical core text, docs/PARITY.md) and DIR/hashes.txt in sha256sum format.
// Usage: dotnet run --project sim/LongCentury.Dump -- (--from <month-0000.json> | --seed N) --months N --out DIR [--full]
//        dotnet run --project sim/LongCentury.Dump -- --step-from JSDIR --out DIR      (GD9a #773)
// --seed starts from C# State.NewGame(seed) (player SWI) instead of a JS month-0 dump (JR3 #1636).
// --full writes the full state (State.FullText) instead of the core text. --step-from reads JSDIR/step.json and
// step-before.json from `state_dump.mjs --step`, runs the C# port of that one function (Steps.Ported) and writes
// DIR/step-after.json; exit code 3 if the function is not ported yet.
// Each month runs Turn.Month, which ports nothing yet, so today the dumps after month 0 differ from the JS ones.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using LongCentury.Sim;

string? from = null, outDir = null, stepFrom = null;
int? seed = null;
var months = 0;
var full = false;
for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--from": from = args[++i]; break;
        case "--seed": seed = int.Parse(args[++i], CultureInfo.InvariantCulture); break;
        case "--out": outDir = args[++i]; break;
        case "--full": full = true; break;
        case "--step-from": stepFrom = args[++i]; break;
        case "--months": months = int.Parse(args[++i], CultureInfo.InvariantCulture); break;
        default: Console.Error.WriteLine("Unknown option: " + args[i]); return 2;
    }
}
Turn.Register();
Money.Register();
Freight.Register();
Investment.Register();
Economy.Register();
LandRevenue.Register();
Bonuses.Register();
Calibration.Register();
EconCore.Register();
if (stepFrom != null && outDir != null)
{
    var step = (JsObject)Canon.Parse(File.ReadAllText(Path.Combine(stepFrom, "step.json")))!;
    var name = (string)step["name"]!;
    if (!Steps.Ported.TryGetValue(name, out var run))
    {
        Console.WriteLine($"step {name} is not ported yet");
        return 3;
    }
    var before = State.FromCore(File.ReadAllText(Path.Combine(stepFrom, "step-before.json")));
    run(before, (List<object?>)step["args"]!);
    Directory.CreateDirectory(outDir);
    File.WriteAllBytes(Path.Combine(outDir, "step-after.json"), Canon.Utf8(before.FullText()));
    Console.WriteLine($"cs step {name} at month {step["month"]}: step-after.json in {outDir}");
    return 0;
}
if ((from == null && seed == null) || outDir == null || months < 0)
{
    Console.Error.WriteLine("Usage: (--from <month-0000.json> | --seed N) --months N --out DIR");
    return 2;
}
if (from != null && seed != null)
{
    Console.Error.WriteLine("Use either --from or --seed, not both.");
    return 2;
}

Directory.CreateDirectory(outDir);
var state = from != null ? State.FromCore(File.ReadAllText(from)) : State.NewGame(seed!.Value);
var lines = new List<string>();
void Dump(int month)
{
    var name = $"month-{month:D4}.json";
    var text = full ? state.FullText() : state.CoreText();
    File.WriteAllBytes(Path.Combine(outDir, name), Canon.Utf8(text));
    lines.Add($"{Canon.Sha256(text)}  {name}");
}

var start = state.T;
Dump(start);
for (var m = 1; m <= months; m++)
{
    // The JS harness clears a pending card before advanceCampaign, which itself refuses one (state_dump.mjs lines 86, 153).
    if (Js.Truthy(state.G.Get("card"))) Events.CardDefault(state);
    if (!Turn.AdvanceCampaign(state)) Turn.Month(state);
    Dump(start + m);
}
File.WriteAllText(Path.Combine(outDir, "hashes.txt"), string.Join("\n", lines) + "\n");
Console.WriteLine($"cs dump: {lines.Count} files to month {start + months} in {outDir}");
return 0;
