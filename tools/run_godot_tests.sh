#!/usr/bin/env bash
# Runs every headless GDScript test in godot/tests, one at a time, each with a time limit.
# The job fails only for a test that is not listed in godot/tests/known_failing.txt,
# so a new broken test is noticed while the known ones do not block every merge.
set -u
known=godot/tests/known_failing.txt
logs="${RUNNER_TEMP:-/tmp}/godot-tests"
mkdir -p "$logs"
new=(); failing=(); now_passing=()

is_known() { grep -v '^#' "$known" 2>/dev/null | grep -qx "$1"; }

for t in godot/tests/*_test.gd godot/tests/test_*.gd; do
  [ -f "$t" ] || continue
  name=$(basename "$t")
  echo "== $t"
  limit=180
  [ "$name" = every_button_test.gd ] && limit=420  # it plays the whole game through, button by button
  timeout "$limit" godot --headless --path godot --script "res://tests/$name" > "$logs/$name.log" 2>&1
  rc=$?
  # A script error can leave the exit code at 0 (the test still reaches quit), so the words count as a failure too.
  if [ "$rc" -eq 0 ] && grep -q "SCRIPT ERROR" "$logs/$name.log"; then
    echo "SCRIPT ERROR in $name (exit code 0 is not a pass)"
    rc=1
  fi
  if [ "$rc" -ne 0 ]; then
    [ "$rc" -eq 124 ] && echo "TIMEOUT after $limit s: $name" >> "$logs/timeouts.txt"
    failing+=("$name")
    tail -3 "$logs/$name.log"
  fi
done

for name in "${failing[@]}"; do
  if is_known "$name"; then
    echo "known failure (listed in $known): $name"
  else
    echo "NEW FAILURE: $name"
    new+=("$name")
  fi
done
while read -r name; do
  case "$name" in ''|'#'*) continue ;; esac
  [ -f "godot/tests/$name" ] || continue
  printf '%s\n' "${failing[@]}" | grep -qx "$name" || now_passing+=("$name")
done < <(grep -v '^#' "$known" 2>/dev/null)
[ ${#now_passing[@]} -gt 0 ] && echo "now passing, remove from $known: ${now_passing[*]}"

summary="Godot headless tests: ${#failing[@]} failing, ${#new[@]} new"
echo "$summary"
if [ -n "${GITHUB_STEP_SUMMARY:-}" ]; then
  {
    echo "### $summary"
    [ ${#new[@]} -gt 0 ] && printf -- '- NEW FAILURE: %s\n' "${new[@]}"
    printf -- '- still failing (known): %s\n' "$(for n in "${failing[@]}"; do is_known "$n" && echo "$n"; done | tr '\n' ' ')"
  } >> "$GITHUB_STEP_SUMMARY"
fi
[ ${#new[@]} -eq 0 ]
