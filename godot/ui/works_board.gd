extends ScrollContainer
## Works basket over campaign-supplied candidates. The preview uses the same
## command-and-estimate rows as Build mode. The issuer routes through ExecCommand.

signal basket_changed(orders: Array[Dictionary])
signal province_requested(province: String)

var _rows := VBoxContainer.new()
var _basket: Array[Dictionary] = []
var _candidates: Array[Dictionary] = []
var _review_rows: Array = []
var _preview: Callable
var _exec_command: Callable
var _status := ""
var _treasury := 0.0
var _current_kind := ""
var _month := 0
var _country := ""
var _showing_orders := false
var _provinces := {}
var _construction := {}
var _recent: Array = []


func _ready() -> void:
	horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	# Inside another list (the sheet) a second scroller gets no height, so let the outer one scroll.
	var outer := get_parent()
	while outer != null:
		if outer is ScrollContainer:
			vertical_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
			break
		outer = outer.get_parent()
	_rows.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	add_child(_rows)
	_render()


func configure(preview: Callable, exec_command: Callable) -> void:
	_preview = preview
	_exec_command = exec_command
	_basket.clear()
	_changed()


## The campaign bridge exposes preview(basket) and apply(command); apply returns a fresh view.
func configure_bridge(bridge: Object) -> void:
	configure(Callable(bridge, "preview"), Callable(bridge, "apply"))


func set_candidates(candidates: Array[Dictionary], treasury: float) -> void:
	_candidates = candidates.duplicate(true)
	_treasury = treasury
	_review_rows.clear()
	_render()


func set_campaign_view(view: Dictionary) -> void:
	_country = view["country"]
	_month = int(view["month"])
	_treasury = float(view["treasury"])
	_construction = view["construction"].duplicate(true)
	var nation: Dictionary = view["nation"]
	_recent = nation.get("completedWorks", []).duplicate(true)
	_provinces.clear()
	for province: Dictionary in view["provinces"]:
		_provinces[province["id"]] = province.duplicate()
	_review_rows.clear()
	_render()


func show_orders(visible_orders: bool) -> void:
	_showing_orders = visible_orders
	_close_review()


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
	var refreshed: Dictionary = {}
	for row: Dictionary in orders:
		var command: Dictionary = row.get("command", {}).duplicate()
		if command.is_empty():
			skipped += 1
			continue
		var result: Dictionary = _exec_command.call(command)
		if result.get("view") is Dictionary:
			refreshed = result["view"]
		if not result.get("ok", false):
			skipped += 1
		elif command["kind"] == "queue":
			queued += 1
		else:
			started += 1
	_basket.clear()
	_changed("Started %d, queued %d, skipped %d" % [started, queued, skipped])
	if not refreshed.is_empty():
		set_campaign_view(refreshed)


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
	if not _construction.is_empty():
		if _showing_orders:
			_button("Plan works", show_orders.bind(false))
		else:
			_button("Orders", show_orders.bind(true))
	if not _status.is_empty():
		_label(_status)
	if _showing_orders:
		_render_orders()
		return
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


func _render_orders() -> void:
	var queue: Array = _construction.get("queue", [])
	var buildings: Dictionary = _construction.get("buildings", {})
	var ledger: Dictionary = _construction.get("ledger", {})
	var active := 0
	_label("Treasury £%.2f · %d waiting" % [_treasury, queue.size()])
	_label("Under way")
	for province: String in buildings:
		if _provinces.get(province, {}).get("owner") != _country:
			continue
		for project: Dictionary in buildings[province]:
			if project["k"] == "upg":
				continue
			active += 1
			var ledger_id: Variant = project.get("ledgerId")
			var account: Dictionary = ledger.get(str(int(ledger_id)), {}) if ledger_id != null else {}
			var caption := "Building · £%.2f paid" % account.get("paid", project.get("paid", 0))
			var costs: Dictionary = project.get("cost", {})
			if not costs.is_empty():
				var total := 0.0
				var left := 0.0
				for good: String in costs:
					total += float(costs[good])
					left += maxf(0, float(project["left"].get(good, 0)))
				if total > 0:
					caption += " · %d%%" % roundi(100 * clampf(1 - left / total, 0, 1))
			_order_province(province, project.get("b", project.get("g", project["k"])), caption)
	if active == 0:
		_label("Nothing is being built.")

	_label("Waiting in the queue")
	if queue.is_empty():
		_label("Nothing is waiting.")
	for index in queue.size():
		var order: Dictionary = queue[index]
		_order_province(order["p"], order["b"], "Waiting, place %d of %d · £0.00 paid" % [index + 1, queue.size()])
		if not _exec_command.is_valid():
			continue
		if index > 0:
			_button("Move up", _queue_command.bind({"kind": "queueMove", "id": order["id"], "direction": -1}))
		if index < queue.size() - 1:
			_button("Move down", _queue_command.bind({"kind": "queueMove", "id": order["id"], "direction": 1}))
		_button("Remove queued order", _queue_command.bind({"kind": "queueRemove", "id": order["id"]}))

	_label("Finished in the last 12 months")
	var completed := false
	for index in range(_recent.size() - 1, -1, -1):
		var work: Dictionary = _recent[index]
		if int(work["t"]) < _month - 12:
			continue
		completed = true
		var paid: float = work.get("paid", 0)
		if work.get("orderId") != null:
			for entry: Dictionary in ledger.values():
				if entry.get("orderId") == work["orderId"] and entry.get("province") == work["province"] \
						and entry.get("owner") == _country and entry.get("status") == "Completed":
					paid = entry["paid"]
					break
		_order_province(work["province"], work["kind"], "Finished · £%.2f paid" % paid)
	if not completed:
		_label("Nothing finished in the last 12 months.")


func _order_province(province: String, kind: String, detail: String) -> void:
	var title := "Railway" if kind == "rail" else kind.capitalize()
	var name: String = _provinces.get(province, {}).get("name", province)
	_button("%s in %s" % [title, name], func(): province_requested.emit(province))
	_label(detail)


func _queue_command(command: Dictionary) -> void:
	var result: Dictionary = _exec_command.call(command.duplicate())
	_status = result.get("txt", "Queue updated.") if result.get("ok") else result.get("why", "The queue could not be updated.")
	if result.get("view") is Dictionary:
		set_campaign_view(result["view"])
	else:
		_render()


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
