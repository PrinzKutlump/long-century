extends SceneTree

const SHELL = preload("res://ui/shell.tscn")
const SHEET = preload("res://ui/military_sheet.gd")
const FIXTURE := "res://tests/fixtures/campaign_view_seed7.json"

var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var fixture: Variant = JSON.parse_string(FileAccess.get_file_as_string(FIXTURE))
	if not fixture is Dictionary or not fixture.has_all(["military", "nation", "world", "units"]):
		push_error("Expanded military campaign fixture could not be read")
		quit(1)
		return
	for size in [Vector2i(915, 412), Vector2i(640, 360)]:
		for text_scale in [1.0, 1.25]:
			await _check_layout(fixture, size, text_scale)
	for failure in failures:
		push_error(failure)
	print("Military and theatre sheets: %d failures" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _check_layout(fixture: Dictionary, size: Vector2i, text_scale: float) -> void:
	var viewport := SubViewport.new()
	viewport.size = size
	root.add_child(viewport)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	shell.theme = shell.theme.duplicate()
	shell.theme.default_font_size = roundi(shell.theme.default_font_size * text_scale)
	viewport.add_child(shell)
	shell.set_sheet_open(true)
	var military := SHEET.new()
	shell.sheet_host.add_child(military)
	military.show_campaign(fixture)
	await process_frame
	await process_frame

	var context := "%s at %d%% text" % [size, roundi(text_scale * 100)]
	var sheet: Control = shell.get_node("Sheet")
	var rows := _rows(military)
	for key in ["Infantry", "Cavalry", "Artillery", "Reserve", "Being raised", "Conscripts", "Warships"]:
		var expected: Dictionary = {"Infantry": "2", "Cavalry": "1"}
		_expect(rows.get(key) == expected.get(key, "0"), context + ": " + key)
	_expect(rows.get("Soldiers") == "11k" and rows.get("War exhaustion") == "0 of 100", context + ": soldier pool and exhaustion")
	_expect(rows.get("N. Haeseler · age 56") == "A 3 · D 0 · M 2", context + ": assigned commander")
	var theatres: VBoxContainer = military.get_child(-1)
	_expect(theatres.get_child(2).text == "Alps · 3 brigades", context + ": the player's theatre")
	_expect(_orders(theatres, sheet, context) == ["Hold", "No objective for this stance", "Normal", "Normal"], context + ": saved theatre orders")

	var wartime := fixture.duplicate(true)
	wartime["military"]["theatres"][fixture["country"]]["alps"] = {"st": "attack", "ob": "ZUR", "it": 2, "pr": 0}
	wartime["military"]["mobilization"] = {"st": 1, "ph": 0, "tk": {"ZUR": [3.0, 2.0]}}
	wartime["military"]["recq"] = [{"k": "inf", "left": {"arms": 1.2, "clothes": 2.0}}]
	wartime["world"]["wars"] = [{"att": ["OTHER"], "def": [fixture["country"]], "ws": 8.5}]
	military.show_campaign(wartime)
	await process_frame
	await process_frame
	rows = _rows(military)
	_expect(rows.get("Being raised") == "1" and rows.get("On order · inf") == "4 materials", context + ": queue")
	_expect(rows.get("At war with OTHER") == "−8", context + ": defender score")
	_expect(rows.get("Mobilization") == "Month 1 of 2" and rows.get("Away from work") == "5k", context + ": mobilization")
	_expect(_orders(military.get_child(-1), sheet, context) == ["Attack", "Switzerland", "All-out", "Low"], context + ": wartime orders")
	viewport.queue_free()


func _orders(theatres: Control, bounds: Control, context: String) -> Array[String]:
	var values: Array[String] = []
	for child: Control in theatres.get_children():
		_expect(child.get_global_rect().end.x <= bounds.get_global_rect().end.x, context + ": theatre overflow")
		if child is OptionButton:
			_expect(child.disabled and child.size.y >= 44 and not child.tooltip_text.is_empty(), context + ": theatre picker")
			values.append(child.get_item_text(child.selected))
	return values


func _rows(military: Control) -> Dictionary:
	var values := {}
	for child in military.get_children():
		if child is HBoxContainer:
			values[child.get_child(0).text] = child.get_child(1).text
	return values


func _expect(condition: bool, detail: String) -> void:
	if not condition:
		failures.append(detail)
