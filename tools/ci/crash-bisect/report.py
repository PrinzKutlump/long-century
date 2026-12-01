import hashlib
import json
import os
from pathlib import Path
import subprocess


def gh(*args):
    return subprocess.check_output(["gh", *args], text=True).strip()


for crash in json.loads(Path("bisect.json").read_text()):
    key = hashlib.sha256(crash["error"].encode()).hexdigest()[:16]
    title = f"Nightly campaign crash {key} (seed {int(crash['seed'])})"
    matches = json.loads(gh("issue","list","--state","all","--search",f'"{key}" in:title',"--json","number,title"))
    number = next((str(i["number"]) for i in matches if i["title"]==title), None)
    if not number:
        url = gh("issue","create","--title",title,"--body","A nightly campaign raised an exception. See the linked run for the original stack.")
        number = url.rsplit("/",1)[-1]
    comment = crash["finding"]+"\n\n"+os.environ["RUN"]
    comments = json.loads(gh("issue","view",number,"--json","comments"))["comments"]
    if all(c["body"]!=comment for c in comments):
        gh("issue","comment",number,"--body",comment)
