extends SceneTree

## B606: the Military page fits both phone sizes and each control sends its own order.

const SHELL = preload("res://ui/shell.tscn")
const SHEET = preload("res://ui/military_sheet.gd")

var failures: Array[String] = []
var sent: Array = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var host := root.get_node_or_null("CampaignHost")
	if host == null:
		push_error("campaign host was not started")
		quit(1)
		return
	host.call("StartNewGame", 7, "GBR")
	var view: Dictionary = host.call("GetCampaignView")
	for size in [Vector2i(915, 412), Vector2i(640, 360)]:
		for text_scale in [1.0, 1.25]:
			await _check_layout(view, size, text_scale)
	await _check_orders(view)
	for failure in failures:
		push_error(failure)
	print("Military and theatre sheets: %d failures" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _check_layout(view: Dictionary, size: Vector2i, text_scale: float) -> void:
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
	military.show_campaign(view)
	await process_frame
	await process_frame
	var context := "%s at %d%% text" % [size, roundi(text_scale * 100)]
	var sheet: Control = shell.get_node("Sheet")
	for control: Control in military.find_children("*", "Control", true, false):
		if control.is_visible_in_tree() and not control.top_level:
			_expect(control.get_global_rect().end.x <= sheet.get_global_rect().end.x + 1,
				context + ": overflow " + str(military.get_path_to(control)))
	for button: Button in military.find_children("*", "Button", true, false):
		if button.name.begins_with("Recruit_") or button.name.begins_with("Stance_"):
			_expect(button.size.y >= 44, context + ": small button " + button.name)
	viewport.queue_free()


func _check_orders(view: Dictionary) -> void:
	var military := SHEET.new()
	root.add_child(military)
	military.configure(func(command: Dictionary) -> Dictionary:
		sent.append(command)
		return {"ok": true, "txt": "Done."})
	military.show_campaign(view)
	await process_frame
	var theatre: String = view["menus"]["military"]["theatres"][0]["id"]
	var sea: String = view["menus"]["military"]["seas"]["rows"][0]["id"]
	_press(military, "Stance_attack")
	await process_frame
	_expect(sent.back() == {"kind": "theatre", "region": theatre, "stance": "attack"}, "stance order")
	for spec: Array in [["intensity", 2], ["priority", 0]]:
		var picker: OptionButton = military.find_child("%s_%s" % [theatre, spec[0]], true, false)
		picker.select(spec[1])
		picker.item_selected.emit(spec[1])
		await process_frame
		_expect(sent.back() == {"kind": "theatre", "region": theatre, spec[0]: float(spec[1])}, spec[0] + " order")
	_press(military, "Mission_blockade")
	await process_frame
	_expect(sent.back() == {"kind": "navmission", "region": sea, "mission": "blockade"}, "mission order")
	_press(military, "Recruit_inf")
	await process_frame
	_expect(sent.back()["kind"] == "recruit" and sent.back()["unit"] == "inf", "recruit order")
	_expect(military.find_child("OrderResult", true, false) != null, "the answer is shown")
	var bare := SHEET.new()
	root.add_child(bare)
	bare.show_campaign(view)
	await process_frame
	_expect((bare.find_child("Recruit_inf", true, false) as Button).disabled, "no order route: Recruit is greyed")
	military.queue_free()
	bare.queue_free()


func _press(page: Node, node_name: String) -> void:
	var button := page.find_child(node_name, true, false) as Button
	if button == null or button.disabled:
		failures.append(node_name + " cannot be pressed")
		return
	button.pressed.emit()


func _expect(condition: bool, detail: String) -> void:
	if not condition:
		failures.append(detail)
