"""Coordination tool (docs/COORDINATION.md): board, audit, claim commands and PR checks.

GitHub calls go through the `gh` CLI (preinstalled on Actions runners; set GH_TOKEN there).
  python3 tools/coord.py board [--write]     render the board; --write puts it in issue #1
  python3 tools/coord.py audit                list gaps and file overlaps; exit 1 if any gap
  python3 tools/coord.py command <issue> <comment-file>   apply /claim, /release, /blocked, /unblock
  python3 tools/coord.py pr-check <pr-number>             PR rules; exit 1 on a breach
  python3 tools/coord.py stale [--notify] [--release]     claims with no sign of life for STALE_HOURS;
                                                          --notify posts one "Stale claim" comment each;
                                                          --release also returns them to Ready (B206)
  python3 tools/coord.py speed [--sample FILE|-]          weekly speed digest: port PRs merged, claim-to-merge
                                                          time, rework rate (tools/coord_speed.py)
  python3 tools/coord.py --selftest                       offline checks (tools/coord_checks.py)
  python3 tools/coord.py digest [--sample FILE|-]          about 100 words: merged, blocked, waiting on
                                                          the owner; --sample runs offline on fixture JSON
"""
import json, os, re, subprocess, sys, time
from datetime import datetime, timedelta, timezone

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gh_retry  # noqa: E402  (B509: retries GitHub rate limits)
import visual_proof  # noqa: E402  (23 Dec 2026: phone-proof rules for screen PRs)
from coord_checks import (ID_RE, LEDGER_RE, OVERLAP_OK_RE, OWNER_ASK_GRANDFATHERED, PAUSED, WORKERS,  # noqa: E402
                          APPEND_ONLY, lint_ticket, ask_has_home, claim_overlaps, claim_refusal, code_pr_problems, command_text,
                          dependency_numbers, file_overlaps, labels, plan_id, plan_id_in, prio, ready_pool,
                          selftest, ticket_files, ticket_path_problems, claim_winner, plan_line,
                          ledger_clashes, ledger_rows_added, index_tickets, need_tokens, resolve_needs, with_needs, release_plan,
                          merged_pr_number)
from coord_close import closing_tickets, filing_problems  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
REPO = os.environ.get("GITHUB_REPOSITORY", "PrinzKutlump/long-century")
BOARD = 1
LEDGER = "docs/LEDGER.json"
INBOX = "docs/inbox"
OPEN = {"partial", "missing", "unverified"}
AGENTS = {"claude", "codex", "gpt", "kimi", "aistudio", "owner", "deepseek", "opencode"}  # codex: history only (11 Dec 2026)
STALE_DAYS = 3
STALE_HOURS = 2  # a claimed ticket with no push, comment or claim for this long is stale (B152; 2 h since B206)
STALE_NOTE = "**Stale claim**"
GENERATED = {"docs/LEDGER.md", "docs/LEDGER.json", "docs/REPOMAP.md"}  # rebuilt by tools; shared edits are merge work, not overlap
RELEASED_NOTE = "**Stale claim released automatically**"
NEEDS_OWNER = "needs-owner"  # blocked work waiting for an owner decision (B114, QUE1)


def gh(*args, data=None):
    r = gh_retry.run(["gh", "api", *args], data=data)
    if r.returncode:
        raise SystemExit(f"gh api {' '.join(args)} failed: {r.stderr.strip()[:300]}")
    return json.loads(r.stdout) if r.stdout.strip() else None


def paged(path):
    out, page = [], 1
    while True:
        sep = "&" if "?" in path else "?"
        chunk = gh(f"repos/{REPO}/{path}{sep}per_page=100&page={page}")
        out += chunk
        if len(chunk) < 100:
            return out
        page += 1


def ledger_ids(text):
    m = LEDGER_RE.search(text or "")
    return set(ID_RE.findall(m.group(1))) if m else set()


def plan_linked(issue):
    """A ticket that comes from the plan rather than an owner ask says `Ledger: plan <PLAN-ID>`."""
    m = LEDGER_RE.search(issue.get("body") or "")
    return bool(m and re.match(r"\s*plan\b", m.group(1), re.I))


def ticket_ledger_ids(issue):
    """Ledger rows named by a ticket: the `Ledger:` line, else ids at the start of the title (`A1/B5: ...`)."""
    ids = ledger_ids(issue.get("body"))
    if not ids:
        head = re.split(r"[:\s]\s", issue["title"], maxsplit=1)[0]
        ids = set(ID_RE.findall(head))
    return ids


def plan_text():
    """docs/MASTER_PLAN.md, the list of plan IDs that `Ledger: plan <ID>` lines may name (B427). "" if missing."""
    try:
        return open(os.path.join(ROOT, "docs", "MASTER_PLAN.md"), encoding="utf-8").read()
    except OSError:
        return ""


def open_issue_numbers(numbers):
    """The numbers from `numbers` that are open issues or pull requests. A number that does not exist is not open."""
    out = set()
    for n in numbers:
        try:
            if gh(f"repos/{REPO}/issues/{n}").get("state") == "open":
                out.add(n)
        except SystemExit:
            pass
    return out


def load_ledger():
    import ledger as _ledger
    return _ledger.load()["items"]


def inbox_files():
    if not os.path.isdir(INBOX):
        return []
    return sorted(f for f in os.listdir(INBOX) if f.endswith(".md") and f.lower() != "readme.md")


def age_days(stamp):
    t = datetime.strptime(stamp, "%Y-%m-%dT%H:%M:%SZ").replace(tzinfo=timezone.utc)
    return (datetime.now(timezone.utc) - t).total_seconds() / 86400


def last_claim(issue_no):
    """(agent, branch, time) of the newest /claim comment, or None."""
    found = None
    for c in paged(f"issues/{issue_no}/comments"):
        m = re.match(r"\s*/claim\s+(\S+)\s+(\S+)", c["body"] or "")
        if m:
            found = (m.group(1).lower(), m.group(2), c["created_at"])
        elif re.match(r"\s*/release\b", c["body"] or ""):
            found = None
    return found


def branch_age(branch):
    r = gh_retry.run(["gh", "api", f"repos/{REPO}/branches/{branch}"], capture_output=True, text=True, encoding="utf-8")
    if r.returncode:
        return None
    return age_days(json.loads(r.stdout)["commit"]["commit"]["committer"]["date"])


def branch_pulls(branch):
    """Closed pull requests whose head is `branch` (merged or not)."""
    owner = REPO.split("/")[0]
    return gh(f"repos/{REPO}/pulls?state=closed&head={owner}:{branch}&per_page=100") or []


def stale_claims(tickets):
    """Claimed tickets with no sign of life for STALE_HOURS: (ticket, agent, branch, hours, notified)."""
    out = []
    for t in tickets:
        if "claimed" not in labels(t):
            continue
        c = last_claim(t["number"])
        if not c:
            continue
        comments = paged(f"issues/{t['number']}/comments")
        # Our own stale notices do not count as activity.
        real = [x for x in comments if not (x["body"] or "").startswith(STALE_NOTE)]
        ages = [age_days(c[2])] + [age_days(x["created_at"]) for x in real]
        push = branch_age(c[1])
        if push is not None:
            ages.append(push)
        hours = min(ages) * 24
        merged = merged_pr_number(branch_pulls(c[1]))
        if merged:  # 22 Dec 2026: the claim's work already merged; the ticket is done, not stale
            continue
        if hours > STALE_HOURS:
            notified = bool(comments) and (comments[-1]["body"] or "").startswith(STALE_NOTE)
            out.append((t, c[0], c[1], hours, notified))
    return out


def open_pr_tickets(prs):
    """Ticket numbers closed by an open pull request: those claims are in review, not stale."""
    out = set()
    for p in prs:
        out |= {int(n) for n in re.findall(r"(?:close[sd]?|fix(?:e[sd])?|resolve[sd]?)\s+#(\d+)", p.get("body") or "", re.I)}
    return out


def cmd_stale(notify, release=False):
    _, prs, tickets, _ = gather()
    rows = stale_claims(tickets)
    in_review = open_pr_tickets(prs)
    for t, agent, branch, hours, notified in rows:
        print(f"STALE #{t['number']} {agent} `{branch}` no sign of life for {hours:.0f} h")
        if t["number"] in in_review:
            print(f"  kept #{t['number']}: an open PR closes it, so it is in review")
            continue
        if release:
            body = (f"{RELEASED_NOTE} after {hours:.0f} hours with no push, comment or claim on `{branch}`. "
                    "The ticket is back in Ready. The branch is kept: the next claimer should start from it "
                    "and read the last checkpoint. An agent that is still working can `/claim` again.")
            for x in ["claimed"] + [l for l in labels(t) if l.startswith("agent:")]:
                gh_retry.run(["gh", "api", "-X", "DELETE", f"repos/{REPO}/issues/{t['number']}/labels/{x}"], capture_output=True)
            gh(f"repos/{REPO}/issues/{t['number']}/comments", "--input", "-", data={"body": body})
            print(f"  released #{t['number']}")
        elif notify and not notified:
            body = (f"{STALE_NOTE}: no push, comment or claim for {hours:.0f} hours on `{branch}`. "
                    "Planner: reassign it or ask for a handoff. Agent: resume and post a checkpoint "
                    "(done, next step, last commit, tests run), or `/release <what is done, what is left>`.")
            gh(f"repos/{REPO}/issues/{t['number']}/comments", "--input", "-", data={"body": body})
            print(f"  notified #{t['number']}")
    print(f"{len(rows)} stale claim(s)" if rows else "no stale claims")
    return 0


def gather():
    issues = [i for i in paged("issues?state=open") if "pull_request" not in i]
    prs = paged("pulls?state=open")
    tickets = [i for i in issues if "ticket" in labels(i)]
    asks = [i for i in issues if "owner-ask" in labels(i)]
    return issues, prs, tickets, asks


def cmd_close_merged():
    """Close each open ticket that a merged pull request names in a Closes line (22 Dec 2026). GitHub often skips the
    Closes keyword when the workflow token does the merge, so this sweep does it. A ticket already holding a comment
    for that PR is skipped, so a reopened ticket is not closed again. Run by release-ready.yml on each merge and every 15 min."""
    issues, _prs, _tickets, _asks = gather()
    open_tickets = {i["number"] for i in issues if "ticket" in labels(i)}
    pulls = gh(f"repos/{REPO}/pulls?state=closed&sort=updated&direction=desc&per_page=100") or []
    closed = 0
    for p in pulls:
        for n in closing_tickets(p, open_tickets):
            if any(f"PR #{p['number']}" in (c.get("body") or "") for c in paged(f"issues/{n}/comments")):
                continue
            gh(f"repos/{REPO}/issues/{n}/comments", "--input", "-", data={"body":
               f"Closed by merged PR #{p['number']} ({p['merged_at']}). _Closed by the merge sweep (tools/coord.py close-merged)._"})
            r = gh_retry.run(["gh", "api", "-X", "PATCH", f"repos/{REPO}/issues/{n}", "-f", "state=closed",
                              "-f", "state_reason=completed"], capture_output=True)
            if r.returncode:
                print(f"could not close #{n}: {r.stderr.strip()[:200]}")
                continue
            open_tickets.discard(n)
            print(f"closed #{n} (merged PR #{p['number']})")
            closed += 1
    print(f"{closed} ticket(s) closed by merged pull requests")
    return 0


def cmd_release_ready():
    """Release blocked:dependency tickets whose parents are all merged (21 Dec 2026). Changes labels and may comment once
    per distinct gap. Run by .github/workflows/release-ready.yml after each merge and every 15 minutes."""
    issues, _prs, tickets, _asks = gather()
    open_numbers = {i["number"] for i in issues}
    released = 0
    for t, action, problems in release_plan(tickets, open_numbers, needs_resolution(tickets)):
        n = t["number"]
        if action == "release":
            gh_retry.run(["gh", "api", "-X", "DELETE", f"repos/{REPO}/issues/{n}/labels/blocked:dependency"], capture_output=True)
            ensure_label("ready", "0e8a16")
            gh(f"repos/{REPO}/issues/{n}/labels", "--input", "-", data={"labels": ["ready"]})
            print(f"released #{n} {t['title'][:70]}")
            released += 1
        else:
            text = "Release-ready: the parents are merged, but this ticket cannot be released yet: " + "; ".join(problems) + \
                   ". Fix these and the release runs again."
            if not any(text in (c.get("body") or "") for c in paged(f"issues/{n}/comments")):
                gh(f"repos/{REPO}/issues/{n}/comments", "--input", "-", data={"body": text})
            print(f"waiting #{n}: " + "; ".join(problems))
    print(f"{released} ticket(s) released")
    return 0


def needs_for(issue):
    """(numbers, unresolved) for one ticket, resolved against every open ticket and, if needed, the closed ones."""
    _issues, _prs, tickets, _asks = gather()
    if issue["number"] not in {t["number"] for t in tickets}:
        tickets = tickets + [issue]
    return needs_resolution(tickets).get(issue["number"], ([], []))


def claim_gate(issue):
    """Why /claim must refuse this ticket, or None: the same claim_refusal that next_ticket's ready pool uses (21 Dec 2026)."""
    needs = {issue["number"]: needs_for(issue)}
    cands = set(dependency_numbers(issue)) | set(needs[issue["number"]][0])
    return claim_refusal(issue, open_issue_numbers(cands), needs)


def needs_resolution(tickets):
    """{number: (numbers, unresolved)} for tickets whose Needs line names parents by label (JR1, B480).
    Closed tickets are read only when a token has no open match, so a merged parent resolves without blocking."""
    index = index_tickets(tickets)
    if any(tok.upper() not in index for t in tickets for tok in need_tokens(t)):
        closed = [i for i in paged("issues?state=closed&labels=ticket") if "pull_request" not in i]
        index = index_tickets(list(tickets) + closed)
    return {t["number"]: resolve_needs(t, index) for t in tickets if need_tokens(t)}


def plan_ids_missing():
    """Ticket ids from MASTER_PLAN §4 tables that docs/ROADMAP.md does not mention."""
    try:
        plan = open("docs/MASTER_PLAN.md", encoding="utf-8").read()
        road = open("docs/ROADMAP.md", encoding="utf-8").read()
    except OSError:
        return []
    ids = re.findall(r"^\|\s*([A-Z]{2,3}\d[\w/]*(?:[–-][A-Z]{2,3}\d+)?)", plan, re.M)
    have = set(re.findall(r"[A-Z]{2,3}\d+[a-z/]*", road))
    for pre, a, b in re.findall(r"\b([A-Z]{2,3})(\d+)[–-]\1?(\d+)\b", road):  # NF0–NF5, MP7–MP10
        have |= {f"{pre}{k}" for k in range(int(a), int(b) + 1)}
    return sorted({i for i in ids if i not in road and i not in have})


def gaps(ledger, tickets, asks, closed=()):
    covered = set()
    # A row whose ticket is closed (work done) counts as covered; closed tickets only cover rows, never raise no_row.
    for t in list(tickets) + list(closed):
        covered |= ticket_ledger_ids(t)
    no_ticket = [r for r in ledger if r["status"] in OPEN and r["id"] not in covered and not r.get("waits")]
    no_row = [t for t in tickets if not ticket_ledger_ids(t) and not plan_linked(t)]
    known = {r["id"] for r in ledger}
    bad_row = [(t, sorted(ticket_ledger_ids(t) - known)) for t in tickets if ticket_ledger_ids(t) - known]
    return no_ticket, no_row, bad_row, asks, inbox_files()


def needs_owner(issues):
    """Open issues waiting for an owner decision, lowest number first."""
    return sorted((i for i in issues if NEEDS_OWNER in labels(i)), key=lambda i: i["number"])


def owner_question(issue):
    """The one-line question in a needs-owner issue body: `Question:` first, else the first `?` line."""
    lines = [l.strip().strip("*#-> ").strip() for l in (issue.get("body") or "").splitlines()]
    for s in lines:
        if s.lower().startswith("question:"):
            q = s.split(":", 1)[1].strip(" *").strip()
            if q:
                return q
    for s in lines:
        if s.endswith("?") and len(s) <= 200:
            return s
    return ""


def owner_options(issue):
    """The `Option A:` / `Option B:` lines in a needs-owner issue body."""
    out = []
    for line in (issue.get("body") or "").splitlines():
        s = line.strip().strip("*#-> ").strip()
        if re.match(r"(?i)^option\s*[ab12]\s*:", s):
            out.append(s.split(":", 1)[1].strip(" *").strip())
    return out


def bad_owner(issues):
    """needs-owner issues without a one-line question and two options (B114, QUE1)."""
    return [i for i in needs_owner(issues) if not owner_question(i) or len(owner_options(i)) < 2]


def digest_text(issues, prs, merged_prs, now=None):
    """About 100 words: PRs merged in the last day, blocked tickets, questions waiting on the owner."""
    now = now or datetime.now(timezone.utc)

    def stamp(value):
        try:
            return datetime.fromisoformat((value or "").replace("Z", "+00:00"))
        except ValueError:
            return None

    cutoff = now - timedelta(seconds=86400)
    merged = [p for p in merged_prs if stamp(p.get("merged_at")) and stamp(p.get("merged_at")) >= cutoff]
    tickets = [i for i in issues if "ticket" in labels(i)]
    claimed = [i for i in issues if "claimed" in labels(i)]
    blocked = [i for i in issues if "blocked" in labels(i)]
    waiting = needs_owner(issues)
    review_n = set()
    for p in prs:
        review_n |= {int(n) for n in re.findall(r"(?:close[sd]?|fix(?:e[sd])?|resolve[sd]?)\s+#(\d+)", p.get("body") or "", re.I)}
    claimed_n, blocked_n = {i["number"] for i in claimed}, {i["number"] for i in blocked}
    review = [t for t in tickets if t["number"] in review_n]
    ready = sorted((t for t in tickets if "ready" in labels(t) and t["number"] not in claimed_n
                    and t["number"] not in blocked_n and t["number"] not in review_n), key=lambda t: (prio(t), t["number"]))

    def ids(items, limit=5):
        return ", ".join(f"#{x['number']}" for x in items[:limit]) + ("…" if len(items) > limit else "")

    def n(count, word):
        return f"{count} {word}{'' if count == 1 else 's'}"

    asks = [i for i in issues if "owner-ask" in labels(i)]
    covered = claimed_n | blocked_n | review_n | {t["number"] for t in ready}
    backlog = [t for t in tickets if t["number"] not in covered]
    oldest = max(waiting, key=lambda i: stamp(i.get("created_at")) or now) if waiting else None
    old_days = (now - stamp(oldest.get("created_at"))).days if oldest and stamp(oldest.get("created_at")) else 0
    parts = [
        f"Coordination digest for {now:%Y-%m-%d}.",
        f"Merged in the last day: {n(len(merged), 'PR')}" + (f" ({ids(merged)})." if merged else "."),
        f"Blocked: {n(len(blocked), 'ticket')}" + (f" ({ids(blocked)})." if blocked else "."),
        f"Waiting on the owner: {n(len(waiting), 'question')}" + (f", oldest #{oldest['number']} ({old_days} d)." if oldest else "."),
        f"Open now: {len(ready)} Ready, {len(claimed)} claimed, {len(review)} in review, "
        f"{len(backlog)} in Backlog, {n(len(asks), 'new owner ask')}.",
        f"Top Ready: #{ready[0]['number']} {ready[0]['title']}." if ready else "No Ready ticket.",
        "Next action: triage the owner queue first, then take the first Ready ticket labelled for your agent; "
        "one ticket per branch and PR, and post what is done on the ticket at session end.",
    ]
    return " ".join(parts)


def render(ledger, issues, prs, tickets, asks):
    now = datetime.now(timezone.utc).strftime("%Y-%m-%d %H:%M UTC")
    pr_for = {}
    for p in prs:
        for n in re.findall(r"(?:close[sd]?|fix(?:e[sd])?|resolve[sd]?)\s+#(\d+)", p["body"] or "", re.I):
            pr_for.setdefault(int(n), []).append(p)
    ready, claimed, review, blocked, backlog = [], [], [], [], []
    gated = any("ready" in labels(t) for t in tickets)  # owner 29 Nov (#261): Ready is the `ready` label, about 12 tickets
    for t in sorted(tickets, key=lambda t: (prio(t), t["number"])):
        ls = labels(t)
        if t["number"] in pr_for:
            review.append(t)
        elif "blocked" in ls:
            blocked.append(t)
        elif "claimed" in ls:
            claimed.append(t)
        elif gated and "ready" not in labels(t):
            backlog.append(t)
        else:
            ready.append(t)
    no_ticket, no_row, bad_row, asks, inbox = gaps(ledger, tickets, asks)
    row = lambda t: f"#{t['number']} {t['title']}"
    led = lambda t: ", ".join(sorted(ticket_ledger_ids(t))) or ("plan" if plan_linked(t) else "**none**")
    out = [
        "# Start here: the coordination board",
        "",
        f"_Generated by `tools/coord.py` at {now}. Do not edit by hand: the next refresh overwrites it. "
        "Rules: [docs/COORDINATION.md](https://github.com/" + REPO + "/blob/main/docs/COORDINATION.md)._",
        "",
        "**Every agent, every session:** read this board → run `python3 tools/ledger.py --open` → record any new owner ask "
        "(Owner request issue, or `docs/inbox/` for AI Studio) → resume your claim or take the first Ready ticket you can do: "
        "comment `/claim <agent> t/<id>-<slug>` on the ticket. Never push to `main`.",
        "",
    ]
    owners = needs_owner(issues)
    malformed = {i["number"] for i in bad_owner(issues)}
    out += [f"## Needs owner ({len(owners)}): waiting on a decision", ""]
    for i in owners:
        q = owner_question(i)
        if not q or i["number"] in malformed:
            q = (q + " · " if q else "") + "**needs a one-line question and two options**"
        out.append(f"- {row(i)} — {q}")
    out += ["- none"] if not owners else []
    out.append("")
    missing = plan_ids_missing()
    if no_ticket or no_row or bad_row or asks or inbox or missing:
        out += ["## ⚠️ Gaps to fix first (planner)", ""]
        out += [f"- Ledger {r['id']} ({r['status']}) has no ticket: {r['ask'][:90]}" for r in no_ticket]
        out += [f"- Ticket {row(t)} names no ledger row (add `Ledger: <id>`)" for t in no_row]
        out += [f"- Ticket {row(t)} names unknown ledger ids {', '.join(ids)}" for t, ids in bad_row]
        out += [f"- New owner ask waiting for intake: {row(a)}" for a in asks]
        out += [f"- Inbox file waiting for intake: `docs/inbox/{f}`" for f in inbox]
        out += [f"- Plan id {i} is missing from docs/ROADMAP.md" for i in missing]
        out.append("")
    meant = lambda t: ", ".join(sorted(l[4:] for l in labels(t) if l.startswith("for:"))) or "any"
    out += [f"## Ready ({len(ready)}): take the first one you can do", "", "| Ticket | Priority | Ledger | For |", "|---|---|---|---|"]
    out += [f"| {row(t)} | {'p'+str(prio(t)) if prio(t) < 4 else '—'} | {led(t)} | {meant(t)} |" for t in ready] or ["| none | | | |"]
    if gated:
        out += ["", f"Backlog: {len(backlog)} more open tickets. Only the owner or the weekly review adds the `ready` label (keep about 12)."]
    out += ["", f"## Claimed ({len(claimed)})", "", "| Ticket | Agent | Branch | Since | Last push |", "|---|---|---|---|---|"]
    for t in claimed:
        c = last_claim(t["number"])
        if not c:
            out.append(f"| {row(t)} | ? | ? | | label without a /claim comment |")
            continue
        b = branch_age(c[1])
        push = "no branch yet" if b is None else f"{b:.1f} days ago"
        stale = " ⚠️ stale" if (b is None and age_days(c[2]) > STALE_DAYS) or (b is not None and b > STALE_DAYS) else ""
        out.append(f"| {row(t)} | {c[0]} | `{c[1]}` | {c[2][:10]} | {push}{stale} |")
    if not claimed:
        out.append("| none | | | | |")
    out += ["", f"## In review ({len(review)})", "", "| Ticket | Pull request |", "|---|---|"]
    out += [f"| {row(t)} | " + ", ".join(f"#{p['number']}" for p in pr_for[t["number"]]) + " |" for t in review] or ["| none | |"]
    loose = [p for p in prs if not re.search(r"#\d+", p["body"] or "") and not p["user"]["login"].startswith("dependabot")]
    if loose:
        out += ["", "PRs with no ticket: " + ", ".join(f"#{p['number']} {p['title']}" for p in loose)]
    out += ["", f"## Blocked ({len(blocked)})", ""]
    out += [f"- {row(t)}" for t in blocked] or ["- none"]
    counts = {}
    for r in ledger:
        counts[r["status"]] = counts.get(r["status"], 0) + 1
    out += ["", "## Ledger", "", "Rows by status: " + ", ".join(f"{k} {v}" for k, v in sorted(counts.items())) +
            ". Full list: [docs/LEDGER.md](https://github.com/" + REPO + "/blob/main/docs/LEDGER.md).", "",
            "## Commands (comment on a ticket)", "",
            "`/claim <agent> <branch>` · `/release <what is done, what is left>` · `/blocked <reason>` · `/unblock`  ",
            "Agents: claude, opencode, kimi, aistudio, owner. History of claims before 27 Nov 2026 is in the comments below."]
    return "\n".join(out) + "\n"


def _without_stamp(text):
    """The board text minus its `Generated ... at <time>` line, so an unchanged board compares equal (B509)."""
    return re.sub(r"_Generated by `tools/coord.py` at [^\n]*", "", text or "")


def cmd_board(write):
    issues, prs, tickets, asks = gather()
    body = render(load_ledger(), issues, prs, tickets, asks)
    if not write:
        sys.stdout.write(body)
        return 0
    try:
        # B509: rewrite the board only when its content changed; an unchanged board costs one read, not a write.
        current = gh(f"repos/{REPO}/issues/{BOARD}").get("body") or ""
        if _without_stamp(current) == _without_stamp(body):
            print("board unchanged: not rewritten")
            return 0
        gh(f"repos/{REPO}/issues/{BOARD}", "-X", "PATCH", "--input", "-", data={"body": body, "title": "Start here: coordination board (tickets, claims, gaps)"})
        print("board written")
    except SystemExit as e:
        # Non-safety refresh: a rate limit that survived the retries warns and leaves the old board in place.
        if not gh_retry.transient(str(e)):
            raise
        print(f"WARNING board not refreshed: GitHub rate limit after retries ({e}). The next refresh rewrites it.")
    return 0


def missing_ticket_labels(tickets):
    """Active open tickets missing a model: label. Safe-lane labels are optional: auto-safe is narrow, needs-owner
    marks only owner decisions (the phone tests), and a port code ticket with neither still gets normal review (12 Dec 2026)."""
    return [t for t in tickets if "paused:js" not in labels(t) and not any(l.startswith("model:") for l in labels(t))]


def cmd_audit():
    issues, prs, tickets, asks = gather()
    closed = [i for i in paged("issues?state=closed&per_page=100") if "pull_request" not in i and "ticket" in labels(i)]
    ledger = load_ledger()
    no_ticket, no_row, bad_row, asks, inbox = gaps(ledger, tickets, asks, closed)
    for r in no_ticket:
        print(f"GAP ledger {r['id']} ({r['status']}) has no ticket")
    for t in no_row:
        print(f"GAP ticket #{t['number']} names no ledger row")
    for t, ids in bad_row:
        print(f"GAP ticket #{t['number']} names unknown rows {ids}")
    asks = [a for a in asks if a["number"] not in OWNER_ASK_GRANDFATHERED]
    known, plan = {r["id"] for r in ledger}, plan_text()
    for a in asks:
        print(f"INTAKE owner-ask #{a['number']} {a['title']}")
    # B427: an owner request must have a ledger row or a plan ID; a plan-linked ticket's ID must exist in the plan
    homeless = [a for a in asks if not ask_has_home(a.get("body"), known, plan)]
    for a in homeless:
        print(f"GAP owner request #{a['number']} has no ledger row or plan ID (add `Ledger: <id>` or `Ledger: plan <ID>`)")
    bad_plan = [t for t in tickets if plan_id(t.get("body")) and not plan_id_in(plan, plan_id(t.get("body")))]
    for t in bad_plan:
        print(f"GAP ticket #{t['number']} names plan ID {plan_id(t.get('body'))}, not found in docs/MASTER_PLAN.md")
    for f in inbox:
        print(f"INTAKE inbox {f}")
    missing = plan_ids_missing()
    for i in missing:
        print(f"GAP plan id {i} (MASTER_PLAN) is missing from docs/ROADMAP.md")
    no_model = missing_ticket_labels(tickets)
    for t in no_model:
        print(f"LABEL #{t['number']} missing model: label")
    # Owner 21 Dec 2026: every open ticket carries one `Plan: <system> > <feature> · phase <n>` line; closed tickets are not checked
    no_plan = [t for t in tickets if not plan_line(t.get("body"))]
    for t in no_plan:
        print(f"GAP ticket #{t['number']} has no `Plan: <system> > <feature> · phase <n>` line")
    repomap_rc = subprocess.run(
        [sys.executable, os.path.join(ROOT, "tools", "repomap.py"), "--check"],
        capture_output=True, text=True, encoding="utf-8",
    ).returncode
    if repomap_rc:
        print("GAP docs/REPOMAP.md is missing or stale (run: python3 tools/repomap.py)")
    # Stale claims and open-PR file overlaps are shown but do not fail the audit; claim-vs-claim overlaps do.
    for t, agent, branch, hours, _ in stale_claims(tickets):
        print(f"STALE #{t['number']} {agent} `{branch}` no sign of life for {hours:.0f} h (run: coord.py stale --notify --release)")
    claimed = [t for t in tickets if "claimed" in labels(t)]
    pr_files = {}
    for p in (prs if claimed else []):  # B509: PR file lists are only needed for overlap checks against claims
        m = re.search(r"(?:close[sd]?|fix(?:e[sd])?|resolve[sd]?)\s+#(\d+)", p.get("body") or "", re.I)
        api_files = gh(f"repos/{REPO}/pulls/{p['number']}/files?per_page=100") or []
        pr_files[p["number"]] = {"ticket": int(m.group(1)) if m else None,
                                 "files": {f["filename"] for f in api_files},
                                 "rows": ledger_rows_added((f["filename"], f.get("status")) for f in api_files)}
    # B508: two open PRs may not add the same ledger row, and no PR may re-add an id the default branch has.
    import ledger as _ledger
    for line in ledger_clashes({n: d["rows"] for n, d in pr_files.items() if d["rows"]}, set(_ledger.base_ids())):
        print(f"GAP ledger clash: {line} (renumber one PR; run: python3 tools/ledger.py --next)")
    overlaps = claim_overlaps(claimed)
    for line in overlaps:
        print(f"CLAIM-OVERLAP {line} (two claimed tickets touch the same files; one must wait)")
    for line in file_overlaps(claimed, pr_files):
        if line not in overlaps:
            print(f"OVERLAP {line}")
    open_numbers = {i["number"] for i in issues}
    pr_linked = open_pr_tickets(prs)
    claimed_files = set().union(*(ticket_files(t) for t in claimed)) if claimed else set()
    needs = needs_resolution(tickets)  # 21 Dec 2026: the same gate /claim and next_ticket use
    pool = ready_pool(tickets, open_numbers, pr_linked, claimed_files, needs)
    if len(pool) < WORKERS:
        print(f"WARN ready pool has {len(pool)} unblocked, unclaimed, file-disjoint port ticket(s) for {WORKERS} worker(s); "
              f"keep at least {WORKERS} so workers do not wait on planning")
    ready_t = [t for t in tickets if "ready" in labels(t) and not labels(t) & (set(PAUSED) | {"blocked"})]
    lint = 0
    for t in ready_t:
        for problem in lint_ticket(t, ready_t):
            lint += 1
            print(f"LINT #{t['number']} {problem}")
    if lint:
        print(f"{lint} lint warning(s): fix the ticket against the template in docs/COORDINATION.md section 3b (not counted as gaps)")
    # B472: a ready ticket that would get stuck (missing Files path, Test file outside Files, open dependency) is a gap
    unresolved = 0  # 21 Dec 2026: Needs lines by label must resolve, or the ticket is stuck
    for num, (_nums, unres) in sorted(needs.items()):
        if unres:
            unresolved += 1
            print(f"GAP #{num} Needs names {', '.join(unres)}, which matches no ticket title or Ledger id")
    stuck = 0
    for t in ready_t:
        resolved = needs.get(t["number"], ([], []))[0]
        for problem in ticket_path_problems(with_needs(t, resolved), on_main, open_issue_numbers(dependency_numbers(with_needs(t, resolved)))):
            stuck += 1
            print(f"GAP ready #{t['number']} {problem}")
    n = unresolved + stuck + len(no_ticket) + len(no_row) + len(bad_row) + len(asks) + len(inbox) + len(missing) + len(overlaps) + len(homeless) + len(bad_plan) + len(no_plan) + (1 if repomap_rc else 0)
    print(f"{n} item(s)" if n else "audit ok")
    return 1 if n else 0


def ensure_label(name, color="ededed"):
    gh_retry.run(["gh", "api", f"repos/{REPO}/labels", "-f", f"name={name}", "-f", f"color={color}"], capture_output=True)


def on_main(path):
    return os.path.exists(os.path.join(ROOT, path))


def related_tickets(issue):
    """Tickets (open or closed) whose body names a test file that this ticket also names (22 Dec 2026).
    One search call per test file. A failed search is reported and treated as no match."""
    import urllib.parse
    found = {}
    for f in sorted(f for f in ticket_files(issue) if "test" in f.lower() and f not in APPEND_ONLY):
        q = urllib.parse.quote(f'repo:{REPO} is:issue label:ticket in:body "{f}"')
        try:
            items = (gh(f"search/issues?q={q}&per_page=30") or {}).get("items", [])
        except SystemExit as e:
            print(f"filing check: search for {f} failed: {e}")
            continue
        for i in items:
            found[i["number"]] = i
    return list(found.values())


def cmd_gate(issue_no, action):
    """B472, run on issue label and edit events. A ready ticket that would get stuck loses `ready` with the reasons.
    A blocked ticket whose body was edited (a planner respec) is unblocked, so no stale `blocked` label stays."""
    issue = gh(f"repos/{REPO}/issues/{issue_no}")
    ls = labels(issue)
    if "ticket" not in ls or "pull_request" in issue:
        return 0
    if action == "opened":
        # 22 Dec 2026: a newly filed ticket that is empty, or repeats another ticket's test file, is not made Ready.
        problems = filing_problems(issue, related_tickets(issue))
        if problems:
            gh_retry.run(["gh", "api", "-X", "DELETE", f"repos/{REPO}/issues/{issue_no}/labels/ready"], capture_output=True)
            body = "Filing check: not Ready until these are fixed or the ticket is closed as a repeat:\n" + "\n".join(f"- {p}" for p in problems)
            gh(f"repos/{REPO}/issues/{issue_no}/comments", "--input", "-", data={"body": body})
            print(body)
            return 0
    if "ready" in ls and not ls & set(PAUSED):
        problems = ticket_path_problems(issue, on_main, open_issue_numbers(dependency_numbers(issue)))
        if problems:
            gh_retry.run(["gh", "api", "-X", "DELETE", f"repos/{REPO}/issues/{issue_no}/labels/ready"], capture_output=True)
            body = "Ready removed by the ticket gate (B472), so no worker claims it until fixed:\n" + "\n".join(f"- {p}" for p in problems)
            gh(f"repos/{REPO}/issues/{issue_no}/comments", "--input", "-", data={"body": body})
            print(body)
    if "blocked" in ls and action == "edited":
        gh_retry.run(["gh", "api", "-X", "DELETE", f"repos/{REPO}/issues/{issue_no}/labels/blocked"], capture_output=True)
        gh(f"repos/{REPO}/issues/{issue_no}/comments", "--input", "-", data={"body": "Unblocked: the ticket body was edited. Use `/blocked <reason>` again if it is still stuck."})
    return 0


def cmd_command(issue_no, comment_file):
    text = command_text(open(comment_file, encoding="utf-8").read())
    issue = gh(f"repos/{REPO}/issues/{issue_no}")
    ls = labels(issue)
    reply = None
    m = re.match(r"/claim\s+(\S+)\s+(\S+)", text)
    if m:
        agent, branch = m.group(1).lower(), m.group(2).rstrip("*_`")
        if "ticket" not in ls:
            reply = "Not claimed: only issues labelled `ticket` can be claimed. Ask the planner to make this a ticket."
        elif agent not in AGENTS:
            reply = f"Not claimed: agent must be one of {', '.join(sorted(AGENTS))}."
        elif not branch.startswith("t/"):
            reply = "Not claimed: the branch must be named `t/<id>-<slug>`."
        elif "claimed" in ls:
            c = last_claim(int(issue_no))
            reply = f"Not claimed: already claimed by {c[0] if c else 'someone'} (`{c[1] if c else '?'}`). Pick another Ready ticket or ask for a handoff here."
        elif (refusal := claim_gate(issue)):
            reply = f"Not claimed: {refusal}. Only a Ready ticket with no open dependency can be claimed; ask the planner if this one should be."
        else:
            for x in [l for l in ls if l.startswith("agent:")]:
                gh_retry.run(["gh", "api", "-X", "DELETE", f"repos/{REPO}/issues/{issue_no}/labels/{x}"], capture_output=True)
            ensure_label("claimed", "fbca04"); ensure_label("agent:" + agent, "c5def5")
            gh(f"repos/{REPO}/issues/{issue_no}/labels", "--input", "-", data={"labels": ["claimed", "agent:" + agent]})
            # B472: two /claim runs can read the labels before either writes. The first /claim comment since the last release wins;
            # a loser drops its own agent label (the winner keeps `claimed`) and says so.
            my_id = os.environ.get("COMMENT_ID", "")
            winner = claim_winner(paged(f"issues/{issue_no}/comments")) if my_id else None
            if winner is not None and str(winner) != my_id:
                gh_retry.run(["gh", "api", "-X", "DELETE", f"repos/{REPO}/issues/{issue_no}/labels/agent:{agent}"], capture_output=True)
                reply = f"Not claimed: another /claim (comment {winner}) came first. Pick another Ready ticket."
            else:
                reply = f"Claimed by **{agent}** on `{branch}`. Push early; release with `/release <note>` if you stop."
    elif re.match(r"/release\b", text):
        for x in ["claimed"] + [l for l in ls if l.startswith("agent:")]:
            gh_retry.run(["gh", "api", "-X", "DELETE", f"repos/{REPO}/issues/{issue_no}/labels/{x}"], capture_output=True)
        reply = "Released: back in Ready."
    elif re.match(r"/blocked\b", text):
        ensure_label("blocked", "d93f0b")
        gh(f"repos/{REPO}/issues/{issue_no}/labels", "--input", "-", data={"labels": ["blocked"]})
        reply = "Marked blocked. `/unblock` returns it to the board."
    elif re.match(r"/unblock\b", text):
        gh_retry.run(["gh", "api", "-X", "DELETE", f"repos/{REPO}/issues/{issue_no}/labels/blocked"], capture_output=True)
        reply = "Unblocked."
    if reply:
        gh(f"repos/{REPO}/issues/{issue_no}/comments", "--input", "-", data={"body": reply})
        print(reply)
    return 0


def removed_or_weakened(base_items, head_items):
    head = {r["id"]: r for r in head_items}
    bad = []
    for r in base_items:
        h = head.get(r["id"])
        if h is None:
            bad.append(f"ledger row {r['id']} removed")
        elif r["status"] == "done" and h["status"] != "done":
            bad.append(f"ledger row {r['id']} went from done to {h['status']}")
    return bad


def prs_open():
    return paged("pulls?state=open")


def cmd_pr_check(pr_no):
    pr = gh(f"repos/{REPO}/pulls/{pr_no}")
    body, branch, problems = pr["body"] or "", pr["head"]["ref"], []
    if pr["user"]["login"].startswith("dependabot"):
        print("dependabot PR: skipped"); return 0
    if not branch.startswith("t/"):
        problems.append(f"branch `{branch}` is not named t/<id>-<slug>")
    refs = re.findall(r"(?:close[sd]?|fix(?:e[sd])?|resolve[sd]?)\s+#(\d+)", body, re.I)
    if not refs:
        problems.append("the body has no `Closes #<ticket>` line")
    for n in refs:
        i = gh(f"repos/{REPO}/issues/{n}")
        if "ticket" not in labels(i):
            problems.append(f"#{n} is not an issue labelled `ticket`")
    if not ledger_ids(body) and not re.search(r"^\s*\**Ledger\**\s*:\s*plan\b", body, re.I | re.M):
        problems.append("the body has no `Ledger: <id>` (or `Ledger: plan <PLAN-ID>`) line")
    if plan_id(body) and not plan_id_in(plan_text(), plan_id(body)):
        problems.append(f"`Ledger: plan {plan_id(body)}` names an ID that is not in docs/MASTER_PLAN.md")
    pr_files = gh(f"repos/{REPO}/pulls/{pr_no}/files?per_page=100") or []
    pr_paths = [f["filename"] for f in pr_files]
    problems += code_pr_problems(body, pr_paths)  # every PR that changes sim/, src/ or godot/ (B427)
    problems += visual_proof.problems(body, pr_files)  # screen PRs: screenshots, touch test, Not checked (B594)
    if not re.search(r"^\s*\**Agent\**\s*:\s*(codex|claude|kimi|aistudio|deepseek|opencode|owner)\b", body, re.I | re.M):
        problems.append("the body has no `Agent: claude|opencode|kimi|aistudio|owner` line")
    import ledger as _ledger
    base_items = list(_ledger.load_git_items(f"origin/{pr['base']['ref']}").values())
    if base_items and "Owner-approved ledger change" not in body:
        problems += removed_or_weakened(base_items, load_ledger())
    if not OVERLAP_OK_RE.search(body):
        mine = set(pr_paths)
        for other in prs_open():
            if other["number"] == int(pr_no) or other.get("draft") or other["user"]["login"].startswith("dependabot"):
                continue
            theirs = {f["filename"] for f in (gh(f"repos/{REPO}/pulls/{other['number']}/files?per_page=100") or [])}
            shared = (mine & theirs) - GENERATED - APPEND_ONLY
            if shared:
                problems.append(f"changes files also changed by open PR #{other['number']} ({', '.join(sorted(shared)[:5])}): "
                                "merge one first, or add an `Overlap-approved: yes` line if the planner agreed")
    for p in problems:
        print("FAIL", p)
    print("pr-check ok" if not problems else f"{len(problems)} problem(s); rules in docs/COORDINATION.md §3")
    return 1 if problems else 0


def cmd_digest(sample=None):
    """Print the daily summary. With --sample FILE (or `-` for stdin) read fixture JSON and make no gh calls."""
    if sample:
        text = sys.stdin.read() if sample == "-" else open(sample, encoding="utf-8").read()
        data = json.loads(text)
        issues, prs = data.get("issues") or [], data.get("prs") or []
        merged = data.get("merged_prs") or data.get("merged") or []
    else:
        issues, prs, _, _ = gather()
        merged = [p for p in (gh(f"repos/{REPO}/pulls?state=closed&sort=updated&direction=desc&per_page=100") or [])
                  if p.get("merged_at")]
    print(digest_text(issues, prs, merged))
    return 0


def main(a):
    if not a:
        print(__doc__); return 2
    if a[0] == "board":
        return cmd_board("--write" in a) or 0
    if a[0] == "audit":
        return cmd_audit()
    if a[0] == "digest":
        rest = a[a.index("--sample") + 1:] if "--sample" in a else []
        if "--sample" in a and not rest:
            print("digest: --sample needs a file path or -"); return 2
        return cmd_digest(rest[0] if rest else None)
    if a[0] == "command":
        return cmd_command(a[1], a[2])
    if a[0] == "gate":
        return cmd_gate(a[1], a[2] if len(a) > 2 else "")
    if a[0] == "stale":
        return cmd_stale("--notify" in a, "--release" in a)
    if a[0] == "release-ready":
        return cmd_release_ready()
    if a[0] == "close-merged":
        return cmd_close_merged()
    if a[0] == "speed":
        import coord_speed
        rest = a[a.index("--sample") + 1:] if "--sample" in a else []
        return coord_speed.cmd_speed(rest[0] if rest else None)
    if a[0] == "--selftest":
        visual_proof.selftest()
        return selftest()
    if a[0] == "pr-check":
        return cmd_pr_check(a[1])
    print(__doc__); return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
