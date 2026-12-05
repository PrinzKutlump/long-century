// GD8 (#741): the C# side of the lockstep parity diff (tools/parity.py). Writes the same files as tools/state_dump.mjs:
// DIR/month-NNNN.json (canonical core text, docs/PARITY.md) and DIR/hashes.txt in sha256sum format.
// Usage: dotnet run --project sim/LongCentury.Dump -- --from <month-0000.json> --months N --out DIR
// The C# world starts from the JS month-0 dump: newGame is not ported yet (it is spread over the modules of GD9-GD17).
// Each month runs Turn.Month, which ports nothing yet, so today the dumps after month 0 differ from the JS ones.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using LongCentury.Sim;

string? from = null, outDir = null;
var months = 0;
for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--from": from = args[++i]; break;
        case "--out": outDir = args[++i]; break;
        case "--months": months = int.Parse(args[++i], CultureInfo.InvariantCulture); break;
        default: Console.Error.WriteLine("Unknown option: " + args[i]); return 2;
    }
}
if (from == null || outDir == null || months < 0)
{
    Console.Error.WriteLine("Usage: --from <month-0000.json> --months N --out DIR");
    return 2;
}

Directory.CreateDirectory(outDir);
var state = State.FromCore(File.ReadAllText(from));
var lines = new List<string>();
void Dump(int month)
{
    var name = $"month-{month:D4}.json";
    var text = state.CoreText();
    File.WriteAllBytes(Path.Combine(outDir, name), Canon.Utf8(text));
    lines.Add($"{Canon.Sha256(text)}  {name}");
}

var start = state.T;
Dump(start);
for (var m = 1; m <= months; m++)
{
    Turn.Month(state);
    // Named after the month it stands for, not G.t: until monthTick is ported, G.t does not advance.
    Dump(start + m);
}
File.WriteAllText(Path.Combine(outDir, "hashes.txt"), string.Join("\n", lines) + "\n");
Console.WriteLine($"cs dump: {lines.Count} files to month {start + months} in {outDir}");
return 0;
