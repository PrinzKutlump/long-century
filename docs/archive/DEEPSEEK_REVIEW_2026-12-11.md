# DeepSeek review and tailored brief (11 Dec 2026)

Planner review by Claude, for the owner. Ledger B150, ticket #924 (DeepSeek ramp). Owner direction: give all remaining port work to DeepSeek, with tailored instructions from this review. Codex is no longer assigned GD14 to GD17, GD19 to GD24, GD27 to GD29.

## What DeepSeek has delivered

| PR | Ticket | Size | Result |
|---|---|---|---|
| #925 | DOC1 templates | +66 | Merged. Docs only. |
| #943 | allow list | +3/-1 | Merged. Two allow-list rules fixed after the first test run. |
| #947 | test-run log line | +4 | Merged. Docs only. |
| #949 | claim validator | +10/-6 | Merged. Fixed the coord claim check and the API sub-path rule. |
| #952 | merge rule record | +1 | Merged. Docs only. |
| #975 | GD26 audio | +590 | Merged 10 Dec. Headless audio test: 0 failures. Ledger check ok. |
| #977 | GD25 saves | +473 | Merged 10 Dec. 81 C# tests pass. |
| #978 | GD27 Android | +107 | **Open, changes requested** (see below). |

## What went well

- Small docs and data tickets (#925, #947, #952) merged first time.
- Tickets with a clear acceptance list (GD25, GD26) landed with tests and a stated result line.
- Every PR body carried the ticket, ledger row and `Agent: deepseek` line.
- No nation-tag logic in production code, and no JS or answer-key changes.

## Where it went wrong or needed rework

1. **Silent catch-all (#977, `sim/LongCentury.Sim/Save.cs`).** Slot listing uses `catch (Exception)` and skips the file without a message. A corrupt save would vanish from the list with no trace. Rule for DeepSeek: catch the specific exception, and return an explicit error.
2. **Nation tags in tests (#977).** Test data uses `"GBR"`, `"FRA"` as labels. This is data, not a branch, so it is allowed, but do not use a tag as the only test case and never branch on one.
3. **Dead code (#978).** `compute_safe_margins` is written but never called. Rule: every new helper must have a caller in the same PR, or the PR says which ticket will call it.
4. **Unverified settings and CI (#978).** Export keys (`screen/edge_to_edge`, `screen/immersive_mode`) need checking against Godot 4.5.1. The new test file is not run by CI.
5. **Acceptance items skipped (#978).** Signing key (KEY1, #368) and APK size check in `godot.yml` were not done. A ticket's acceptance checks must all be met or split with the planner's agreement.
6. **Run-log and permission fixes (#943, #949).** The first unattended runs hit allow-list and claim-check problems. Now fixed; keep the run log updated.

Not known from the PR data: how many checks failed on the first push and were fixed later. The PR history shows only the final green runs.

## Good and bad ticket types for DeepSeek

- **Good:** docs and data, one-file test additions, one Godot module with a test, one C# module with a test in `sim/LongCentury.Tests`.
- **Harder:** anything touching the save format, the state hash, or the turn loop. These stay with Claude or Codex until the owner says otherwise.
- **Too big:** the GD17 turn loop and the screen tickets (#752 to #756). Split first.

## Tailored brief (replaces the step list in DEEPSEEK_PROMPT.md)

**Do**
- One ticket, one `t/` branch, one PR. Keep the diff to the files the ticket names.
- Reuse `Js.cs` and `Helpers.cs` (Num, Or0, Clamp, Round). Use the JsMath helper for exp and pow.
- Catch specific exceptions only. Log or return an error; never swallow.
- Wire each new helper to a caller in the same PR, or name the ticket that will call it.
- For sim changes, put the seed-7 state hash before and after in the PR body (`node tools/state_dump.mjs 7 1200 --hashes-only`).
- For Godot changes, state the exact command used to run the test, and add the test to the CI job or say where it runs.
- Run only the tests for the files you touched (`dotnet test` with a filter, or the one Godot test file).
- Report the real result line of each test you ran. Say "not run" with the reason otherwise.

**Do not**
- Do not change `src/`, the JS answer key, the ledger or the rules files except for your own ledger row via a PR.
- Do not add a per-nation check. Differences come from data.
- Do not add files outside the ticket's list, and no "while I'm here" refactors.
- Do not mark an acceptance item as met when it is not. List it as open.
- Do not merge, force-push, or push to main.

**Size and stop rules**
- Keep each PR under about 300 new lines of code. Bigger means ask for a split.
- After two failed attempts on the same difference, stop and report the field, the JS value and your value.
- If a dependency is not merged, stop. Do not start early.

## Queue (dependency order; `blocked` means not yet claimable)

1. **#978 GD27 Android polish (open):** DeepSeek fixes its own branch against the review items 3 and 4. Item 2 (signing) is not in this PR; it waits for KEY1 (#368).
2. **#747 GD14 events, dispatches, history anchors:** ready now (GD13 merged).
3. **#757 GD24, flag export part only:** ready now, no dependency. The Settings cheat part waits for GD17.
4. **#748 GD15 regional administration and Great War:** after #747.
5. **#749 GD16 buildings, AI budget, campaign:** after #748.
6. **#750 GD17 turn loop and ExecCommand:** after #747 to #749. Claude splits it into sub-tickets first.
7. **#752 GD19, #753 GD20, #755 GD22, #756 GD23:** after GD17 and the sub-tickets.
8. **#754 GD21:** after GD19, GD17 and GD12 (#745) are merged; check GD12 status first.
9. **#761 GD28 armies and buildings on the map:** after GD17.
10. **#762 GD29 parity audit:** last, after all port tickets above.

Owner-only, not in this queue: GD5 phone test (#738) and GD30 full phone test (#763).

## Risks

- GD17 is too big for one PR. Until it is split, the queue stops at step 6.
- Codex dispatch: a bot comment on #747 (before the correction) asked Codex to implement it. Check whether Codex opened a PR on it, and close any such PR without merging.
- Without a check that DeepSeek ran the Godot tests, the review relies on its written result line.

## Owner actions

1. Start a `claude-ds` run for step 1 (#978 fixes) on your PC, with the allow list from DEEPSEEK_SETUP.md.
2. Decide the fallback rule: recommended, after two DeepSeek failures on one ticket, Claude takes it (not Codex) unless you say otherwise.
3. Check whether any Codex PR appeared on #747 from the bot dispatch, and tell the planner.
