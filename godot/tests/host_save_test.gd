extends SceneTree

## PLAY6a (#2086): CampaignHost save slots, load fallback, listing, deletion and autosave.

const OTT_TAG := "OTT"
const OTHER_TAG := "SWI"
var failures: Array[String] = []

func _initialize() -> void:
	create_timer(120.0).timeout.connect(func() -> void:
		push_error("host_save_test: timed out")
		quit(1))
	call_deferred("_run")

func _run() -> void:
	var host := root.get_node_or_null("CampaignHost")
	if host == null:
		_fail("campaign host was not started")
		return
	_clean(host)
	host.call("StartNewGame", 7, OTT_TAG)
	await _advance(host, 12)
	_expect(_autosaves(host).size() == 2, "autosaves expected after months 1 and 12")
	await _advance(host, 2)
	var hash14 := str(host.call("GetCoreHash"))
	var save_start := Time.get_ticks_usec()
	var saved: Dictionary = host.call("SaveGame", "slot_1", "Ottoman 14")
	var save_ms := (Time.get_ticks_usec() - save_start) / 1000.0
	_expect(bool(saved.get("ok", false)), "SaveGame failed: " + str(saved.get("why", "")))
	await _advance(host, 1)
	var hash15 := str(host.call("GetCoreHash"))
	var saved2: Dictionary = host.call("SaveGame", "slot_1", "Ottoman 15")
	_expect(bool(saved2.get("ok", false)), "second SaveGame failed: " + str(saved2.get("why", "")))
	_check_metadata(host, hash14, hash15)
	_expect(not bool(host.call("SaveGame", "../x", "bad").get("ok", true)), "slot ../x was saved")
	_expect(not bool(host.call("LoadGame", "../x").get("ok", true)), "slot ../x was loaded")
	_expect(not bool(host.call("DeleteSave", "../x")), "slot ../x was deleted")
	await _advance(host, 12)
	var hash_unbroken := str(host.call("GetCoreHash"))
	host.call("StartNewGame", 7, OTHER_TAG)
	_expect(str(host.call("GetCoreHash")) != hash15, "other nation started with old hash")
	var load_start := Time.get_ticks_usec()
	var loaded: Dictionary = host.call("LoadGame", "slot_1")
	var load_ms := (Time.get_ticks_usec() - load_start) / 1000.0
	_expect(bool(loaded.get("ok", false)), "LoadGame failed: " + str(loaded.get("why", "")))
	_expect(str(host.call("GetCoreHash")) == hash15, "loaded hash differs from saved hash")
	_expect(bool(host.call("ClockState").get("paused", false)), "load did not pause the clock")
	var view: Dictionary = loaded.get("view", {})
	_expect(str(view.get("country", "")) == OTT_TAG, "loaded view country is not OTT")
	await _advance(host, 12)
	_expect(str(host.call("GetCoreHash")) == hash_unbroken, "resumed run differs from unbroken run")
	_truncate(ProjectSettings.globalize_path("user://saves/slot_1.lcsave"))
	var from_bak: Dictionary = host.call("LoadGame", "slot_1")
	_expect(bool(from_bak.get("ok", false)), "cut main file did not load from .bak")
	_expect(str(host.call("GetCoreHash")) == hash14, "bak hash differs from previous save")
	_check_both_broken(host)
	await _check_autosaves(host)
	host.call("DeleteSave", "slot_1")
	_expect(_find(host.call("ListSaves"), "slot_1").is_empty(), "DeleteSave left slot_1 listed")
	_clean(host)
	print("host_save_test: save_ms=%.2f load_ms=%.2f" % [save_ms, load_ms])
	for failure in failures:
		push_error(failure)
	print("host_save_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)

## C11: three autosaves for each campaign in turn, and none of them touches another campaign's.
func _check_autosaves(host: Node) -> void:
	_clean(host)
	# An older build's single autosave stays where it is.
	host.call("StartNewGame", 7, OTHER_TAG)
	await _advance(host, 1)
	host.call("SaveGame", "slot_2", "old")
	host.call("ListSaves")  # the write runs in the background: let it land before the file is renamed
	DirAccess.rename_absolute(ProjectSettings.globalize_path("user://saves/slot_2.lcsave"),
		ProjectSettings.globalize_path("user://saves/autosave.lcsave"))
	var old_bytes := FileAccess.get_file_as_bytes("user://saves/autosave.lcsave")
	host.call("StartNewGame", 7, OTT_TAG)
	host.call("Autosave")
	_expect(_autosaves(host).filter(func(row: Dictionary) -> bool: return bool(row["current"])).is_empty(),
		"a game with no month played wrote an autosave")
	for i in 5:
		await _advance(host, 1)
		host.call("Autosave")
		OS.delay_msec(20)
	var mine := _autosaves(host).filter(func(row: Dictionary) -> bool: return bool(row["current"]))
	_expect(mine.size() == 3, "three autosaves expected, got %d" % mine.size())
	var months: Array = mine.map(func(row: Dictionary) -> int: return int(row["month"]))
	_expect(months == [6, 5, 4], "autosaves not taken in turn: " + str(months))
	_expect(FileAccess.get_file_as_bytes("user://saves/autosave.lcsave") == old_bytes, "the old autosave was changed")
	_expect(bool(host.call("LoadGame", "autosave").get("ok", false))
		and str(host.call("GetCampaignView").get("country", "")) == OTHER_TAG,
		"the old autosave did not load as itself")
	await _check_branches(host)
	# A damaged save is not copied over its good spare.
	host.call("SaveGame", "slot_1", "a")
	host.call("SaveGame", "slot_1", "b")
	host.call("ListSaves")  # the write runs in the background: let it land before the file is damaged
	_truncate(ProjectSettings.globalize_path("user://saves/slot_1.lcsave"))
	var spare := FileAccess.get_file_as_bytes("user://saves/slot_1.lcsave.bak")
	var listed := _find(host.call("ListSaves"), "slot_1")
	_expect(not bool(listed.get("broken", false)) and str(listed.get("label", "")) == "a", "spare not listed")
	host.call("SaveGame", "slot_1", "c")
	_expect(FileAccess.get_file_as_bytes("user://saves/slot_1.lcsave.bak") == spare, "damaged file replaced the spare")

## Loading, deleting, pausing and leaving a campaign never lose it.
func _check_branches(host: Node) -> void:
	host.call("StartNewGame", 7, OTT_TAG)  # autosaves the game being left, so clean afterwards
	_clean(host)
	_expect(not bool(host.call("SaveGame", "autosave", "button").get("ok", true)), "autosave at month 0")
	await _advance(host, 1)
	_expect(_autosaves(host).size() == 1, "no autosave after the first month")
	host.call("SaveGame", "slot_1", "month 1")
	await _advance(host, 2)
	host.notification(Node.NOTIFICATION_APPLICATION_PAUSED)
	host.notification(Node.NOTIFICATION_APPLICATION_PAUSED)
	host.call("SaveGame", "autosave", "button")
	_expect(_months(host) == [3, 1], "a pause did not save, or one month used two autosaves: " + str(_months(host)))
	# Loading the older save and playing on keeps the later game.
	host.call("LoadGame", "slot_1")
	for i in 4:
		await _advance(host, 1)
		host.notification(Node.NOTIFICATION_APPLICATION_PAUSED)
	_expect(_months(host).has(3), "playing an older save rotated the later game away: " + str(_months(host)))
	# Starting or loading another game autosaves the one being left.
	await _advance(host, 1)
	host.call("StartNewGame", 7, OTHER_TAG)
	_expect(_months(host).has(6), "a new game dropped unsaved months: " + str(_months(host)))
	await _advance(host, 2)
	host.call("LoadGame", "slot_1")
	_expect(_months(host).has(2), "loading dropped the running campaign: " + str(_months(host)))
	# Deleting the save just loaded must not leave the campaign with none.
	_clean(host)
	await _advance(host, 1)
	host.call("SaveGame", "slot_1", "only")
	for row: Dictionary in _autosaves(host):
		host.call("DeleteSave", row["slot"])
	host.call("LoadGame", "slot_1")
	host.call("DeleteSave", "slot_1")
	host.call("Autosave")
	_expect(_autosaves(host).size() == 1, "deleting the loaded save lost the campaign")

	# Going back to an earlier save keeps it, and leaving then continues from it.
	for case: String in ["same month", "earliest"]:
		host.call("StartNewGame", 7, OTT_TAG)
		_clean(host)
		for i in 3:
			await _advance(host, 1)
			host.call("Autosave")
		var slot := _slot_of(host, 3 if case == "same month" else 1)
		host.call("LoadGame", slot)
		var wanted := str(host.call("GetCoreHash"))
		host.call("LoadGame", _slot_of(host, 3))
		if case == "same month":
			_expect(bool(host.call("ApplyOrder", {"kind": "budget", "item": "tax0", "value": 40}).get("ok", false)), "order refused")
		else:
			await _advance(host, 2)
		host.call("LoadGame", slot)
		host.call("Autosave")  # the main menu
		_expect(str(host.call("GetCoreHash")) == wanted, case + ": the earlier save did not load")
		var newest: Dictionary = _autosaves(host)[0]
		host.call("LoadGame", newest["slot"])
		_expect(str(host.call("GetCoreHash")) == wanted, case + ": Continue did not return to the loaded save")

func _slot_of(host: Node, month_number: int) -> String:
	for row: Dictionary in _autosaves(host):
		if int(row["month"]) == month_number + 1:
			return row["slot"]
	_expect(false, "no autosave for month %d" % month_number)
	return ""

## Months played of every autosave, latest first.
func _months(host: Node) -> Array:
	var months: Array = _autosaves(host).map(func(row: Dictionary) -> int:
		return (int(row["year"]) - 1836) * 12 + int(row["month"]) - 1)
	months.sort()
	months.reverse()
	return months

func _autosaves(host: Node) -> Array:
	return Array(host.call("ListSaves")).filter(func(row: Dictionary) -> bool: return bool(row["auto"]))

func _check_metadata(host: Node, hash14: String, hash15: String) -> void:
	var entry := _find(host.call("ListSaves"), "slot_1")
	_expect(not entry.is_empty(), "slot_1 missing from ListSaves")
	_expect(not bool(entry.get("broken", false)), "valid slot_1 listed as broken")
	_expect(str(entry.get("label", "")) == "Ottoman 15", "slot label differs")
	_expect(int(entry.get("year", 0)) == 1837 and int(entry.get("month", 0)) == 4, "slot date differs")
	_expect(str(entry.get("player", "")) == OTT_TAG, "slot player differs")
	_expect(not str(entry.get("savedAtUtc", "")).is_empty(), "savedAtUtc is empty")
	_expect(hash14 != hash15, "two saves have the same hash")

func _check_both_broken(host: Node) -> void:
	_truncate(ProjectSettings.globalize_path("user://saves/slot_1.lcsave.bak"))
	var hash_before := str(host.call("GetCoreHash"))
	var bad: Dictionary = host.call("LoadGame", "slot_1")
	_expect(not bool(bad.get("ok", true)), "corrupt save loaded")
	_expect(str(bad.get("why", "")) == "This save cannot be read.", "wrong corrupt save message")
	_expect(str(host.call("GetCoreHash")) == hash_before, "failed load changed the campaign")
	var entry := _find(host.call("ListSaves"), "slot_1")
	_expect(bool(entry.get("broken", false)), "broken slot is not marked broken")

func _advance(host: Node, months: int) -> void:
	host.call("ClockSetSpeed", 1)
	host.call("ClockResume")
	var done := 0
	var guard := 0
	while done < months and guard < months * 20 + 40:
		guard += 1
		var step: Dictionary = host.call("ClockStep", 4.0)
		if bool(step.get("advanced", false)):
			done += 1
		if bool(step.get("card", false)):
			var view: Dictionary = step.get("view", {})
			var options: Array = view.get("decision", {}).get("opts", [])
			if not options.is_empty():
				host.call("ChooseCard", str(options[0].get("k", "")))
	_expect(done == months, "advanced %d of %d months" % [done, months])

func _truncate(path: String) -> void:
	var bytes := FileAccess.get_file_as_bytes(path)
	if bytes.is_empty():
		_expect(false, "missing file to truncate: " + path)
		return
	var file := FileAccess.open(path, FileAccess.WRITE)
	if file == null:
		_expect(false, "cannot open file to truncate: " + path)
		return
	file.store_buffer(bytes.slice(0, bytes.size() / 2))
	file.close()

func _find(saves: Array, slot: String) -> Dictionary:
	for raw in saves:
		var row: Dictionary = raw
		if str(row.get("slot", "")) == slot:
			return row
	return {}

func _clean(host: Node) -> void:
	for row: Dictionary in host.call("ListSaves"):
		host.call("DeleteSave", row["slot"])

func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)

func _fail(reason: String) -> void:
	push_error(reason)
	quit(1)
