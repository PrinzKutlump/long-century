# Godot architecture

The game is built in Godot (`godot/VERSION`) for Android. The migration from the JavaScript game is finished; the old
plan is in git history.

- `sim/LongCentury.Sim/` is the C# rules library. It has no Godot dependency and is tested with `dotnet test`.
- `godot/` holds screens and map in GDScript. Screens read one `CampaignView` snapshot and send orders only through
  `ExecCommand`.
- `data/` is shared game data. `data/export/` is still generated from the old JavaScript code (never edit by hand);
  moving it off that code is in [PLAN_JS_RETIREMENT.md](PLAN_JS_RETIREMENT.md).
- Map: a province-ID shader (id = R + G*256, sea 0), owner colour by integer, a tap picker decoded once.
- Android only for 1.0; landscape; offline first.
- Speed: a month in C# within 2.0 times the old game on the same computer; the phone is the real test.
- Parity tooling with the old game: [PARITY.md](PARITY.md). The two differ by design after month 522.
