"""GitHub CLI calls that survive rate limits (B509, 21 Dec 2026).

tools/coord.py and tools/worker_pr_check.py call `gh api` many times per run. When GitHub answers with a
rate limit (HTTP 403/429 "rate limit", "secondary rate limit", "too quickly") or a 5xx error, the call is
retried with backoff. Any other failure returns at once, so a real error still fails the check.
"""
import json, subprocess, time

WAITS = (15, 30, 60, 120)  # seconds to wait before each retry: five attempts, about four minutes in all
TRANSIENT = ("rate limit", "too quickly", "abuse detection", "http 429", "http 500", "http 502", "http 503", "http 504")
SLEEP = time.sleep  # tests replace this


def transient(message):
    """True when an error message says GitHub is rate limiting us or failing briefly."""
    text = (message or "").lower()
    return any(k in text for k in TRANSIENT)


def run(cmd, data=None, **kw):
    """Run a gh command and return its CompletedProcess. `data` is sent on stdin as JSON.
    Extra keyword arguments go to subprocess.run; output is captured as text by default."""
    text = json.dumps(data) if data is not None else kw.pop("input", None)
    kw.setdefault("capture_output", True)
    kw.setdefault("text", True)
    kw.setdefault("encoding", "utf-8")  # Windows would otherwise decode as cp1252
    kw.setdefault("errors", "replace")
    for wait in (*WAITS, None):
        r = subprocess.run(cmd, input=text, **kw)
        if r.returncode == 0 or wait is None or not transient(r.stderr):
            return r
        SLEEP(wait)
    return r
