# Memory check: seed-7 C# run (B514, ticket #1819)

Summary: 2 measured runs (600 and 1200 months), 0 code findings.

Measured on 22 Dec 2026 on the Windows box, from commit e87383a (base `main`; this PR only adds this file).
Build first: `dotnet build sim/LongCentury.Dump/LongCentury.Dump.csproj -c Release`.
Month-0 input: `tools/state_dump.mjs` seed 7, player SWI, `--start` (973,889 bytes; month 1 hash
`86ed63d0a21d58729f0c15c00fd0ef3693b582bbf364a3cf51148c1bcb92cc7c`).
The command from `sim/LongCentury.Dump/Program.cs` was run on the built Release dll:

```text
dotnet sim/LongCentury.Dump/bin/Release/net9.0/LongCentury.Dump.dll --from <month-0000.json> --months 600 --out <dir>
dotnet sim/LongCentury.Dump/bin/Release/net9.0/LongCentury.Dump.dll --from <month-0000.json> --months 1200 --out <dir>
```

| Run | File | Line | Elapsed (s) | Peak working set (bytes) | Peak working set (MiB) |
|---|---|---:|---:|---:|---:|
| 600 months (601 files) | sim/LongCentury.Dump/Program.cs | 75 | 374.892 | 143847424 | 137.18 |
| 1200 months (1201 files) | sim/LongCentury.Dump/Program.cs | 75 | 813.105 | 162476032 | 154.95 |

`/usr/bin/time -v` is not available on Windows. The run was wrapped in PowerShell with a Stopwatch and
Process.PeakWorkingSet64 sampled every 100 ms plus a final read. Peak working set is the process RSS peak
(comparable to `Maximum resident set size`). Build time is excluded; runtime startup and writing the
601 / 1201 JSON files are included. Output folders were temporary and are not in the repository.

```text
months=600 exit=0 elapsed_s=374.892 peak_working_set_bytes=143847424 peak_working_set_mib=137.18
stdout: cs dump: 601 files to month 600 in <dir>
months=1200 exit=0 elapsed_s=813.105 peak_working_set_bytes=162476032 peak_working_set_mib=154.95
stdout: cs dump: 1201 files to month 1200 in <dir>
```

## Not checked and why

- JS memory and the Node month-0 dump were not measured: the ticket is the seed-7 C# run; only the
  month-0 input file was made once and reused.
- Disk size of the dumped JSON and page-cache effects were not measured: the run writes every month file
  and the box was shared with other jobs, so elapsed times are not a quiet-box benchmark.
- No Linux `/usr/bin/time -v` run: this box is Windows. The 100 ms sampling could miss a shorter spike,
  so the peak is a lower bound on the true instantaneous peak.
- No state/hash change: output went to a temporary folder and no repository code or data changed; seed 7
  hash not run for this docs-only ticket.
