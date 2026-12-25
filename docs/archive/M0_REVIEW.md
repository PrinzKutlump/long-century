# M0 review (30 Nov to 13 Dec window; work done 29 Nov 2026)

Gate: APK installs on the Galaxy A56 and plays sideways; owner gives the PixiJS map a go or no-go; one in-game year on the phone without a crash; the morning report arrives every day.

## State at the end of 29 Nov
- Merged: landscape set (LAND4 #286, LAND5 #285, layout fixes #288, #313, #315), back button, audio pause and icon (#287), Android save storage (#329), map fills the screen (#327), AUD4 probes (#307), FX2, FX3, A20, SV4, quality rule B72, zip intake (#331, #333, #335).
- Nightly (manual run 29 Nov): install, stress (7 seeds), bench, probe, pages, publish and report passed; only the ledger audit failed, then fixed (audit ok).
- Seed-7 hash unchanged at `d3535d4a` through all of it.
- Waiting on the owner: A56 install and a year of play (#320), PixiJS map go or no-go, #310 (should the 100M cheat stay in release builds), #316 mockups.
- Not started: #316 (Codex), AQ2 #299, AQ3 #300.
- Known small issues: Zurich missed a tap at the closest zoom; the Undo toast sits at the top of the map for a few seconds.

## Lessons learned
1. Portrait-era assumptions hid in tests and CSS. The 64 px map gap, "half sheet" and "first row visible" checks all assumed portrait. Search for fixed offsets and ratios whenever the orientation changes.
2. A green test on the wrong tool is worthless. Merging main into a PR with unrelated histories left old tools in place once. Check which files ran before trusting a result.
3. Tests must dismiss what covers the screen. Three failures were a sheet or toast covering the target, not broken features. Print `elementFromPoint` before guessing.
4. Coordination checks fail for mechanical reasons: `coord` is cancelled by comments, needs an `Agent:` line, and fails when a branch is behind main (a ledger row "went backwards"). Update the branch first.
5. Lockfiles and CI: one stale `bun.lock` and `package-lock.json` broke the nightly for hours. Regenerate and run `npm ci` locally before opening the PR.
6. AI Studio zips are snapshots, often older than main. Diff before merging; take only new files.
7. Never loop `update-branch` across several PRs; each restarts CI.
8. Headless Chrome cannot judge frame rate. The A56 is the only real map test.
