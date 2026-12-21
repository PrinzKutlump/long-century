# Docs index: which file answers which question

Written 4 Dec 2026 (DOC2 #359, ledger B76 and B46). One row per question; open only the file named. Where two files disagree, the first row that fits wins: `CLAUDE.md` and `COORDINATION.md` for rules, `PLAN_1_0.md` for order of work, `LEDGER.md` for what the owner asked.

## The questions agents ask most

| Question | Open this file |
|---|---|
| What must I follow when I change code? | `CLAUDE.md` (also read through `AGENTS.md` and `GEMINI.md`) |
| How do tickets, claims, branches and PRs work? | `COORDINATION.md` |
| What did the owner ask, and is it done? | `LEDGER.md` (source `LEDGER.json`, `python3 tools/ledger.py --open`) |
| What do we build, in what order, until launch? | `PLAN_1_0.md`, with the presentation reset in `MASTER_PLAN.md` §3.0 |
| Where is every feature, mechanic and ticket? | `ROADMAP.md` |
| What was decided on 4 Dec 2026 about direction? | `retro/DIRECTION_2026-12-04.md` |
| Which agent does which job, and how to save tokens? | `AGENT_OPS.md` |
| What comes after launch? | `PLAN_1_1.md` |
| What is the board right now? | Issue #1 on GitHub (generated) |

## By area

| Area | File |
|---|---|
| Game design, rules of play | `DESIGN.md`, `LIVING_WORLD.md` (daily clock, moving map), `BUILD2_DESIGN.md` (build menu) |
| Map, provinces, look | `MAP_STANDARD.md`, `MAP_PROVINCES_PLAN.md`, `PROVINCE_CENSUS.md`, `MAP_LOOK_ORDER.md` |
| Screens and phone layout | `FRONTEND_PLAN.md`, `LANDSCAPE.md`, `QOL_PLAN.md`, `FIGMA.md` |
| Art, music and licences | `ASSETS.md` (rules, naming, Blender path), `ART_STYLE_GUIDE.md`, `ASSET_PLAN.md`, `MUSIC_PLAN.md`, `MUSIC_SOURCES.md` |
| Picture prompts | `IMAGE_PRODUCTION.md`, `IMAGE_PROMPTS_*.md`, `IMAGE_BATCH_B1.md`, `IMAGE_REVIEW_B1.md` |
| History content | `HISTORY_PLAN.md`, `RESEARCH_METHOD.md` |
| Balance and tests | `CALIBRATION_REPORT.md`, `WAR_CALIBRATION.md`, `NATION_BRAIN.md`, `OWNER_TEST.md` |
| Automation and agent setup | `AUTOMATION.md`, `AGENT_BRIEFS.md`, `CODEX_START.md`, `AI_STUDIO.md`, `AI_FEATURES.md` |
| Release and store | `PUBLIC_REPO_SETTINGS.md`, `PLAN_1_0.md` (launch milestones) |

## History: kept, not current

Older plans and point-in-time reviews. Some (`STATUS.md`, `EXECUTION_STRATEGY.md`, `DEV_WORKFLOW.md`) say so in a banner on their first lines; the others are listed here so nobody mistakes them for current rules. Nothing was deleted.

| File | Replaced by |
|---|---|
| `STATUS.md` | evidence section of `PLAN_V3.md`, then `PLAN_1_0.md` |
| `EXECUTION_STRATEGY.md` | `PLAN_V3.md`, `COORDINATION.md` |
| `DEV_WORKFLOW.md` | `MASTER_PLAN.md` §1 and §6 where they differ |
| `PLAN_V3.md` | detail in `PLAN_1_0.md` and `PLAN_1_1.md` (approved direction, still true) |
| `AUDIT_2026-11-28.md`, `REVIEW_2026-12-02_external_audit.md` | reviews at a point in time; actions live in tickets |
| `archive/ANALYSIS_GPT_2026-11.md` | 30 Nov 2026 owner review; actions live in tickets |
| `archive/CODEX_ENV_SETUP.md` | Codex cloud setup guide (Codex retired, B428) |
| `archive/ART_PLAN.md` | AI Studio art plan (B45b #158); art rules live in `ASSETS.md` |
| `OTTOMAN_HANDOFF.md` | source review of the Ottoman prototype (history) |
| `archive/`, `retro/` | older plans and retrospectives |

## Keeping this index true

Change this file in the same PR that adds, renames or retires a doc. Each new doc needs a row here and a status line on its first lines (current, draft, or superseded by what).
