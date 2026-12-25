extends VBoxContainer
## The research screen. Numbers come from the published CampaignView; the campaign may
## supply live study costs and must supply the ExecCommand adapter for every order.
## GD20c (#1174): configure(preview, command), as build_mode.gd, and the JS effect previews.

const QUEUE_CAPACITY := 5
const UNIT_KEYS := {
	"eng": "RESEARCH_UNIT_ENG", "mg": "RESEARCH_UNIT_MG", "tank": "RESEARCH_UNIT_TANK",
	"steam": "RESEARCH_UNIT_STEAM", "iron": "RESEARCH_UNIT_IRON", "cru": "RESEARCH_UNIT_CRU",
	"bb": "RESEARCH_UNIT_BB", "air": "RESEARCH_UNIT_AIR",
}

var _preview: Callable
var exec_command: Callable
var _view: Dictionary = {}


## preview(tech_id) returns {"ok": true, "cost": points} from the live campaign, or an
## invalid Callable to use the published view's costs. command(order) runs ExecCommand.
func configure(preview: Callable, command: Callable) -> void:
	_preview = preview
	exec_command = command
	if not _view.is_empty():
		set_campaign_view(_view)


func set_campaign_view(view: Dictionary) -> void:
	_view = view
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
	var pick: Variant = research.get("pick")
	var studies := {}
	for tech: Dictionary in techs:
		studies[tech.id] = tech
	_add_text(self, tr("RESEARCH_TITLE"))
	_add_text(self, tr("RESEARCH_MONTHLY_POINTS") % points)
	_add_text(self, tr("RESEARCH_BANKED_POINTS") % floori(banked))
	_add_text(self, tr("RESEARCH_KNOWN_TOTAL") % [known.size(), techs.size()])
	if current == null:
		_add_text(self, tr("RESEARCH_IDLE"))
		_add_pick(pick, studies)
	else:
		var active: Dictionary = studies[current]
		var cost := _cost(active)
		_add_text(self, tr("RESEARCH_CURRENT") % active.name)
		_add_text(self, _fx_text(active))
		_add_text(self, tr("RESEARCH_PROGRESS") % [floori(banked), cost])
		if points > 0:
			_add_text(self, _estimate(ceili(maxf(0, cost - banked) / points)))
	_add_text(self, tr("RESEARCH_QUEUE") % [queue.size(), QUEUE_CAPACITY])
	for index in queue.size():
		var study: String = queue[index]
		var queued: Dictionary = studies[study]
		_add_text(self, "%d. %s · %s · %s" % [index + 1, queued.name, _fx_text(queued),
			tr("RESEARCH_COST") % _cost(queued)])
		var buttons := HBoxContainer.new()
		add_child(buttons)
		_add_order(buttons, tr("RESEARCH_REMOVE"), {"kind": "researchQueue", "op": "remove", "tech": study})
		_add_order(buttons, "↑", {"kind": "researchQueue", "op": "move", "tech": study, "direction": -1},
			tr("RESEARCH_FIRST") if index == 0 else "", tr("RESEARCH_UP"))
		_add_order(buttons, "↓", {"kind": "researchQueue", "op": "move", "tech": study, "direction": 1},
			tr("RESEARCH_LAST") if index == queue.size() - 1 else "", tr("RESEARCH_DOWN"))
	var result := _add_text(self, "")
	result.name = "OrderResult"
	_add_studies(techs, queue, current, pick, 1836 + floori(float(view.month) / 12.0))


## The idle CTA from the JS screen: start the minister's pick.
func _add_pick(pick: Variant, studies: Dictionary) -> void:
	if pick == null or not studies.has(pick) or bool(studies[pick].get("known", false)):
		return
	var row := HBoxContainer.new()
	add_child(row)
	_add_order(row, tr("RESEARCH_START_PICK") % studies[pick].name, {"kind": "research", "tech": pick})
	row.get_child(0).name = "Pick"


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
		var label := "%s · %s · %d · %s" % [tech.name, _fx_text(tech), int(tech.year),
			_study_status(tech, current, year)]
		if tech.id == pick:
			label += " · " + tr("RESEARCH_MINISTER_PICK")
		_add_text(self, label)
		if bool(tech.get("available", false)) and not bool(tech.get("known", false)) and tech.id != current:
			_add_study_orders(tech.id, queue)


func _study_status(tech: Dictionary, current: Variant, year: int) -> String:
	if bool(tech.get("known", false)):
		return tr("RESEARCH_COMPLETE")
	if tech.id == current:
		return tr("RESEARCH_IN_PROGRESS")
	if bool(tech.get("available", false)):
		return tr("RESEARCH_COST") % _cost(tech)
	return tr("RESEARCH_LATER") % maxi(year, int(tech.year) - 4)


## techFxTxt(t) from src/ui/ui4.js: the effect preview printed on every study row.
func _fx_text(tech: Dictionary) -> String:
	var parts := PackedStringArray()
	for key: String in tech.get("fx", {}):
		var value: Variant = tech.fx[key]
		if key == "unit":
			var unit_key := str(UNIT_KEYS.get(str(value), ""))
			var unit_name := tr(unit_key) if not unit_key.is_empty() else str(value)
			parts.append(tr("RESEARCH_FX_UNIT") % unit_name)
		elif key == "good":
			parts.append(tr("RESEARCH_FX_GOOD") % tr("GD20B_GOOD_" + str(value).to_upper()))
		elif key == "rail":
			parts.append(tr("RESEARCH_FX_RAIL") % int(value))
		else:
			var amount := float(value)
			var percent := str(amount * 100.0) if absf(amount) < 0.01 else str(roundi(amount * 100.0))
			parts.append("%s %s%s%%" % [_fx_label(key), "+" if amount > 0 else "", percent])
	return ", ".join(parts)


## The JS screen prints the raw effect key; the string table covers the known ones.
func _fx_label(key: String) -> String:
	var id := "RESEARCH_FX_" + key.to_upper()
	var text := tr(id)
	return key if text == id else text


## The live study cost, or the view's own techCost when the campaign supplies no preview.
func _cost(tech: Dictionary) -> int:
	if _preview.is_valid():
		var preview: Variant = _preview.call(str(tech.get("id", "")))
		if preview is Dictionary and bool((preview as Dictionary).get("ok", false)):
			return int((preview as Dictionary).get("cost", 0))
	return int(tech.get("cost", 0))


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
	button.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	button.custom_minimum_size = Vector2(44, 44)
	button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	var disabled_reason := reason if exec_command.is_valid() else tr("RESEARCH_ORDERS_UNAVAILABLE")
	button.disabled = not disabled_reason.is_empty()
	button.tooltip_text = disabled_reason if button.disabled else hint
	button.pressed.connect(_submit.bind(order))
	parent.add_child(button)


func _submit(order: Dictionary) -> void:
	# The host supplies the campaign's ExecCommand adapter and stamps the order.
	var result: Dictionary = exec_command.call(order)
	$OrderResult.text = result.get("txt", result.get("why", ""))
