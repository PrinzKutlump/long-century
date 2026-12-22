extends SceneTree

## PLAY6a (#2086): CampaignHost save slots, load fallback, listing, deletion and autosave.

const OTT_TAG := "OTT"
const OTHER_TAG := "SWI"
var failures: Array[String] = []

func _initialize() -> void:
	call_deferred("_run")

func _run() -> void:
	var host := root.get_node_or_null("CampaignHost")
	if host == null:
		_fail("campaign host was not started")
		return
	_clean(host)
	host.call("StartNewGame", 7, OTT_TAG)
	await _advance(host, 12)
	var autosave := _find(host.call("ListSaves"), "autosave")
	_expect(not autosave.is_empty() and not bool(autosave.get("broken", false)),
		"autosave missing after 12 months")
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
	host.call("DeleteSave", "slot_1")
	_expect(_find(host.call("ListSaves"), "slot_1").is_empty(), "DeleteSave left slot_1 listed")
	_clean(host)
	print("host_save_test: save_ms=%.2f load_ms=%.2f" % [save_ms, load_ms])
	for failure in failures:
		push_error(failure)
	print("host_save_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)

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
	for slot in ["autosave", "slot_1", "slot_2", "slot_3"]:
		host.call("DeleteSave", slot)

func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)

func _fail(reason: String) -> void:
	push_error(reason)
	quit(1)
