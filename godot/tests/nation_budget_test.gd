extends SceneTree

## PLAY4c (#2080): tax and spending sliders on the nation sheet's Budget tab.

const SHEET = preload("res://ui/nation_sheet.gd")
const FIXTURE := "res://tests/fixtures/campaign_view_seed7.json"
var _failures := 0
var _orders: Array = []
var _refuse := false


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var view: Variant = JSON.parse_string(FileAccess.get_file_as_string(FIXTURE))
	if not view is Dictionary:
		push_error("Missing or invalid CampaignView fixture")
		quit(1)
		return
	await _check_orders(view)
	await _check_refusal(view)
	await _check_buttons(view)
	await _check_tariff(view)
	await _check_tariff_over_limit(view)
	print("Nation budget: %d failures" % _failures)
	quit(0 if _failures == 0 else 1)


func _sheet(view: Dictionary, tab: String = "Taxes") -> Control:
	var sheet := SHEET.new()
	sheet.exec_command = _record
	root.add_child(sheet)
	sheet.set_campaign_view(view)
	await process_frame
	sheet.find_child(tab, true, false).pressed.emit()
	await process_frame
	return sheet


func _record(command: Dictionary) -> Dictionary:
	_orders.append(command)
	if _refuse:
		return {"ok": false, "why": "Refused in test."}
	return {"ok": true, "txt": "Set."}


func _check_orders(view: Dictionary) -> void:
	_orders.clear()
	_refuse = false
	var sheet := await _sheet(view)
	var slider: HSlider = sheet.find_child("TaxRate0Slider", true, false)
	_expect(slider != null and slider.max_value == 100 and slider.step == 1, "Poor tax is a 0-100 slider")
	_expect(sheet.find_child("BudgetEditsUnavailable", true, false) == null, "No unavailable line when orders are routed")
	slider.value = 30
	slider.drag_started.emit()
	slider.value_changed.emit(30.0)
	_expect(_orders.is_empty(), "Dragging sends no order")
	slider.drag_ended.emit(true)
	await process_frame
	_expect(_orders.size() == 1, "Release sends exactly one order")
	if _orders.size() == 1:
		_expect(_orders[0].get("kind") == "budget" and _orders[0].get("item") == "tax0" and _orders[0].get("value") == 30, "Order is budget tax0 = 30")
	sheet.queue_free()


func _check_refusal(view: Dictionary) -> void:
	_orders.clear()
	_refuse = true
	var sheet := await _sheet(view, "Spending")
	var slider: HSlider = sheet.find_child("Spending_eduSlider", true, false)
	var old := slider.value
	slider.value = 10
	slider.drag_started.emit()
	slider.drag_ended.emit(true)
	await process_frame
	_expect(_orders.size() == 1, "Refused order was still sent once")
	_expect(slider.value == old, "Refused order restores the old value")
	_refuse = false
	sheet.queue_free()


func _check_buttons(view: Dictionary) -> void:
	_orders.clear()
	var sheet := await _sheet(view)
	var plus: Button = sheet.find_child("TaxRate1Plus", true, false)
	var minus: Button = sheet.find_child("TaxRate1Minus", true, false)
	_expect(plus.custom_minimum_size.x >= 48 and plus.custom_minimum_size.y >= 44, "Plus is at least 44x44")
	_expect(minus.custom_minimum_size.x >= 44 and minus.custom_minimum_size.y >= 44, "Minus is at least 44x44")
	plus.pressed.emit()
	await process_frame
	_expect(_orders.size() == 1 and _orders[0].get("item") == "tax1" and _orders[0].get("value") == 3, "Plus sends value +1")
	minus.pressed.emit()
	await process_frame
	_expect(_orders.size() == 2 and _orders[1].get("value") == 1, "Minus sends value -1")
	sheet.queue_free()


func _check_tariff(view: Dictionary) -> void:
	_orders.clear()
	_refuse = false
	var sheet := await _sheet(view)
	var slider: HSlider = sheet.find_child("TariffRateSlider", true, false)
	_expect(slider != null and slider.max_value == 60 and slider.step == 1, "Tariff is a 0-60 slider")
	_expect(sheet.find_child("TariffRateMinus", true, false) != null, "Tariff has a minus button")
	slider.value = 25
	slider.drag_started.emit()
	slider.drag_ended.emit(true)
	await process_frame
	_expect(_orders.size() == 1 and _orders[0].get("item") == "tariff" and _orders[0].get("value") == 25, "Release sends tariff = 25")
	sheet.queue_free()


## A tariff above its trade policy's limit: a finger on − asks for the limit; + still asks for one more.
func _check_tariff_over_limit(view: Dictionary) -> void:
	_orders.clear()
	var high: Dictionary = view.duplicate(true)
	high["nation"]["tariff"] = 0.2
	high["tariffMax"] = 15
	root.size = Vector2i(915, 412)
	var sheet := await _sheet(high)
	var list := ScrollContainer.new()  # as in the side panel, so the tariff row can be scrolled to
	list.size = Vector2(320, 400)
	root.add_child(list)
	sheet.reparent(list)
	sheet.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	for i in 3:
		await process_frame
	for name: String in ["TariffRateMinus", "TariffRatePlus"]:
		var button: Button = sheet.find_child(name, true, false)
		list.ensure_control_visible(button)
		for i in 3:
			await process_frame
		for down: bool in [true, false]:
			var touch := InputEventScreenTouch.new()
			touch.pressed = down
			touch.position = root.get_final_transform() * button.get_global_rect().get_center()
			Input.parse_input_event(touch)
			await process_frame
			await process_frame
	var sent := _orders.map(func(row: Dictionary) -> int: return int(row.get("value", -1)))
	_expect(sent == [15, 21], "Over the limit, minus asks for 15 and plus for 21, got %s" % [sent])
	list.queue_free()


func _expect(condition: bool, description: String) -> void:
	if not condition:
		push_error(description)
		_failures += 1
