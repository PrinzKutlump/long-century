# C# compiler warning count, 21 Dec 2026 (AUDIT-WARN, ticket #1817, ledger B514)

## Commands and summary counts

`dotnet build sim/LongCentury.Sim/LongCentury.Sim.csproj --no-incremental` (SDK 9.0.321, Debug net9.0, Windows):

```text
Build succeeded.
    1 Warning(s)
    0 Error(s)
```

`dotnet build sim/LongCentury.Tests/LongCentury.Tests.csproj --no-incremental` (SDK 9.0.321, Debug net9.0, Windows):

```text
Build succeeded.
    3 Warning(s)
    0 Error(s)
```

- Sim build: 1 warning (1 unique site).
- Tests build: 3 warnings (2 unique sites in TurnTests.cs plus the Sim warning re-emitted while its
  dependency builds).
- Unique warning sites in the two projects: 3.
- By code: CA2255 1 site (reported by both builds), CS8600 1 site, CS8602 1 site.
- By file: `sim/LongCentury.Sim/ModernWest.cs` 1 site, `sim/LongCentury.Tests/TurnTests.cs` 2 sites.

## Warning items

| Code | File | Line | One-line message | Builds reporting it |
|---|---|---|---|---|
| CA2255 | sim/LongCentury.Sim/ModernWest.cs | 10 | The 'ModuleInitializer' attribute is only intended to be used in application code or advanced source generator scenarios | Sim, Tests |
| CS8600 | sim/LongCentury.Tests/TurnTests.cs | 131 | Converting null literal or possible null value to non-nullable type. | Tests |
| CS8602 | sim/LongCentury.Tests/TurnTests.cs | 131 | Dereference of a possibly null reference. | Tests |

All three items are compiler/analyzer warnings from the two builds above; no code was changed.

## Not checked

- Release configuration, other target frameworks and the .NET 10 SDK are not checked because this ticket names only
  the two Debug net9.0 project builds above.
- CI build warnings and the Godot/GDScript or JS build output are not checked; this ticket counts only the C# port
  build output from the two commands.
- Warnings hidden by analyzer configuration or produced only by IDE/design-time builds are not counted.
- Raw MSBuild binary logs and the URL inside CA2255's message are not included; the table keeps one line per warning.
