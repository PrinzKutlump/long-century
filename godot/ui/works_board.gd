extends ScrollContainer
## Works basket over campaign-supplied candidates. The preview uses the same
## command-and-estimate rows as Build mode. The issuer routes through ExecCommand.

signal basket_changed(orders: Array[Dictionary])

var _rows := VBoxContainer.new()
var _basket: Array[Dictionary] = []
var _candidates: Array[Dictionary] = []
var _review_rows: Array = []
var _preview: Callable
var _exec_command: Callable
var _status := ""
var _treasury := 0.0
var _current_kind := ""


func _ready() -> void:
	horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	_rows.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	add_child(_rows)
	_render()


func configure(preview: Callable, exec_command: Callable) -> void:
	_preview = preview
	_exec_command = exec_command
	_basket.clear()
	_changed()


func set_candidates(candidates: Array[Dictionary], treasury: float) -> void:
	_candidates = candidates.duplicate(true)
	_treasury = treasury
	_review_rows.clear()
	_render()


func choose_building(kind: String) -> void:
	_current_kind = kind
	_render()


func toggle_order(candidate: Dictionary) -> void:
	var order := _identity(candidate)
	var index := _basket.find(order)
	if index >= 0:
		_basket.remove_at(index)
	elif candidate["eligible"]:
		_basket.append(order)
	_changed()


func select_eligible(target_level: int = -1) -> void:
	for candidate in _candidates:
		if candidate["building"] != _current_kind or not candidate["eligible"]:
			continue
		if target_level >= 0 and candidate["level"] >= target_level:
			continue
		var order := _identity(candidate)
		if not _basket.has(order):
			_basket.append(order)
	_changed()


func review_orders() -> void:
	if _basket.is_empty() or not _preview.is_valid():
		return
	_review_rows = _read_preview()
	_render()


func confirm_orders() -> void:
	if _review_rows.is_empty() or not _exec_command.is_valid():
		return
	var current := _read_preview()
	if current != _review_rows:
		_review_rows = current
		_status = "The estimates changed. Review them before confirming again."
		_render()
		return
	var orders := _review_rows
	_review_rows = []
	var started := 0
	var queued := 0
	var skipped := 0
	for row: Dictionary in orders:
		var command: Dictionary = row.get("command", {}).duplicate()
		if command.is_empty():
			skipped += 1
			continue
		var result: Dictionary = _exec_command.call(command)
		if not result.get("ok", false):
			skipped += 1
		elif command["kind"] == "queue":
			queued += 1
		else:
			started += 1
	_basket.clear()
	_changed("Started %d, queued %d, skipped %d" % [started, queued, skipped])


func clear_basket() -> void:
	_basket.clear()
	_changed()


func _read_preview() -> Array:
	var rows: Array = _preview.call(_basket.duplicate(true))
	return rows.duplicate(true)


func _changed(status: String = "") -> void:
	_review_rows = []
	_status = status
	basket_changed.emit(_basket.duplicate(true))
	_render()


func _render() -> void:
	for child in _rows.get_children():
		_rows.remove_child(child)
		child.queue_free()
	_label("Works")
	if not _status.is_empty():
		_label(_status)
	if not _review_rows.is_empty():
		_render_review()
		return
	var kinds := {}
	for candidate in _candidates:
		kinds[candidate["building"]] = candidate["name"]
	for kind: String in kinds:
		_button(kinds[kind], choose_building.bind(kind))
	if not _current_kind.is_empty():
		_button("Select all eligible", select_eligible)
		for candidate in _candidates:
			if candidate["building"] != _current_kind:
				continue
			var label: String = candidate["province_name"]
			var button := _button(label, toggle_order.bind(candidate))
			button.toggle_mode = true
			button.button_pressed = _basket.has(_identity(candidate))
			button.disabled = not candidate["eligible"] and not button.button_pressed
			if button.disabled:
				_label(candidate.get("reason", "Construction is unavailable here."))
	_label("%d orders in the basket" % _basket.size())
	if not _basket.is_empty():
		_button("Clear basket", clear_basket)
		if _preview.is_valid():
			_button("Review orders", review_orders)


func _render_review() -> void:
	var groups := {}
	var materials := {}
	var estimate := 0.0
	for row: Dictionary in _review_rows:
		var kind: String = row["name"]
		if not groups.has(kind):
			groups[kind] = []
		groups[kind].append(row)
		estimate += float(row.get("estimate", 0))
		var quantities: Dictionary = row.get("materials", {})
		for good: String in quantities:
			materials[good] = materials.get(good, 0) + quantities[good]
	for kind: String in groups:
		_label(kind)
		for row: Dictionary in groups[kind]:
			_label("%s · %s · Estimated £%.2f" % [row["province_name"], row["status"], row.get("estimate", 0)])
	_label("Estimated total at today's prices: £%.2f" % estimate)
	if not materials.is_empty():
		_label("Materials")
		for good: String in materials:
			_label("%s: %s" % [good, materials[good]])
	if estimate > maxf(0, _treasury) * 0.25:
		_label("This batch exceeds 25% of the treasury.")
	_label("Materials are bought as delivered, so the final bill follows the market.")
	_button("Back to basket", _close_review)
	if _exec_command.is_valid():
		_button("Confirm orders", confirm_orders)


func _close_review() -> void:
	_review_rows.clear()
	_render()


func _identity(candidate: Dictionary) -> Dictionary:
	return {"building": candidate["building"], "province": candidate["province"]}


func _label(caption: String) -> void:
	var label := Label.new()
	label.text = caption
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_rows.add_child(label)


func _button(caption: String, action: Callable) -> Button:
	var button := Button.new()
	button.text = caption
	button.custom_minimum_size.y = 44
	button.pressed.connect(action)
	_rows.add_child(button)
	return button
