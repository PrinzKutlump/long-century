extends VBoxContainer

const QUEUE_CAPACITY := 5
var exec_command: Callable


func set_campaign_view(view: Dictionary, study_names: Dictionary = {}) -> void:
	for child in get_children():
		remove_child(child)
		child.queue_free()
	var nation: Dictionary = view.get("nation", {})
	var stats: Dictionary = nation.get("stat", {})
	var known: Dictionary = nation.get("tech", {})
	var queue: Array = nation.get("resQ", [])
	var current: Variant = nation.get("res")
	_add_text(self, tr("RESEARCH_TITLE"))
	_add_text(self, tr("RESEARCH_MONTHLY_POINTS") % float(stats.get("rp", 0)))
	_add_text(self, tr("RESEARCH_BANKED_POINTS") % floori(float(nation.get("rp", 0))))
	_add_text(self, tr("RESEARCH_KNOWN") % known.size())
	if current == null:
		_add_text(self, tr("RESEARCH_IDLE"))
	else:
		_add_text(self, tr("RESEARCH_CURRENT") % study_names.get(current, current))
	_add_text(self, tr("RESEARCH_QUEUE") % [queue.size(), QUEUE_CAPACITY])
	for index in queue.size():
		var study: String = queue[index]
		_add_text(self, "%d. %s" % [index + 1, study_names.get(study, study)])
		var buttons := HBoxContainer.new()
		add_child(buttons)
		_add_order(buttons, tr("RESEARCH_REMOVE"), {"kind": "researchQueue", "op": "remove", "tech": study})
		_add_order(buttons, "↑", {"kind": "researchQueue", "op": "move", "tech": study, "direction": -1},
			tr("RESEARCH_FIRST") if index == 0 else "", tr("RESEARCH_UP"))
		_add_order(buttons, "↓", {"kind": "researchQueue", "op": "move", "tech": study, "direction": 1},
			tr("RESEARCH_LAST") if index == queue.size() - 1 else "", tr("RESEARCH_DOWN"))
	var result := _add_text(self, "")
	result.name = "OrderResult"


func _add_text(parent: Control, value: String) -> Label:
	var label := Label.new()
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.text = value
	parent.add_child(label)
	return label


func _add_order(parent: Control, caption: String, order: Dictionary, reason := "", hint := "") -> void:
	var button := Button.new()
	button.text = caption
	button.custom_minimum_size = Vector2(44, 44)
	var disabled_reason := reason if exec_command.is_valid() else tr("RESEARCH_ORDERS_UNAVAILABLE")
	button.disabled = not disabled_reason.is_empty()
	button.tooltip_text = disabled_reason if button.disabled else hint
	button.pressed.connect(_submit.bind(order))
	parent.add_child(button)


func _submit(order: Dictionary) -> void:
	# The host supplies the campaign's ExecCommand adapter and stamps the order.
	var result: Dictionary = exec_command.call(order)
	$OrderResult.text = result.get("txt", result.get("why", ""))
