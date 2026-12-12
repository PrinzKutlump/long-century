extends SceneTree

const SHEET = preload("res://ui/nation_sheet.gd")
const FIXTURE := "res://tests/fixtures/campaign_view_seed7.json"
var _failures := 0


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var view: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(FIXTURE))
	for size in [Vector2i(915, 412), Vector2i(640, 360)]:
		for font_size in [16, 20]:
			await _check(view, size, font_size)
	print("Nation sheet: %d failures" % _failures)
	quit(0 if _failures == 0 else 1)


func _check(view: Dictionary, size: Vector2i, font_size: int) -> void:
	var viewport := SubViewport.new()
	viewport.size = size
	root.add_child(viewport)
	var scroll := ScrollContainer.new()
	scroll.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	viewport.add_child(scroll)
	var sheet = SHEET.new()
	sheet.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	sheet.theme = preload("res://ui/theme.tres").duplicate()
	sheet.theme.default_font_size = font_size
	sheet.set_campaign_view(view)
	scroll.add_child(sheet)
	await process_frame
	_expect(sheet.find_child("NationName", true, false).text == view.name, "Nation title follows the fixture")
	var literacy := floori(float(view.nation.stat.lit) * 100.0 + 0.5)
	_expect(sheet.find_child("Literacy", true, false).text.ends_with("%d%%" % literacy), "Literacy follows the fixture")

	var budget: Button = sheet.find_child("Budget", true, false)
	budget.pressed.emit()
	await process_frame
	var balance: Label = sheet.find_child("Balance", true, false)
	var net := float(view.nation.stat.net)
	_expect(balance.text.ends_with(("+" if net >= 0 else "−") + sheet._money(absf(net))), "Balance follows the fixture")
	var treasury: Label = sheet.find_child("Treasury", true, false)
	_expect(treasury.text.ends_with(sheet._money(float(view.treasury))), "Treasury follows the fixture")
	for tab in ["Summary", "Budget", "Aims"]:
		var button: Button = sheet.find_child(tab, true, false)
		_expect(button.size.y >= 44 and button.get_global_rect().end.x <= size.x, "Tabs fit and meet touch size")
	_expect(sheet.get_global_rect().end.x <= size.x, "Sheet fits the landscape viewport")

	var aims: Button = sheet.find_child("Aims", true, false)
	aims.pressed.emit()
	_expect(sheet.find_child("AimsUnavailable", true, false) != null, "Aims report missing data explicitly")
	viewport.queue_free()


func _expect(condition: bool, description: String) -> void:
	if not condition:
		push_error(description)
		_failures += 1
