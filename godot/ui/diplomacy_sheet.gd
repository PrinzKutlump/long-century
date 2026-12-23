extends VBoxContainer

const STANCES := {
	"Improve relations": "improveDo", "Alliance": "ally",
	"Guarantee": "guarantee", "Build influence": "influenceDo",
}
const NO_ORDERS := "Campaign orders are unavailable."
const COAL_AT := 25.0

var exec_command: Callable
var _causes: Array = []
var _infamy := 0.0
var _target_picker: OptionButton
var _war_button: Button
var _war_reason: Label
var _war_panel: VBoxContainer


func submit_stance(command: Dictionary) -> Variant:
	if not exec_command.is_valid():
		return {"ok": false, "why": "Campaign orders are unavailable."}
	return exec_command.call(command)


func set_campaign_view(view: Dictionary) -> void:
	for child in get_children():
		remove_child(child)
		child.queue_free()

	_add_line("Diplomacy")
	var nation: Dictionary = view.get("nation", {})
	_causes = view.get("diplomacy", {}).get("casusBelli", [])
	_infamy = float(nation.get("infamy", 0.0))
	if nation.is_empty():
		_add_line("Campaign diplomacy is unavailable.")
		return

	_add_line("Infamy: %.1f of 25" % float(nation.get("infamy", 0.0)))
	var coalitions: Dictionary = view.get("world", {}).get("coalitions", {})
	var mine: Dictionary = coalitions.get(view.get("country", ""), {})
	var members: Array = mine.get("mem", [])
	if not members.is_empty():
		_add_line("A coalition of %d states stands against us." % members.size())
	_add_nations("Allies", nation.get("ally", []))
	_add_nations("At war with", nation.get("war", []))
	_add_nations("Truces", nation.get("truce", {}).keys())
	var sphere: Variant = nation.get("sphere")
	_add_line("Sphere: %s" % (sphere if sphere else "None"))

	var world: Dictionary = view.get("world", {})
	_add_war_scores(world.get("wars", []), view["country"], int(view["month"]))
	var diplomacy: Dictionary = view.get("diplomacy", {})
	if diplomacy.has("casusBelli"):
		_add_line("Causes for war")
		var causes: Array = diplomacy["casusBelli"]
		if causes.is_empty():
			_add_line("None")
		for cause: Dictionary in causes.slice(0, 12):
			_add_line("%s: %s" % [cause["t"], cause["why"]])

	_add_line("Relations")
	var relations: Dictionary = nation.get("rel", {})
	var facts: Dictionary = diplomacy.get("facts", {})
	var countries := facts.keys() if diplomacy.has("facts") else relations.keys()
	countries.sort_custom(
		func(a: String, b: String) -> bool: return relations.get(a, 0.0) > relations.get(b, 0.0))
	for country: String in countries:
		var details: Dictionary = facts.get(country, {})
		var rating := int(details.get("rel", floori(float(relations.get(country, 0.0)) + 0.5)))
		var tags: Array[String] = []
		if bool(details.get("ally", false)):
			tags.append("allied")
		if bool(details.get("weGuar", false)):
			tags.append("we guarantee")
		if bool(details.get("atWar", false)):
			tags.append("at war")
		if details.get("sphere") != null:
			tags.append("%s sphere" % details["sphere"])
		if int(details.get("truce", 0)) > 0:
			tags.append("truce")
		var line := "%s: %d" % [country, rating]
		if details.has("relBack"):
			line += " · Their rating: %d" % int(details["relBack"])
		if not tags.is_empty():
			line += " · " + ", ".join(PackedStringArray(tags))
		_add_line(line)

	var overlord: Variant = nation.get("overlord")
	for country: String in countries:
		var details: Dictionary = facts.get(country, {})
		if details.get("overlord") == view.get("country", "") or overlord == country:
			_add_subject_stances(country)
	_add_stance_actions(countries)


# The four routed stances send a diplomacy command for the chosen nation. Declare war lists the
# claims against the chosen nation, then asks for confirmation before it sends the order.
func _add_stance_actions(countries: Array) -> void:
	_add_line("Diplomatic actions")
	var row := HFlowContainer.new()
	var target := OptionButton.new()
	target.name = "StanceTarget"
	target.custom_minimum_size = Vector2(44, 44)
	target.get_popup().add_theme_constant_override("v_separation", 24)
	for country: String in countries:
		target.add_item(country)
	target.disabled = countries.is_empty()
	row.add_child(target)
	for label: String in STANCES:
		var button := _diplomacy_stance_button(label, str(STANCES[label]), target)
		button.disabled = not exec_command.is_valid() or countries.is_empty()
		if button.disabled:
			button.tooltip_text = NO_ORDERS if not exec_command.is_valid() else "No nation to address."
		row.add_child(button)
	_war_button = Button.new()
	_war_button.name = "DeclareWar"
	_war_button.text = tr("DIP_WAR_BUTTON")
	_war_button.custom_minimum_size = Vector2(44, 44)
	_war_button.pressed.connect(_on_war_pressed)
	row.add_child(_war_button)
	add_child(row)
	_target_picker = target
	target.item_selected.connect(func(_index: int) -> void: _refresh_war())
	_war_reason = _label("")
	add_child(_war_reason)
	_war_panel = VBoxContainer.new()
	add_child(_war_panel)
	_refresh_war()


func _selected_target() -> String:
	if _target_picker == null or _target_picker.item_count == 0 or _target_picker.selected < 0:
		return ""
	return _target_picker.get_item_text(_target_picker.selected)


func _claims_against(country: String) -> Array:
	var out: Array = []
	for cause: Dictionary in _causes:
		if cause.get("t") == country:
			out.append(cause)
	return out


# The button is enabled only when an order can be sent and a claim exists; otherwise the reason
# is shown as visible text under it.
func _refresh_war() -> void:
	_clear_war_panel()
	var target := _selected_target()
	var blocked := ""
	if not exec_command.is_valid():
		blocked = NO_ORDERS
	elif target.is_empty():
		blocked = tr("DIP_WAR_NO_TARGET")
	elif _claims_against(target).is_empty():
		blocked = tr("DIP_WAR_NO_CAUSE")
	_war_button.disabled = not blocked.is_empty()
	_war_reason.text = blocked
	_war_reason.visible = not blocked.is_empty()


func _on_war_pressed() -> void:
	_clear_war_panel()
	_war_panel.add_child(_label(tr("DIP_WAR_PICK")))
	for cause: Dictionary in _claims_against(_selected_target()):
		var button := Button.new()
		button.text = tr("DIP_WAR_CLAIM_ROW") % [str(cause.get("why", cause.get("k", ""))), float(cause.get("infamy", 0.0))]
		button.custom_minimum_size = Vector2(44, 44)
		button.pressed.connect(_open_confirm.bind(cause))
		_war_panel.add_child(button)
	var cancel := Button.new()
	cancel.text = tr("DIP_WAR_CANCEL")
	cancel.custom_minimum_size = Vector2(44, 44)
	cancel.pressed.connect(_refresh_war)
	_war_panel.add_child(cancel)


func _open_confirm(cause: Dictionary) -> void:
	_clear_war_panel()
	var added := float(cause.get("infamy", 0.0))
	var total := _infamy + added
	_war_panel.add_child(_label(tr("DIP_WAR_TAKE") % str(cause.get("why", cause.get("k", "")))))
	_war_panel.add_child(_label(tr("DIP_WAR_INFAMY") % [added, total]))
	if total > COAL_AT:
		_war_panel.add_child(_label(tr("DIP_WAR_COALITION")))
	var row := HBoxContainer.new()
	var confirm := Button.new()
	confirm.name = "ConfirmWar"
	confirm.text = tr("DIP_WAR_BUTTON")
	confirm.custom_minimum_size = Vector2(44, 44)
	confirm.pressed.connect(_send_war.bind(cause))
	row.add_child(confirm)
	var cancel := Button.new()
	cancel.text = tr("DIP_WAR_CANCEL")
	cancel.custom_minimum_size = Vector2(44, 44)
	cancel.pressed.connect(_refresh_war)
	row.add_child(cancel)
	_war_panel.add_child(row)


# Only Confirm sends the order; the panel is cleared first so a second press cannot send it again.
func _send_war(cause: Dictionary) -> void:
	_clear_war_panel()
	_run_stance({"kind": "declareWar", "target": cause.get("t"), "claim": cause.get("index")})


func _clear_war_panel() -> void:
	if _war_panel == null:
		return
	for child in _war_panel.get_children():
		_war_panel.remove_child(child)
		child.queue_free()


func _label(value: String) -> Label:
	var label := Label.new()
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.text = value
	return label


func _diplomacy_stance_button(label: String, action: String, target: OptionButton) -> Button:
	var button := Button.new()
	button.text = label
	button.custom_minimum_size = Vector2(44, 44)
	button.pressed.connect(func() -> void: _run_stance({
		"kind": "diplomacy", "action": action, "target": target.get_item_text(target.selected),
	}))
	return button


func _add_war_scores(wars: Array, country: String, month: int) -> void:
	for war: Dictionary in wars:
		var attackers: Array = war["att"]
		var defenders: Array = war["def"]
		if country not in attackers and country not in defenders:
			continue
		var attacks := country in attackers
		var enemies := defenders if attacks else attackers
		var score: float = float(war["ws"]) * (1 if attacks else -1)
		var line := "War with %s: score %d · %d months" % [
			", ".join(PackedStringArray(enemies)), floori(score + 0.5), month - int(war["start"]),
		]
		if war.get("july") is Dictionary:
			var wear: Dictionary = war["july"].get("wear", {})
			line += " · exhaustion %d" % floori(float(wear.get(country, 0.0)) + 0.5)
		_add_line(line)


func _add_nations(heading: String, countries: Array) -> void:
	var display := ", ".join(PackedStringArray(countries)) if not countries.is_empty() else "None"
	_add_line("%s: %s" % [heading, display])


func _add_subject_stances(country: String) -> void:
	_add_line("Terms with %s" % country)
	var row := HBoxContainer.new()
	row.add_child(_stance_button("Fiscal compact", {"kind": "subject", "target": country, "term": "compact"}))
	row.add_child(_stance_button("Independence", {"kind": "subject", "target": country, "term": "release"}))
	add_child(row)


func _stance_button(label: String, command: Dictionary) -> Button:
	var button := Button.new()
	button.text = label
	button.custom_minimum_size = Vector2(44, 44)
	button.pressed.connect(func() -> void: _run_stance(command))
	return button


func _run_stance(command: Dictionary) -> void:
	var result: Variant = submit_stance(command)
	if result is Dictionary:
		_add_line(str(result.get("txt", result.get("why", "Order sent."))))
	else:
		_add_line("Order sent.")


func _add_line(value: String) -> void:
	var label := Label.new()
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.text = value
	add_child(label)
