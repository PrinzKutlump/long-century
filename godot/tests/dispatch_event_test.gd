extends SceneTree

const DISPATCH = preload("res://ui/dispatch.gd")
const CARD = preload("res://ui/event_card.gd")
const SHELL = preload("res://ui/shell.tscn")
const LIVE_DECISION := {
	"title": "The Government of India",
	"month": 274,
	"txt": "London is reviewing the institutions through which it governs India.",
	"history": "The Government of India Act transferred governing powers to the Crown.",
	"opts": [
		{"k": "fund", "label": "Fund a civilian administration", "txt": "Spend one month of national revenue."},
		{"k": "hold", "label": "Keep the existing arrangements", "txt": "Save the money."},
	],
}
var _errors: PackedStringArray = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	_check_records()
	for dimensions: Vector2i in [Vector2i(915, 412), Vector2i(640, 360)]:
		for text_scale: float in [1.0, 1.25]:
			await _check_layout(dimensions, text_scale)
	for message in _errors:
		push_error(message)
	print("Dispatch/event screens: %d failures" % _errors.size())
	quit(0 if _errors.is_empty() else 1)


func _check_records() -> void:
	var events := _load_rows("EVENTS")
	var dispatches := _load_rows("HISTORY_DISPATCHES")
	_expect(events.size() == 104, "Expected all 104 exported events")
	_expect(dispatches.size() == 79, "Expected all 79 exported dispatches")
	var card := CARD.new()
	root.add_child(card)
	for record: Dictionary in events:
		card.show_event_record(record)
		var heading := card.find_child("Heading", true, false) as Label
		_expect(heading.text == record.get("title", String(record["id"]).capitalize()), "Event title differs")
	card.free()
	var inbox := DISPATCH.new()
	root.add_child(inbox)
	inbox.show_dispatches(dispatches)
	var rows := inbox.get_children().filter(func(node: Node): return node.has_meta("dispatch_id"))
	_expect(rows.size() == dispatches.size(), "Missing dispatch rows")
	for index in rows.size():
		var dispatch: Dictionary = dispatches[index]
		_expect(rows[index].get_meta("dispatch_id") == dispatch["id"], "Dispatch order differs")
		_expect(rows[index].get_node("Title").text == dispatch["title"], "Dispatch title differs")
		_expect(rows[index].get_node("HistoricalRecord").text == dispatch["history"], "Dispatch history differs")
	inbox.free()


func _check_layout(dimensions: Vector2i, text_scale: float) -> void:
	var viewport := SubViewport.new()
	viewport.size = dimensions
	root.add_child(viewport)
	var host := SHELL.instantiate()
	host.map_scene = null
	host.theme = host.theme.duplicate()
	host.theme.default_font_size = roundi(host.theme.default_font_size * text_scale)
	viewport.add_child(host)
	host.set_sheet_open(true)
	var inbox := DISPATCH.new()
	host.sheet_host.add_child(inbox)
	inbox.show_dispatches([], LIVE_DECISION)
	var card := CARD.new()
	host.add_child(card)
	card.show_decision({})
	inbox.decision_requested.connect(func(): card.show_decision(LIVE_DECISION))
	var open_button := inbox.get_child(inbox.get_child_count() - 1) as Button
	open_button.pressed.emit()
	await process_frame
	await process_frame
	var bounds := Rect2(Vector2.ZERO, Vector2(dimensions))
	_expect(bounds.encloses(open_button.get_global_rect()), "Dispatch action overflows the viewport")
	_expect(open_button.size.y >= 44, "Dispatch action target is too small")
	_expect(card.find_child("Date", true, false).text == "November 1858", "Decision month differs")
	var panel := card.get_child(0) as PanelContainer
	var scroll := panel.get_child(0) as ScrollContainer
	_expect(card.visible and bounds.encloses(panel.get_global_rect()), "Decision card overflows the viewport")
	_expect(panel.size.y <= dimensions.y * 0.92, "Decision card exceeds 92% viewport height")
	_expect(scroll.get_v_scroll_bar().visible, "Decision card does not scroll to its actions")
	var picked: Array[String] = []
	card.choice_confirmed.connect(func(id: String): picked.append(id))
	var buttons := card.find_children("*", "Button", true, false)
	for button: Button in buttons:
		_expect(button.size.y >= 44 and button.size.x <= panel.size.x, "Decision choice target does not fit")
	var confirm: Button = buttons[2]
	_expect(confirm.disabled, "The decree can be sealed without a choice")
	buttons[1].pressed.emit()
	_expect(not confirm.disabled and picked.is_empty(), "Selecting executed the choice without confirmation")
	confirm.pressed.emit()
	_expect(picked == ["hold"], "Confirmation did not forward the choice key")
	buttons[3].pressed.emit()
	_expect(not card.visible, "The card stays open after it is laid aside")
	viewport.free()


func _load_rows(name: String) -> Array:
	var path := ProjectSettings.globalize_path("res://../data/export/%s.json" % name)
	var rows: Variant = JSON.parse_string(FileAccess.get_file_as_string(path))
	return rows if rows is Array else []


func _expect(condition: bool, message: String) -> void:
	if not condition:
		_errors.append(message)
