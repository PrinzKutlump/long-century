extends VBoxContainer
## O6 (#2188): the national decisions and the choice of who governs, on the Laws page. A decision
## cannot be undone, so its button asks once more before it sends. The orders are the ones PR 2207
## added; politics_sheet hands in its own _send, so the answer lands on the card that asked.

const T = preload("res://ui/kit/tokens.gd")
const PARTS = preload("res://ui/kit/parts.gd")
const ENGLISH = preload("res://ui/politics_sheet.en.translation")
## The plurals of politics_sheet.PARTIES, for the "In power" line (written out here as well, because
## preloading the sheet from here would make a cycle).
const PLURALS := {
	"REA": "Reactionaries", "CON": "Conservatives", "LIB": "Liberals", "SOC": "Socialists",
	"ANL": "Anarcho-liberals", "COM": "Communists", "FAS": "Fascists",
}

var _order: Callable
var _translated := false


## politics and nation come from the published campaign view; order is politics_sheet's _send.
func setup(politics: Dictionary, nation: Dictionary, order: Callable) -> void:
	if not _translated:
		TranslationServer.add_translation(ENGLISH)
		_translated = true
	_order = order
	add_theme_constant_override("separation", T.GAP)
	add_child(PARTS.label(tr("POLITICS_NATIONAL_DECISIONS"), "", "DecisionsHead", true))
	var rows: Array = politics.get("decisions", [])
	for row: Dictionary in rows.filter(func(item: Dictionary) -> bool: return str(item.get("state")) == "ok") \
			+ rows.filter(func(item: Dictionary) -> bool: return str(item.get("state")) != "ok"):
		_card(row)
	var taken: Array = politics.get("taken", [])
	var done := PARTS.label(tr("POLITICS_ALREADY_DECIDED") % ", ".join(PackedStringArray(taken)), "", "Taken", true)
	done.visible = not taken.is_empty()
	add_child(done)
	_government(politics, nation)


## One decision: its name, what it gives and costs, and — in words on the card — why it is shut.
func _card(row: Dictionary) -> void:
	var id := str(row.get("id", ""))
	var open := str(row.get("state", "")) == "ok"
	var why := str(row.get("why", ""))
	var card := PARTS.card("Decision_" + id)
	var box := PARTS.column(T.GAP)
	card.add_child(box)
	add_child(card)
	box.add_child(PARTS.label(str(row.get("name", id)), "Small", "", true))
	box.add_child(PARTS.label(str(row.get("text", "")), "Muted", "", true))
	if not open:
		box.add_child(PARTS.label(why, "Muted", "", true))
	var line := PARTS.row(T.GAP)
	box.add_child(line)
	var decide := PARTS.button(tr("POLITICS_DECIDE"), "Primary" if open else "", "Decide_" + id,
		"" if open else why)
	decide.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	line.add_child(decide)
	if not open:
		return
	var confirm := _key(line, tr("POLITICS_CONFIRM_DECIDE"), "Primary", "Confirm_" + id)
	var later := _key(line, tr("POLITICS_NOT_NOW"), "", "NotNow_" + id)
	var answer := PARTS.label("", "", "Answer_" + id, true)
	answer.visible = false
	box.add_child(answer)
	decide.pressed.connect(func() -> void: _asking(decide, confirm, later, false))
	later.pressed.connect(func() -> void: _asking(decide, confirm, later, true))
	confirm.pressed.connect(func() -> void:
		_asking(decide, confirm, later, true)
		var result: Variant = _order.call({"kind": "decision", "id": id})
		answer.text = str(result.get("why", result.get("txt", ""))) if result is Dictionary else ""
		answer.visible = not answer.text.is_empty())


## Who governs: the party in power, then one button per party this constitution allows.
func _government(politics: Dictionary, nation: Dictionary) -> void:
	add_child(PARTS.label(tr("POLITICS_WHO_GOVERNS"), "", "GovernmentHead", true))
	var in_power := str(nation.get("ideo", ""))
	add_child(PARTS.label(tr("POLITICS_IN_POWER") % PLURALS.get(in_power, in_power), "", "InPower", true))
	var voters := int(politics.get("govElect", 0)) > 0
	var grid := GridContainer.new()
	grid.name = "Parties"
	grid.columns = 2
	grid.add_theme_constant_override("h_separation", T.GAP)
	grid.add_theme_constant_override("v_separation", T.GAP)
	grid.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	add_child(grid)
	for row: Dictionary in politics.get("parties", []):
		var id := str(row.get("id", ""))
		var button := PARTS.button(str(row.get("name", id)), "", "Party_" + id)
		button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		button.clip_text = true
		if id == in_power:
			button.theme_type_variation = "Primary"
			button.disabled = true
			button.tooltip_text = tr("POLITICS_VOTERS_DECIDE" if voters else "POLITICS_ALREADY_IN_POWER")
		elif voters:
			button.disabled = true
			button.tooltip_text = tr("POLITICS_VOTERS_DECIDE")
		else:
			button.pressed.connect(_order.bind({"kind": "government", "party": id}))
		grid.add_child(button)
	if voters:
		add_child(PARTS.label(tr("POLITICS_VOTERS_DECIDE"), "Muted", "Voters", true))


## Between "Decide" and its second asking: only the asking's Yes sends the order.
func _asking(decide: Button, confirm: Button, later: Button, asking: bool) -> void:
	decide.visible = asking
	confirm.visible = not asking
	later.visible = not asking


## One of the two keys that appear when a decision asks once more.
func _key(line: HBoxContainer, caption: String, variant: String, node_name: String) -> Button:
	var button := PARTS.button(caption, variant, node_name)
	button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	button.visible = false
	line.add_child(button)
	return button
