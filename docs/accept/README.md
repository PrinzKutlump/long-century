# Acceptance check files

`python3 tools/accept.py <id>` runs `docs/accept/<id>.json` and prints one line:
`PASS <id> (n checks)` or `FAIL <id>: <first failing check> (<reason>)`.
Exit code: 0 pass, 1 fail, 2 missing or invalid file. Add `-v` to list every check.

```json
{"ticket": "a5", "checks": [
  {"name": "unit test passes", "cmd": "node test_x.js", "exit": 0, "contains": ["ok"], "not_contains": ["FAIL"], "timeout": 120}
]}
```

- `name` and `cmd` are required. `cmd` runs from the repo root through the shell.
- `exit` is the wanted exit code (default 0). `contains` and `not_contains` are lists of strings searched in stdout plus stderr.
- Checks run in order and stop at the first failure.
- Name the file after the ticket id, e.g. `docs/accept/acc1.json`. Never run `run_tests.js` from a check.
- `example.json` passes; `broken-example.json` fails on purpose and shows the FAIL line.
