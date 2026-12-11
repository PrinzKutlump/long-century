extends SceneTree
# Self-check for the colonization tint rule (GD33, B146). Run headless in CI:
#   godot --headless --path godot --script res://map/tint_check.gd
# Exits 1 on any failed case. Uses fixtures only, so it needs no bake.

const TINT = preload("res://map/tint.gd")

var failures := 0


func _init() -> void:
	var colonizable := {
		"AAA": [0, 0], "BBB": [10, 0], "CCC": [100, 100], "DDD": [5, 5],
	}
	# 1. The named neighbour wins even when another neighbour shares more border.
	check(TINT.choose({"named": "CCC", "borders": {"AAA": 900, "CCC": 3}, "centre": [0, 0]}, colonizable) == "CCC",
		"named neighbour wins over longer border")
	# 2. A named neighbour that is not colonizable is skipped; the longest border wins.
	check(TINT.choose({"named": "ZZZ", "borders": {"AAA": 5, "BBB": 40}, "centre": [0, 0]}, colonizable) == "BBB",
		"missing named neighbour falls back to border")
	# 3. Border ties go to the lower tag.
	check(TINT.choose({"named": "", "borders": {"BBB": 7, "AAA": 7}, "centre": [0, 0]}, colonizable) == "AAA",
		"border tie goes to lower tag")
	# 4. No usable border: the nearest colonizable centre.
	check(TINT.choose({"named": "", "borders": {}, "centre": [6, 6]}, colonizable) == "DDD",
		"nearest centre when nothing else applies")
	# 5. Determinism: the same input gives the same answer every time.
	var shape := {"named": "", "borders": {"AAA": 3, "BBB": 9}, "centre": [0, 0]}
	var first := TINT.choose(shape, colonizable)
	var stable := true
	for _i in 20:
		stable = stable and TINT.choose(shape, colonizable) == first
	check(stable and first == "BBB", "same input gives the same neighbour")
	# 6. Neighbours that are not colonizable never count as border neighbours.
	check(TINT.choose({"named": "", "borders": {"ARC": 500, "AAA": 1}, "centre": [0, 0]}, colonizable) == "AAA",
		"inhospitable border neighbour is ignored")

	print("tint_check failures=%d" % failures)
	quit(1 if failures > 0 else 0)


func check(ok: bool, label: String) -> void:
	if not ok:
		failures += 1
		printerr("FAIL: " + label)
