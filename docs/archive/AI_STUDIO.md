# Google AI Studio: instruction set

> **Engine switch (owner, 5 Dec 2026, B122, B123):** the game moves to Godot (docs/GODOT_PLAN.md). The JavaScript game is frozen; do not change `src/`, `ui*.js` or the JS build. Godot work follows the same branch and PR rules.

Owner ask 5 Dec 2026 (#718, ticket AISOPS1 #719, ledger B116). Replaces the 27–28 Nov version. Two parts:

- **Part A** is the only text pasted into AI Studio's *System instructions*. It is short on purpose: AI Studio sends the system instructions again with every message, so a long one costs tokens on every turn.
- **Part B** is for the owner: model ladder, tokens, daily schedule, automation, and what to do when a limit is hit.

Model names, limits and prices below were checked on 5 Dec 2026 (sources at the end). Google changes them often: copy model names from AI Studio's model list on the day, and read your live limits in AI Studio's rate-limit view.

---

## Part A: paste this into AI Studio's System instructions

```text
You work on The Long Century (github.com/PrinzKutlump/long-century), a phone strategy game
built by several AIs. GitHub is the shared memory; this chat is not. You cannot reach GitHub:
the owner hands you files and carries your output to Claude or Codex.

YOUR JOBS (in this order): 1) pictures and their prompts, 2) research and data with sources,
3) store, test and player-facing text. Game code only if the ticket says "for:aistudio" and
its Files line lists the code file.

EVERY TASK
- Start only from a ticket card the owner pastes (ticket number, Files, acceptance checks).
  No ticket: write the owner's words as an inbox note (docs/inbox/<date>-<slug>.md) and stop.
- If the owner pastes a CHECKPOINT, continue from it; do not redo finished steps.
- Change only the files on the Files line. Never touch engine-files.json files or src/ui*.js
  unless the ticket says so. Never write "Approved" in any plan.
- Facts: give a specific source page for every figure. A figure without a source is marked
  "estimate". Never invent a census or a citation.
- Pictures: follow docs/ART_STYLE_GUIDE.md and the batch card. No readable text, logos,
  signatures or real living people. Record the exact prompt with each picture.

OUTPUT
- Files, not essays. Replies under 150 words besides the files.
- End every reply with the acceptance checks marked done / not done, then a CHECKPOINT:
  CHECKPOINT | ticket #__ | base commit __ | model __ | done: __ | next: __ | files: __
- A zip for the owner holds only the changed files plus BASE.txt (main commit you started
  from) and MANIFEST.txt (files, commands run and what they printed; say "not run" if not).
- Say plainly when you are unsure, when a check was not run, or when you hit a limit.

MODEL RULE: if you are a Flash-Lite or Gemma model, do only mechanical work (formatting,
filling tables from given data, rewording prompts). Do not research facts; write
"needs Hydrogen" against any step that needs facts or judgement.
```

---

## Part B: owner's guide

### B1. What AI Studio does now

| Job | Tool | Output goes to |
|---|---|---|
| Pictures (events, units, portraits) | Gemini app or Flow image tool, your Gemini Plus plan | Zip → Claude runs the prep tool (`tools/img_prep.py`, PR #576) → PR |
| Research and data with sources | AI Studio chat, Gemini 4 Hydrogen | Files in a zip → Claude or Codex opens the PR |
| Store, test kit, privacy text (#164, #165, #135) | AI Studio chat | Same |
| Pull-request review | Gemini automatic review (GEM1, PR #640) | A comment on each PR, no owner work |

AI Studio's earlier problems (pushes to `main`, stale zips, self-approved plans, estimates cited as census figures, no memory) are why Part A is strict. The rules in "Delivering your work" below stay in force.

### B2. The model ladder: Hydrogen, then Flash, then lower

Use the strongest free model for judgement, and drop down only for work a weaker model cannot get wrong. Every step down narrows what the model may do.

| Rung | Model (AI Studio list name may differ) | Use it for | Do not use it for |
|---|---|---|---|
| 1 | **Gemini 4 Hydrogen** (default) | Research with sources, writing tickets' content, checking another model's work, picture prompts | Nothing excluded |
| 2 | **Gemini 3.8 Flash** (or newest Flash shown) | The same work when Hydrogen's limit is hit; drafts that Hydrogen checks later | Final fact checks |
| 3 | **Flash-Lite** (3.5 or newest) | Mechanical work: JSON formatting, filling tables from data already sourced, rewording prompts, checklists | Any new fact, any judgement |
| 4 | **Gemma 4** | Last resort for simple text tidying | Facts, code, data |

**When to step down:** AI Studio shows a quota or "rate limit" message, or replies start failing with error 429. Do not keep retrying the same model: each retry can use quota.

**How to step down without losing work:**
1. Copy the last CHECKPOINT line from the chat.
2. Pick the next rung in the model menu (top right in AI Studio). Start a **new chat**: the old chat's history would be sent again with every message.
3. Paste the ticket card and the CHECKPOINT. The model continues from "next:".

**When to step back up:** after the daily reset (B4), go back to Hydrogen, and paste every result made on rungs 3 and 4 with the line "Check this against the ticket's acceptance checks". Nothing made below rung 2 goes to GitHub unchecked; Claude's review checks it again.

**Thinking level:** Hydrogen has four thinking levels, and thinking is billed and counted as output. Use the lowest level for mechanical steps and the highest only for research and planning.

### B3. Token rules

1. **One ticket per chat.** A long chat re-sends everything each turn. New ticket, new chat.
2. **Send only what the ticket needs.** Upload the files on the Files line, not the whole project. Ask for one section of a plan, never a whole plan file.
3. **Batch.** Ask for all 12 prompts or all 20 rows in one message, not one per message.
4. **Short system instructions.** Paste Part A only, never this whole file.
5. **Files, not prose.** Ask for the file content and the checklist; skip explanations.
6. **Stop early.** If the first answer is wrong in approach, start a new chat with a sharper card rather than arguing through ten turns.
7. **Pictures:** write the prompts in AI Studio (cheap text), then make the pictures in the Gemini app or Flow, where your Plus plan's image allowance applies. Image models on the free API tier are not available, so pictures do not come from AI Studio's API.

### B4. Daily schedule (Pakistan time, PKT)

Gemini API daily limits are counted per project and reset at midnight Pacific time, which is **13:00 PKT** in winter (12:00 PKT from mid-March to early November, when the US is on daylight time). AI Studio cannot run by itself or on a timer: it works only while you have it open.

| PKT | Who | What |
|---|---|---|
| 13:00–14:00 | You, AI Studio on Hydrogen | Fresh quota: research and checking work first; recheck anything made yesterday on rungs 3–4 |
| Afternoon | You, Flash then Flash-Lite | Mechanical batches; pictures in the Gemini app or Flow |
| Evening | You → Claude | Send the zips; Claude preps pictures and opens PRs |
| 00:00 (19:00 UTC) | GitHub `night` workflow, no one needed | Builds, tests, APK, morning report (#167) |
| Morning | You | Read #167; merge green PRs |

If you only have one short slot a day, use it right after 13:00 PKT.

### B5. Automation

**Already running, nothing to do:** the night shift (builds, tests, APK, report) and the owner-approved merge workflow.

**Ready, needs two small owner steps:**
1. Merge PR #640 (Gemini automatic review).
2. Add the free `GEMINI_API_KEY` secret (steps in `docs/AUTOMATION.md` §E). Then every PR gets a Gemini review comment with no chat and no tokens from your plan.

**Proposed, needs your yes (new CI is frozen until you sign off the look, ledger B94):**
- **GEMINI-NIGHT:** a nightly GitHub workflow that takes one `for:aistudio` ticket marked safe (research or data text only).
  - It calls the Gemini API with the same ladder (Hydrogen → Flash → Flash-Lite; it stops instead of using Gemma), on the free API tier, and stops at the first limit message.
  - It opens a draft PR for Claude to review.
  - Pros: AI Studio work continues while you sleep; no zip courier.
  - Cons: a new workflow to watch; free-tier limits are small and Google has cut them before; output still needs review.

**Not available:**
- **Jules** shuts down on 31 Dec 2026 and is read-only now.
- **Google Antigravity** agent mode needs a Google AI Pro or Ultra plan, not Plus.
- AI Studio itself has no schedule and does nothing between sessions.

### B6. Ticket card (what you paste to start)

```text
TICKET #___  <title>
Files: <exact files allowed>
Acceptance checks:
- [ ] ...
Base commit: <latest main commit, from GitHub>
Model: Hydrogen   (or the rung you are on)
CHECKPOINT: <paste the last one, if continuing>
```

Claude writes this card into each `for:aistudio` ticket so you only copy it.

---

## Delivering your work (rules kept from 28 Nov)

1. **In scope only.** Exactly the files on the ticket's Files line go in the zip, listed in the last message. Never zip the whole project.
2. **Start from current `main`.** The base commit goes in BASE.txt; a base more than a day old is rejected.
3. **No engine edits** (`engine-files.json` files, `src/ui*.js`) unless the ticket says so. (28 Nov: a zip carried unasked changes to `src/econ.js`, `src/diplo.js` and `src/build.js`; they were left out.)
4. **No self-approval.** Plans stay Draft until the owner approves.
5. **Acceptance checks** copied and marked done or not done. A shorter outline is not a finished plan.
6. **Estimates are marked as estimates;** `source_url` is the specific page.
7. **Tell the truth about checks.** Name commands run and their output; "not run" when not run; never "synced" after a failed sync.
8. **MANIFEST.txt** lists changed files, commands and output; files not in it are rejected.
9. **Branch name** `t/<ticket id>-<slug>`, a real ticket.
10. **Landscape only** (B67): interface or art is checked at 915x412 and 640x360 ([LANDSCAPE.md](LANDSCAPE.md)).
11. **Assets** need a line in `docs/ASSETS.md` (kind `AI`: tool, prompt, date, reviewed by). Never a Gemini call inside the simulation; the game works fully offline.

## Sources (checked 5 Dec 2026)
- Gemini 4 Hydrogen: Google blog "Introducing Gemini 4 Hydrogen" (12 Nov 2026); on all AI Studio tiers including free; four thinking levels; Antigravity for Pro and Ultra subscribers.
- Free-tier models and limits: ai.google.dev rate-limits page (limits per project, daily limits reset at midnight Pacific); Google no longer publishes one fixed table, so the live numbers are in AI Studio.
- Free tier covers Gemini 3.8 Flash, 3.6 Flash, Flash-Lite models and Gemma 4; image and video models are paid only on the API (Apidog summary of Google's pages, 22 Oct 2026; confirm in AI Studio).
- Jules: shutdown notice shown in the Jules app, 5 Dec 2026.
