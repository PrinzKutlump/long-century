# Spec: unrest movements, civil war threshold and the ideology test (POL4a #1488, POL4b #1489, POL5 #1490)

Status: PROPOSAL for owner approval, 21 Dec 2026. Ledger B434. It adds a new way for a nation to fall into civil war, so nothing is built until the owner approves the PR.
Owner decisions in force: rule 1 (same rules for every nation); game theory on major decisions (the player and the AI face the same threshold). No owner card covers civil war yet, so this is a proposal.

## Today (checked in `Politics.cs`)
- `Politics.Movements(state, country)` already groups pops with militancy `mil` of 5.5 or more into movements. Key `I:<ideology>` means "this group wants a different ideology in power"; key `N:<culture>` means "this culture wants its own nation". Strength = sum of `n x (mil - 5) / 5` (at most the number of people).
- `Politics.Uprisings` (every 3 months) turns the strongest movement into a small rebel army when strength is at least `max(80, nation pop x 0.004)`, with chance `0.08 + up to 0.3`. Army size is `strength / 120`, 1 to 40 units, in one province. There is no larger event: nothing like a real civil war exists except the scripted US card.

## What this adds
A civil war is a bigger version of an uprising, triggered by size, not by dice.
- Rule: every 3 months, right after `Uprisings`, take the strongest movement of the nation. If its aim is not `reform` and `Strength / stat.pop >= 0.15` and the nation has no civil war now and the last one started 60 or more months ago, a civil war starts.
- Start: rebel armies (owner `Reb`, field `reb = {key, vs}` as in uprisings) appear in the movement's 3 biggest provinces (fewer if it has fewer). Total units = `clamp(round(Strength / 60), 4, 60)`, split evenly (remainder to the biggest province), 80% infantry and 20% cavalry as in `Uprisings`. `country.cw = {key, t}` is stored; a news line "Civil war in <nation>: <movement name>". No dice are rolled, so the random stream is unchanged by the check itself.
- End: when no rebel army with that `reb.key` against that nation is left, `country.cw` is cleared (the old `RebelWin` and war rules still decide who wins; this spec adds no new victory rule).
- Same for the player and the AI. Nothing refers to a nation tag.

## Movement table (data in `UnrestMovements.cs`, POL4a)
One row per ideology id in `IK` (7), plus one nation row.
| key | aim | reason |
|---|---|---|
| `I:REA` | restore | wants the old order back |
| `I:CON` | reform | works inside the system |
| `I:LIB` | reform | wants reform, not revolution |
| `I:SOC` | overthrow | |
| `I:ANL` | overthrow | |
| `I:COM` | overthrow | |
| `I:FAS` | overthrow | |
| `N:<culture>` | secede | wants its own nation |
Aim `reform` never starts a civil war (it still causes ordinary uprisings). Aims `restore`, `overthrow` and `secede` can.
Constants in the same file (names fixed so tests can read them): `MilitancyFloor` 5.5, `UprisingFloor` 80, `UprisingShare` 0.004 (these three already exist in `Politics.cs`; the test pins that they match), `WarShare` 0.15, `CooldownMonths` 60, `StrengthPerUnit` 60, `MinUnits` 4, `MaxUnits` 60, `MaxProvinces` 3. Functions: `UnrestMovements.AimOf(string key)` (key `N:` anything gives `secede`), `UnrestMovements.Name(string key)`.

## Ticket plan
Test command: `dotnet test sim/LongCentury.Tests --filter "FullyQualifiedName~<Class>"`. `Politics.cs` (587 lines) is not edited.
| ticket | files | needs | seed 7 |
|---|---|---|---|
| POL4a #1488 | `sim/LongCentury.Sim/UnrestMovements.cs` (new), `sim/LongCentury.Tests/UnrestMovementsTests.cs` (new) | none | unchanged |
| POL4b #1489 | `sim/LongCentury.Sim/CivilWarCheck.cs` (new), `sim/LongCentury.Tests/CivilWarCheckTests.cs` (new), `sim/LongCentury.Sim/PoliticsMonth.cs` (one call after `Uprisings(state, country)` in the `state.T % 3 == 0` line) | POL4a | changes if any nation crosses the threshold in 1200 months |
| POL5 #1490 | `sim/LongCentury.Tests/IdeologyTests.cs` (new) | none | unchanged |
(The old "needs POL3c" is dropped: POL4 and POL5 do not use bills.)

### POL4a tests
Every id in `Tables.List("IK")` has a row and an aim; `AimOf("N:english")` is `secede`; the three existing constants match `Politics` by behaviour (a pop at `mil` 5.4 makes no movement, at 5.6 makes one); no nation tag in the file.
### POL4b tests
Use `State.FromCore` like `PoliticsTests.RevoltState`. Cases: (1) strength 14% of population: no civil war; 16%: starts, `cw` set, armies placed in at most 3 provinces, unit total as in the formula; (2) aim `reform` at 30%: no civil war; (3) cooldown: a second check 30 months later starts nothing; after 60 months it can; (4) `cw` cleared when the last rebel army is gone; (5) the check draws no random numbers (compare `state.Rng` before and after).
### POL5 test (IdeologyTests.cs)
Pins how a pop's ideology decides its movement, using public `Politics.Movements` on a hand-built state: a pop with `LIB` highest and `mil` 7 in a nation whose ideology is `CON` makes key `I:LIB` with strength `n x 0.4`; the same pop when the nation ideology is already `LIB` makes none; `REA` highest in a `dem` government makes none; an ideology whose start year (`IDEOS.y`) is after the current year is skipped for the next best; a pop of an unaccepted culture makes `N:<culture>` only if that culture has a dormant nation or a living nation. No production code changes.

## Owner choices (pros and cons)
- Threshold 15% of the people, for 60 months of cooldown. Pro: a civil war needs a real mass movement, so it is rare and readable. Con: some nations (a tiny rebel group) never get one; the number is one constant.
- Only `overthrow`, `restore` and `secede` movements can start one. Pro: reformers stay a political problem, not a war. Con: a liberal revolution like 1848 only appears as ordinary uprisings.
- No new victory rules. Pro: small and safe to build. Con: a civil war may just look like a very big uprising until a later ticket adds government changes.
