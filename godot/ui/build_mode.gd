extends VBoxContainer
## Build selection and review. The campaign supplies the preview and command issuer.
## The issuer assigns current command serials, calls ExecCommand, and returns the queue id
## for accepted queue orders. Each preview row contains its command and estimated materials.

signal selection_changed(provinces: Array[String])
signal works_requested

var _selection: Array[String] = []
var _queued_ids: Array = []
var _project := ""
var _preview: Callable
var _exec_command: Callable
var _review: Dictionary = {}
var _title := Label.new()
var _detail := Label.new()
var _review_button := Button.new()
var _confirm_button := Button.new()
var _undo_button := Button.new()
var _clear_button := Button.new()
var _works_button := Button.new()


func _ready() -> void:
	for label in [_title, _detail]:
		label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		add_child(label)
	_add_button(_review_button, "Review orders", review_selection)
	_add_button(_confirm_button, "Confirm orders", confirm_review)
	_add_button(_undo_button, "Undo all queued", undo_queued)
	_add_button(_clear_button, "Clear selection", clear_selection)
	_add_button(_works_button, "Open Works", func(): works_requested.emit())
	_works_button.hide()
	_refresh()


func configure(preview: Callable, exec_command: Callable) -> void:
	_preview = preview
	_exec_command = exec_command
	clear_selection()


func choose_project(project: String, display_name: String) -> void:
	_project = project
	_title.text = display_name
	clear_selection()


func toggle_province(province: String, refusal: String = "") -> void:
	if _project.is_empty():
		return
	if province in _selection:
		_selection.erase(province)
	elif refusal.is_empty():
		_selection.append(province)
	else:
		_detail.text = refusal
		return
	_selection_updated()


func clear_selection() -> void:
	_selection.clear()
	_selection_updated()


func review_selection() -> void:
	if _selection.is_empty() or not _preview.is_valid():
		return
	_review = _read_preview()
	_refresh()
	_show_estimate()


func _read_preview() -> Dictionary:
	var snapshot: Dictionary = _preview.call(_project, _selection.duplicate())
	return snapshot.duplicate(true)


func _show_estimate(prefix: String = "") -> void:
	var total := 0.0
	var materials := {}
	for order: Dictionary in _review.get("orders", []):
		total += float(order.get("estimate", 0))
		var quantities: Dictionary = order.get("materials", {})
		for good: String in quantities:
			materials[good] = materials.get(good, 0.0) + float(quantities[good])

	var lines := PackedStringArray(["Estimated total at today's prices: £%.2f" % total])
	var goods := materials.keys()
	goods.sort()
	for good: String in goods:
		lines.append("%s: %s" % [good, materials[good]])
	if total > float(_review.get("treasury", INF)) * 0.25:
		lines.append("This batch exceeds 25% of the treasury.")
	lines.append("Materials are bought as delivered, so the final bill follows the market.")
	_detail.text = prefix + "\n".join(lines)


func confirm_review() -> void:
	if _review.is_empty() or not _exec_command.is_valid():
		return
	var current := _read_preview()
	if current != _review:
		_review = current
		_refresh()
		_show_estimate("Things changed since you reviewed the orders. Review the updated estimate.\n")
		return
	var orders: Array = _review.get("orders", [])
	var skipped := int(_review.get("skipped", 0))
	_review.clear()
	_queued_ids.clear()
	var started := 0
	var refusals := PackedStringArray()
	for order: Dictionary in orders:
		var command: Dictionary = order["command"].duplicate()
		var result: Dictionary = _exec_command.call(command)
		if not result.get("ok", false) and result.get("full", false) and command["kind"] == "building":
			command = order["command"].duplicate()
			command["kind"] = "queue"
			result = _exec_command.call(command)
		if not result.get("ok", false):
			skipped += 1
			refusals.append(result.get("why", "The order could not be placed."))
		elif command["kind"] == "queue":
			_queued_ids.append(result["queue_id"])
		else:
			started += 1
	clear_selection()
	_works_button.show()
	_detail.text = "Started %d, queued %d, skipped %d" % [started, _queued_ids.size(), skipped]
	if not refusals.is_empty():
		_detail.text += "\n" + "\n".join(refusals)


func undo_queued() -> void:
	if not _exec_command.is_valid():
		return
	var remaining := []
	var removed := 0
	for id in _queued_ids:
		var result: Dictionary = _exec_command.call({"kind": "queueRemove", "id": id})
		if result.get("ok", false):
			removed += 1
		else:
			remaining.append(id)
	_queued_ids = remaining
	_refresh()
	_detail.text = "Removed %d queued orders." % removed
	if not remaining.is_empty():
		_detail.text += " %d could not be removed." % remaining.size()


func _selection_updated() -> void:
	_works_button.hide()
	_review.clear()
	_refresh()
	_detail.text = "%d selected" % _selection.size()
	selection_changed.emit(_selection.duplicate())


func _refresh() -> void:
	_review_button.visible = _preview.is_valid() and not _selection.is_empty()
	_confirm_button.visible = _exec_command.is_valid() and not _review.get("orders", []).is_empty()
	_clear_button.visible = not _selection.is_empty()
	_undo_button.visible = _exec_command.is_valid() and not _queued_ids.is_empty()


func _add_button(button: Button, caption: String, action: Callable) -> void:
	button.custom_minimum_size.y = 44
	button.text = caption
	button.pressed.connect(action)
	add_child(button)
