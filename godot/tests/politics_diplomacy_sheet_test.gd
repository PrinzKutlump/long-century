extends SceneTree

const SHELL = preload("res://ui/shell.tscn")
const POLITICS_SHEET = preload("res://ui/politics_sheet.gd")
const DIPLOMACY_SHEET = preload("res://ui/diplomacy_sheet.gd")
const FIXTURE := "res://tests/fixtures/campaign_view_seed7.json"

var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var fixture: Variant = JSON.parse_string(FileAccess.get_file_as_string(FIXTURE))
	if not fixture is Dictionary:
		push_error("Campaign view fixture could not be read")
		quit(1)
		return
	for target in [Vector2i(915, 412), Vector2i(640, 360)]:
		for text_scale in [1.0, 1.25]:
			await _check_layout(target, text_scale, fixture)
	_check_stance_forwarding()
	for failure in failures:
		push_error(failure)
	print("Politics and diplomacy sheets: %d failures" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _check_layout(target: Vector2i, text_scale: float, fixture: Dictionary) -> void:
	var viewport := SubViewport.new()
	viewport.size = target
	root.add_child(viewport)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	shell.theme = shell.theme.duplicate()
	shell.theme.default_font_size = roundi(shell.theme.default_font_size * text_scale)
	viewport.add_child(shell)
	shell.set_sheet_open(true)

	var politics := POLITICS_SHEET.new()
	var diplomacy := DIPLOMACY_SHEET.new()
	shell.sheet_host.add_child(politics)
	shell.sheet_host.add_child(diplomacy)
	politics.set_campaign_view(fixture)
	diplomacy.set_campaign_view(fixture)
	await process_frame
	await process_frame

	var context := "%s at %d%% text" % [target, roundi(text_scale * 100)]
	var sheet: Control = shell.get_node("Sheet")
	for page: Control in [politics, diplomacy]:
		for label: Label in page.get_children():
			_expect(label.get_global_rect().end.x <= sheet.get_global_rect().end.x, context + ": " + label.text)
	_expect(_has_line(politics, "Next election: 39 months"), context + ": election month")
	_expect(_has_line(politics, "Support in the chamber: 39%"), context + ": chamber support")
	_expect(_has_line(politics, "Conservative: 38%"), context + ": last election share")
	_expect(_has_line(politics, "Franchise: Universal male"), context + ": franchise")
	_expect(_has_line(diplomacy, "Infamy: 0.0"), context + ": infamy")
	if fixture.has("politics"):
		_expect(_has_line(politics, "No movement threatens the state."), context + ": movements")
	if fixture.has("diplomacy"):
		_expect(_has_line(diplomacy, "NED: 4 · Their rating: 3"), context + ": two-way ratings")
		_expect(_has_line(diplomacy, "PRU: -10 · Their rating: 0"), context + ": negative relations")
		_expect(_has_line(diplomacy, "Causes for war"), context + ": causes section")
	else:
		_expect(_has_line(diplomacy, "NED: 4"), context + ": positive relations")
		_expect(_has_line(diplomacy, "PRU: -10"), context + ": negative relations")

	politics.set_campaign_view({})
	_expect(not _has_line(politics, "Next election: 39 months"), context + ": stale values")
	viewport.queue_free()


func _check_stance_forwarding() -> void:
	var diplomacy := DIPLOMACY_SHEET.new()
	var sent: Array[Dictionary] = []
	var payload := {"stance": "example", "target": "example"}
	_expect(not diplomacy.submit_stance(payload)["ok"], "missing command handler reports failure")
	diplomacy.exec_command = func(command: Dictionary) -> Dictionary:
		sent.append(command.duplicate())
		return {"ok": false, "why": "Example engine rejection"}
	var result: Dictionary = diplomacy.submit_stance(payload)
	_expect(sent == [payload], "stance reaches the command callable exactly once")
	_expect(result.get("why") == "Example engine rejection", "engine rejection is returned")
	diplomacy.free()


func _has_line(page: Control, value: String) -> bool:
	for label: Label in page.get_children():
		if label.text == value:
			return true
	return false


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
