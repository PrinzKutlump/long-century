# End-of-session handoff template

Post as a comment on the ticket before you stop. The next agent reads this, not your chat.

## Copy

**Ticket:** #<number> (ledger <row>). **Branch:** `t/<id>-<slug>`. **PR:** #<number or "none yet">.

**Done:** <what is merged or pushed, with commit sha>.

**Left:** <the single next step, and who owns it: agent, reviewer, or owner>.

**Tests run:** <command> — <real result>.

**Blocked by:** <dependency, decision, or "nothing">.

**Last commit:** <sha and subject>.

Rules: one ticket at a time; stop when the PR is open; do not start another ticket in the same run. If work stops early, say why in one line.
