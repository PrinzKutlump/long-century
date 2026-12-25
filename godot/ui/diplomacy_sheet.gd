extends VBoxContainer
## The World page, O7 (#2189): one sheet, three tabs. Standing holds infamy, the coalition and
## relations; Treaties the allies with an end-alliance button each, the subject terms and the stances;
## War the causes and the Declare war flow. The chosen tab and nations survive a redraw, and order
## answers are lines of the sheet itself, under every tab.

const TABS = preload("res://ui/kit/tabs.gd")
const ENGLISH = preload("res://ui/diplomacy_sheet.en.translation")

const STANCES := {
	"Improve relations": "improveDo", "Alliance": "ally",
	"Guarantee": "guarantee", "Build influence": "influenceDo",
}
const NO_ORDERS := "Campaign orders are unavailable."
const COAL_AT := 25.0

var exec_command: Callable
var _causes: Array = []
var _infamy := 0.0
var _war_picker: OptionButton
var _war_button: Button
var _war_reason: Label
var _war_panel: VBoxContainer
var _tab := "standing"  # kept, so a new view does not reset the chosen tab
var _into: VBoxContainer  # the tab body the next lines belong to; null for the sheet itself
var _stance_tag := ""  # the chosen nations, by tag, so a redrawn sheet keeps them
var _war_tag := ""
var _answer := ""  # the last order's answer, still on screen after a redraw
var _translated := false


func submit_stance(command: Dictionary) -> Variant:
	if not exec_command.is_valid():
		return {"ok": false, "why": "Campaign orders are unavailable."}
	return exec_command.call(command)


func set_campaign_view(view: Dictionary) -> void:
	if not _translated:  # the sheet can be built before it is in the tree, as tests do
		TranslationServer.add_translation(ENGLISH)
		_translated = true
	for child in get_children():
		remove_child(child)
		child.queue_free()
	_into = null  # the freed bodies must not catch the lines of the next view

	_add_line("Diplomacy")
	var nation: Dictionary = view.get("nation", {})
	_causes = view.get("diplomacy", {}).get("casusBelli", [])
	_infamy = float(nation.get("infamy", 0.0))
	if nation.is_empty():
		_add_line("Campaign diplomacy is unavailable.")
		return

	var tabs := TABS.new()
	tabs.name = "WorldTabs"
	tabs.setup([
		["standing", tr("DIP_TAB_STANDING"), "Tab_standing"],
		["treaties", tr("DIP_TAB_TREATIES"), "Tab_treaties"],
		["war", tr("DIP_TAB_WAR"), "Tab_war"],
	], _tab)
	tabs.selected.connect(select_tab)
	add_child(tabs)
	var bodies := {}
	for id: String in ["standing", "treaties", "war"]:
		var body := VBoxContainer.new()
		body.name = id.capitalize()
		bodies[id] = body
		add_child(body)
	select_tab(_tab)

	_into = bodies["standing"]
	_add_line("Infamy: %.1f of 25" % float(nation.get("infamy", 0.0)))
	var coalitions: Dictionary = view.get("world", {}).get("coalitions", {})
	var mine: Dictionary = coalitions.get(view.get("country", ""), {})
	var members: Array = mine.get("mem", [])
	if not members.is_empty():
		_add_line("A coalition of %d states stands against us." % members.size())
	_into = bodies["treaties"]
	_add_nations("Allies", nation.get("ally", []))
	_into = bodies["war"]
	_add_nations("At war with", nation.get("war", []))
	_into = bodies["treaties"]
	_add_nations("Truces", nation.get("truce", {}).keys())
	for tag: String in nation.get("ally", []):
		_end_alliance(tag)
	_into = bodies["standing"]
	var sphere: Variant = nation.get("sphere")
	_add_line("Sphere: %s" % (sphere if sphere else "None"))

	_into = bodies["war"]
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

	_into = bodies["standing"]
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

	_into = bodies["treaties"]
	var overlord: Variant = nation.get("overlord")
	for country: String in countries:
		var details: Dictionary = facts.get(country, {})
		if details.get("overlord") == view.get("country", "") or overlord == country:
			_add_subject_stances(country)
	_add_stance_actions(countries)
	_into = bodies["war"]
	_add_war_actions(countries)
	_into = null
	if not _answer.is_empty():
		_add_line(_answer)


## A tab press only changes which body is visible; nothing is rebuilt.
func select_tab(tab: String) -> void:
	_tab = tab
	var tabs := find_child("WorldTabs", false, false)
	if tabs != null:
		(tabs as TABS).select(_tab)
	for id: String in ["standing", "treaties", "war"]:
		var body := find_child(id.capitalize(), false, false) as VBoxContainer
		if body != null:
			body.visible = id == _tab


## The tab body being filled.
func _box() -> VBoxContainer:
	return _into if _into != null else self


## One button per ally, stating what ending costs; no ally, no button.
func _end_alliance(tag: String) -> void:
	var button := Button.new()
	button.name = "EndAlliance_" + tag
	button.text = tr("DIP_END_ALLIANCE") % tag
	button.custom_minimum_size = Vector2(48, 48)
	button.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	button.disabled = not exec_command.is_valid()
	if button.disabled:
		button.tooltip_text = NO_ORDERS
	button.pressed.connect(func() -> void: _run_stance(
		{"kind": "diplomacy", "action": "unally", "target": tag}))
	_box().add_child(button)


## Both target pickers list the same countries in the same order; the nation the player last chose
## comes back chosen, by tag and never by its place in the list.
func _fill_picker(picker: OptionButton, countries: Array, chosen: String) -> String:
	for country: String in countries:
		picker.add_item(country)
	var pick := 0
	for index in picker.item_count:
		if picker.get_item_text(index) == chosen:
			pick = index
	picker.select(pick)
	return picker.get_item_text(picker.selected) if picker.item_count > 0 else ""


# The four routed stances send a diplomacy command for the chosen nation.
func _add_stance_actions(countries: Array) -> void:
	_add_line("Diplomatic actions")
	var row := HFlowContainer.new()
	var target := OptionButton.new()
	target.name = "StanceTarget"
	target.custom_minimum_size = Vector2(44, 44)
	target.get_popup().add_theme_constant_override("v_separation", 24)
	_stance_tag = _fill_picker(target, countries, _stance_tag)
	target.disabled = countries.is_empty()
	row.add_child(target)
	for label: String in STANCES:
		var button := _diplomacy_stance_button(label, str(STANCES[label]), target)
		button.disabled = not exec_command.is_valid() or countries.is_empty()
		if button.disabled:
			button.tooltip_text = NO_ORDERS if not exec_command.is_valid() else "No nation to address."
		row.add_child(button)
	_box().add_child(row)
	target.item_selected.connect(func(index: int) -> void: _stance_tag = target.get_item_text(index))


# The War tab holds its own target picker for the Declare war flow.
func _add_war_actions(countries: Array) -> void:
	var row := HFlowContainer.new()
	var target := OptionButton.new()
	target.name = "WarTarget"
	target.custom_minimum_size = Vector2(48, 48)
	target.get_popup().add_theme_constant_override("v_separation", 24)
	_war_tag = _fill_picker(target, countries, _war_tag)
	target.disabled = countries.is_empty()
	target.item_selected.connect(func(index: int) -> void:
		_war_tag = target.get_item_text(index)
		_refresh_war())
	row.add_child(target)
	_war_picker = target
	_war_button = Button.new()
	_war_button.name = "DeclareWar"
	_war_button.text = tr("DIP_WAR_BUTTON")
	_war_button.custom_minimum_size = Vector2(44, 44)
	_war_button.pressed.connect(_on_war_pressed)
	row.add_child(_war_button)
	_box().add_child(row)
	_war_reason = _label("")
	_box().add_child(_war_reason)
	_war_panel = VBoxContainer.new()
	_box().add_child(_war_panel)
	_refresh_war()


func _selected_target() -> String:
	if _war_picker == null or _war_picker.item_count == 0 or _war_picker.selected < 0:
		return ""
	return _war_picker.get_item_text(_war_picker.selected)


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
	_war_panel.add_child(_label(tr("DIP_INFAMY_IF") % [_infamy, added]))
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
	_box().add_child(row)


func _stance_button(label: String, command: Dictionary) -> Button:
	var button := Button.new()
	button.text = label
	button.custom_minimum_size = Vector2(44, 44)
	button.pressed.connect(func() -> void: _run_stance(command))
	return button


func _run_stance(command: Dictionary) -> void:
	var result: Variant = submit_stance(command)
	var said := "Order sent."
	if result is Dictionary:
		said = str(result.get("txt", result.get("why", "Order sent.")))
	_answer = said
	_add_line(said)


func _add_line(value: String) -> void:
	_box().add_child(_label(value))
