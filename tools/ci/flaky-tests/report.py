import json
import os
from pathlib import Path
import re
import subprocess


def gh(*args):
    return subprocess.check_output(["gh", *args], text=True).strip()


gh("label", "create", "flaky", "--color", "d4a72c", "--description", "Failed once and passed a retry", "--force")
for test, outcomes in json.loads(Path("retries.json").read_text()).items():
    if "pass" not in outcomes or not re.fullmatch(r"test_[A-Za-z0-9_]+\.js", test):
        continue
    title = f"Flaky engine test: {test}"
    matches = json.loads(gh("issue", "list", "--state", "all", "--label", "flaky", "--limit", "1000",
                            "--json", "number,title"))
    found = next((str(issue["number"]) for issue in matches if issue["title"] == title), None)
    body = "Three fresh retries: " + ", ".join(outcomes) + "\n\n" + os.environ["SOURCE_RUN"]
    if found:
        comments = json.loads(gh("issue", "view", found, "--json", "comments"))["comments"]
        if all(c["body"] != body for c in comments):
            gh("issue", "comment", found, "--body", body)
    else:
        gh("issue", "create", "--title", title, "--label", "flaky", "--body", body)
