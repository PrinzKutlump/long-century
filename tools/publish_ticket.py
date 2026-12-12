#!/usr/bin/env python3
"""Push the current claimed ticket branch and open its draft PR."""

import argparse
import json
import re
import subprocess
import sys
from pathlib import Path


REPO = "PrinzKutlump/long-century"


def run(*args, input_text=None):
    return subprocess.check_output(args, input=input_text, text=True).strip()


def api(path, *args, data=None):
    output = run(
        "gh", "api", f"repos/{REPO}/{path}", *args,
        input_text=json.dumps(data) if data is not None else None,
    )
    return json.loads(output)


def publish(ticket, notes):
    branch = run("git", "branch", "--show-current")
    if not re.fullmatch(r"t/[a-z0-9][a-z0-9-]*", branch):
        raise ValueError("Switch to the claimed t/ branch first.")
    origin = run("git", "remote", "get-url", "--push", "origin")
    expected = f"github.com/{REPO}".lower()
    if origin.lower().removesuffix(".git") not in {
        f"https://{expected}", f"git@{expected.replace('/', ':', 1)}",
        f"ssh://git@{expected}",
    }:
        raise ValueError(f"origin must point to {REPO}.")

    issue = api(f"issues/{ticket}")
    labels = {label["name"] for label in issue["labels"]}
    if issue["state"] != "open" or "pull_request" in issue or not {"ticket", "claimed"} <= labels:
        raise ValueError("The issue must be an open, claimed ticket.")
    if labels & {"blocked", "paused:js", "paused:port-first"}:
        raise ValueError("The ticket is blocked or paused.")

    claim = None
    pages = api(f"issues/{ticket}/comments?per_page=100", "--paginate", "--slurp")
    for page in pages:
        for comment in page:
            body = (comment["body"] or "").lstrip()
            match = re.match(r"/claim\s+(\S+)\s+(\S+)", body)
            if match and not claim:
                claim = match.groups()
            elif re.match(r"/release\b", body):
                claim = None
    if not claim or claim[1] != branch or f"agent:{claim[0]}" not in labels:
        raise ValueError("The current branch does not match the active ticket claim.")

    message = run("git", "log", "-1", "--format=%B")
    ledger = re.search(r"^Ledger: (.+)$", message, re.MULTILINE)
    if not ledger or not {f"Closes #{ticket}", f"Agent: {claim[0]}"} <= set(message.splitlines()):
        raise ValueError("Add Closes, Ledger, and Agent trailers to the checkpoint commit.")

    commit = run("git", "rev-parse", "HEAD")
    run("git", "push", "origin", f"{commit}:refs/heads/{branch}")
    owner = REPO.split("/", 1)[0]
    existing = api("pulls", "-X", "GET", "-f", "state=open", "-f", "base=main",
                   "-f", f"head={owner}:{branch}")
    if existing:
        return existing[0]["html_url"]

    result = api("pulls", "-X", "POST", "--input", "-", data={
        "base": "main",
        "head": branch,
        "draft": True,
        "title": issue["title"],
        "body": f"{notes}\n\nCloses #{ticket}\nLedger: {ledger[1]}\nAgent: {claim[0]}",
    })
    return result["html_url"]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("ticket", type=int)
    parser.add_argument("--notes", type=Path, required=True, help="Markdown with tests and remaining work")
    args = parser.parse_args()
    try:
        notes = args.notes.read_text(encoding="utf-8").strip()
        if not notes:
            raise ValueError("Include the tests run and any remaining work in the notes file.")
        print(publish(args.ticket, notes))
    except (OSError, ValueError, subprocess.CalledProcessError) as error:
        print(f"Publication stopped: {error}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
