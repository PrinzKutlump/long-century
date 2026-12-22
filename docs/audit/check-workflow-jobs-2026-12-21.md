# CI workflow jobs and run times, 21 Dec 2026 (AUDIT-WORKFLOWS, ticket #1824, ledger B514)

Summary: 27 workflow files, 56 jobs.

Median run time is the median of the last up to 5 runs returned by
`gh run list --workflow <file> --limit 5 --json conclusion,createdAt,updatedAt`
(seconds from createdAt to updatedAt; all conclusions included).
Required-check status is CHECK for every job because
`gh api repos/PrinzKutlump/long-century/branches/main/protection` returned HTTP 403
(Resource not accessible by personal access token).

| Workflow | Job | Line | Median run (s) | Runs | Conclusions |
|---|---|---|---|---|---|
| agent-dispatch.yml | dispatch | 22 | 2 | 5 | skipped, skipped, skipped, skipped, skipped |
| android-soak.yml | soak | 15 | 161 | 5 | failure, failure, failure, failure, failure |
| android.yml | apk | 14 | 303 | 5 | success, success, success, success, success |
| android.yml | publish | 114 | 303 | 5 | success, success, success, success, success |
| arm-parity.yml | reference | 11 | 290 | 5 | failure, failure, failure, success, success |
| arm-parity.yml | campaigns | 24 | 290 | 5 | failure, failure, failure, success, success |
| arm-parity.yml | compare | 42 | 290 | 5 | failure, failure, failure, success, success |
| arm-parity.yml | map | 56 | 290 | 5 | failure, failure, failure, success, success |
| auto-merge.yml | enable | 17 | 34 | 5 | success, success, success, success, success |
| blender.yml | render | 19 | 154 | 5 | failure, failure, success, success, success |
| blender.yml | propose | 39 | 154 | 5 | failure, failure, success, success, success |
| branch-cleanup.yml | clean | 26 | 20.5 | 4 | success, success, success, success |
| browser.yml | browser | 15 | 25 | 5 | success, success, success, success, success |
| coord.yml | command | 23 | 50 | 5 | success, success, success, success, success |
| coord.yml | gate | 39 | 50 | 5 | success, success, success, success, success |
| coord.yml | pr-check | 50 | 50 | 5 | success, success, success, success, success |
| coord.yml | stale | 64 | 50 | 5 | success, success, success, success, success |
| coord.yml | board | 74 | 50 | 5 | success, success, success, success, success |
| cross-browser.yml | test | 11 | 161 | 5 | success, success, success, success, success |
| full.yml | engine | 16 | 457 | 5 | running, running, running, success, success |
| full.yml | century | 58 | 457 | 5 | running, running, running, success, success |
| full.yml | full | 98 | 457 | 5 | running, running, running, success, success |
| gemini-review.yml | review | 23 | 1 | 5 | skipped, skipped, cancelled, skipped, skipped |
| geodata.yml | boundaries | 14 | 849 | 1 | success |
| geodata.yml | geodata | 90 | 849 | 1 | success |
| geodata.yml | release | 190 | 849 | 1 | success |
| godot-map.yml | map | 12 | 102 | 5 | success, success, success, failure, success |
| godot.yml | quick | 15 | 331 | 5 | running, success, success, success, success |
| godot.yml | campaign-timing | 28 | 331 | 5 | running, success, success, success, success |
| godot.yml | android | 57 | 331 | 5 | running, success, success, success, success |
| night.yml | build | 20 | 295 | 5 | success, failure, cancelled, success, success |
| night.yml | artifact-round-trip | 65 | 295 | 5 | success, failure, cancelled, success, success |
| night.yml | publish | 82 | 295 | 5 | success, failure, cancelled, success, success |
| night.yml | pages | 120 | 295 | 5 | success, failure, cancelled, success, success |
| night.yml | stress | 131 | 295 | 5 | success, failure, cancelled, success, success |
| night.yml | probe | 157 | 295 | 5 | success, failure, cancelled, success, success |
| night.yml | bench | 181 | 295 | 5 | success, failure, cancelled, success, success |
| night.yml | checks | 199 | 295 | 5 | success, failure, cancelled, success, success |
| night.yml | report | 216 | 295 | 5 | success, failure, cancelled, success, success |
| offline.yml | test | 11 | 85 | 5 | success, success, success, success, success |
| owner-approved-merge.yml | merge | 25 | 1 | 5 | skipped, skipped, skipped, skipped, skipped |
| parity-nightly.yml | parity | 14 | 73 | 5 | success, success, success, success, success |
| quick.yml | quick | 16 | 26 | 5 | running, running, running, running, success |
| readability.yml | test | 8 | 1 | 5 | skipped, skipped, skipped, skipped, skipped |
| release.yml | release | 15 | 59 | 5 | success, success, success, success, success |
| release.yml | deploy | 76 | 59 | 5 | success, success, success, success, success |
| release.yml | apk | 89 | 59 | 5 | success, success, success, success, success |
| seeds.yml | centuries | 14 | 1 | 5 | running, skipped, skipped, skipped, skipped |
| seeds.yml | report | 63 | 1 | 5 | running, skipped, skipped, skipped, skipped |
| stress.yml | century | 36 | 1728 | 5 | success, success, success, success, cancelled |
| stress.yml | ui | 64 | 1728 | 5 | success, success, success, success, cancelled |
| stress.yml | report | 100 | 1728 | 5 | success, success, success, success, cancelled |
| ui-gallery.yml | gallery | 8 | 1 | 5 | skipped, skipped, skipped, skipped, skipped |
| weak-machine.yml | build | 12 | 390 | 5 | failure, failure, failure, failure, failure |
| weak-machine.yml | measure | 40 | 390 | 5 | failure, failure, failure, failure, failure |
| worker-pr-check.yml | worker-checks | 12 | 16 | 5 | running, success, success, success, success |
