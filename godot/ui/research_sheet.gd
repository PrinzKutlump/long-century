extends VBoxContainer

const QUEUE_CAPACITY := 5
var exec_command: Callable


func set_campaign_view(view: Dictionary) -> void:
	for child in get_children():
		remove_child(child)
		child.queue_free()
	var nation: Dictionary = view.get("nation", {})
	var stats: Dictionary = nation.get("stat", {})
	var known: Dictionary = nation.get("tech", {})
	var queue: Array = nation.get("resQ", [])
	var current: Variant = nation.get("res")
	var banked := float(nation.get("rp", 0))
	var points := float(stats.get("rp", 0))
	var research: Dictionary = view.get("research", {})
	var techs: Array = research.get("techs", [])
	var studies: Dictionary = {}
	for tech: Dictionary in techs:
		studies[tech.id] = tech
	_add_text(self, tr("RESEARCH_TITLE"))
	_add_text(self, tr("RESEARCH_MONTHLY_POINTS") % points)
	_add_text(self, tr("RESEARCH_BANKED_POINTS") % floori(banked))
	_add_text(self, tr("RESEARCH_KNOWN_TOTAL") % [known.size(), techs.size()])
	if current == null:
		_add_text(self, tr("RESEARCH_IDLE"))
	else:
		var active: Dictionary = studies[current]
		_add_text(self, tr("RESEARCH_CURRENT") % active.name)
		_add_text(self, tr("RESEARCH_PROGRESS") % [floori(banked), int(active.cost)])
		if points > 0:
			_add_text(self, _estimate(ceili(maxf(0, active.cost - banked) / points)))
	_add_text(self, tr("RESEARCH_QUEUE") % [queue.size(), QUEUE_CAPACITY])
	for index in queue.size():
		var study: String = queue[index]
		var queued: Dictionary = studies[study]
		_add_text(self, "%d. %s · %s" % [index + 1, queued.name, tr("RESEARCH_COST") % int(queued.cost)])
		var buttons := HBoxContainer.new()
		add_child(buttons)
		_add_order(buttons, tr("RESEARCH_REMOVE"), {"kind": "researchQueue", "op": "remove", "tech": study})
		_add_order(buttons, "↑", {"kind": "researchQueue", "op": "move", "tech": study, "direction": -1},
			tr("RESEARCH_FIRST") if index == 0 else "", tr("RESEARCH_UP"))
		_add_order(buttons, "↓", {"kind": "researchQueue", "op": "move", "tech": study, "direction": 1},
			tr("RESEARCH_LAST") if index == queue.size() - 1 else "", tr("RESEARCH_DOWN"))
	var result := _add_text(self, "")
	result.name = "OrderResult"
	_add_studies(techs, queue, current, research.get("pick"), 1836 + floori(float(view.month) / 12.0))


func _estimate(months: int) -> String:
	if months == 0:
		return tr("RESEARCH_DONE_NEXT")
	if months == 1:
		return tr("RESEARCH_MONTH_LEFT")
	return tr("RESEARCH_MONTHS_LEFT") % months


func _add_studies(techs: Array, queue: Array, current: Variant, pick: Variant, year: int) -> void:
	var active_field := ""
	for tech: Dictionary in techs:
		if tech.field != active_field:
			active_field = tech.field
			_add_text(self, tr("RESEARCH_" + active_field.to_upper()))
		var status := _study_status(tech, current, year)
		var label := "%s · %d · %s" % [tech.name, int(tech.year), status]
		if tech.id == pick:
			label += " · " + tr("RESEARCH_MINISTER_PICK")
		_add_text(self, label)
		if tech.available and not tech.known and tech.id != current:
			_add_study_orders(tech.id, queue)


func _study_status(tech: Dictionary, current: Variant, year: int) -> String:
	if tech.known:
		return tr("RESEARCH_COMPLETE")
	if tech.id == current:
		return tr("RESEARCH_IN_PROGRESS")
	if tech.available:
		return tr("RESEARCH_COST") % int(tech.cost)
	return tr("RESEARCH_LATER") % maxi(year, int(tech.year) - 4)


func _add_study_orders(study: String, queue: Array) -> void:
	var buttons := HBoxContainer.new()
	add_child(buttons)
	_add_order(buttons, tr("RESEARCH_START"), {"kind": "research", "tech": study})
	var reason := ""
	if study in queue:
		reason = tr("RESEARCH_QUEUED")
	elif queue.size() >= QUEUE_CAPACITY:
		reason = tr("RESEARCH_QUEUE_FULL")
	_add_order(buttons, tr("RESEARCH_ENQUEUE"), {"kind": "researchQueue", "op": "add", "tech": study}, reason)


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
