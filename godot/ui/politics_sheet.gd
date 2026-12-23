extends VBoxContainer
## B597: the Politics page laid out as the old JS game drew it (src/ui3.js pgPol): headpiece,
## jump pills, then folding parchment frames. Numbers and reform verdicts come from the live view.

const UI = preload("res://ui/parchment.gd")
const VIGNETTE = preload("res://art/ui/vignette_politics.svg")

const GOVERNMENTS := {
	"abs": "Absolute monarchy", "const": "Constitutional monarchy",
	"dem": "Democracy", "pres": "Presidential dictatorship",
	"prol": "Proletarian dictatorship", "fasc": "Fascist dictatorship",
}
const PARTIES := {
	"REA": "Reactionary", "CON": "Conservative", "LIB": "Liberal",
	"SOC": "Socialist", "ANL": "Anarcho-liberal", "COM": "Communist",
	"FAS": "Fascist",
}
const PARTY_COLOURS := {
	"REA": Color("#5a4636"), "CON": Color("#3f6f8f"), "LIB": Color("#d4a537"),
	"SOC": Color("#c0507a"), "ANL": Color("#8a9a5b"), "COM": Color("#8b1a1a"),
	"FAS": Color("#3a3a3a"),
}
const CITIZENSHIP := {
	"res": "Residency", "limited": "Limited citizenship", "culture": "Culture only",
}

# The nine modernisation reforms (src/modern.js MOD_REFORMS): id, name, effect, progress, cost in research points.
const MODERNISATION := [
	["army", "Army", [
		["a1", "Foreign drill instructors", "+10% infantry quality", 10, 150],
		["a2", "Arsenal and artillery school", "artillery as effective as a civilised state's", 12, 250],
		["a3", "General staff and conscription law", "mobilisation pool +20%", 13, 350],
	]],
	["economy", "Economy", [
		["e1", "Western merchants and treaty ports", "+10% trade income", 10, 150],
		["e2", "State workshops and first mill", "factories buildable at 1.5x cost", 12, 250],
		["e3", "Railway concession", "railways buildable before civilised status", 13, 350],
	]],
	["administration", "Administration", [
		["d1", "Translation bureau and new schools", "literacy growth +50%", 10, 150],
		["d2", "Land survey and tax reform", "tax collection +10%", 10, 250],
		["d3", "Codified law and ministries", "stability; unlocks constitutional reforms", 10, 350],
	]],
]

const DECISIONS := preload("res://ui/politics_decisions.gd")

var exec_command: Callable

static var _folded := {}

var _sections: Array = []
var _jumpbar: Control
var _pinned: Control
var _dialog: CanvasLayer
var _result: Label


func _ready() -> void:
	add_theme_constant_override("separation", 12)


func set_campaign_view(view: Dictionary) -> void:
	add_theme_constant_override("separation", 12)
	for child in get_children():
		remove_child(child)
		child.queue_free()
	_sections = []
	_jumpbar = null
	_pinned = null
	_dialog = null

	_add_headpiece()
	var nation: Dictionary = view.get("nation", {})
	if nation.is_empty():
		add_child(UI.label("Campaign politics are unavailable.", 16, UI.MUTED, UI.ITALIC))
		return

	var politics: Dictionary = view.get("politics", {})
	var reforms: Array = politics.get("reforms", [])
	var civilised := bool(nation.get("civ", false))
	var names: Array = [["Government", "The government"]]
	if not civilised:
		names.append(["Modern", "Modernisation"])
	names.append_array([["Decisions", "Decisions"], ["Political", "Political reforms"], ["Social", "Social reforms"], ["Movements", "Movements"]])
	_jumpbar = _jump_pills(names)
	add_child(_jumpbar)
	_result = UI.label("", 15, UI.RED, UI.ITALIC)
	_result.name = "OrderResult"
	_result.visible = false
	add_child(_result)

	_government(_frame("The government"), nation, politics)
	if not civilised:
		_modernisation(_frame("Modernisation", "%d%%" % floori(float(nation.get("modern", 0.0)) + 0.5),
			"Nine reforms in three tracks, paid in research points."), nation)
	DECISIONS.card(_frame("Decisions", DECISIONS.open_count(politics), "Each decision is a one-time choice, "
		+ "offered when its conditions are met."), politics, _order, _open_dialog, _row, _line)
	_reforms(_frame("Political reforms", "", "A reform passes when the upper house supports it (half or more), "
		+ "or when popular pressure is 1.2 or higher. After one reform the government waits a year before the next."),
		"p", politics, reforms)
	_reforms(_frame("Social reforms"), "s", politics, reforms)
	_movements(_frame("Movements", "", "People with militancy above 5 gather into movements; large ones rise in arms."),
		politics.get("movements", []))
	_pass_touches(self)


## A finger drag on anything here scrolls the page; a tap still presses a button.
func _pass_touches(node: Node) -> void:
	for child: Node in node.get_children():
		if child is Control and (child as Control).mouse_filter == Control.MOUSE_FILTER_STOP:
			(child as Control).mouse_filter = Control.MOUSE_FILTER_PASS
		if not child is CanvasLayer:
			_pass_touches(child)


func _add_headpiece() -> void:
	var head := VBoxContainer.new()
	head.name = "Headpiece"
	head.add_theme_constant_override("separation", 1)
	var vignette := TextureRect.new()
	vignette.texture = VIGNETTE
	vignette.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	vignette.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	vignette.custom_minimum_size = Vector2(96, 55)
	vignette.mouse_filter = Control.MOUSE_FILTER_IGNORE
	head.add_child(vignette)
	head.add_child(UI.smallcaps("Politics", 30, UI.RED, true))
	var sub := UI.label("Parties, reforms and the mood of the people", 16, UI.MUTED, UI.ITALIC)
	sub.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	head.add_child(sub)
	var ornament := TextureRect.new()
	ornament.texture = UI.HEADORN
	ornament.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	ornament.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	ornament.custom_minimum_size = Vector2(320, 22)
	ornament.mouse_filter = Control.MOUSE_FILTER_IGNORE
	head.add_child(ornament)
	add_child(head)


func _jump_pills(names: Array) -> Control:
	var bar := PanelContainer.new()
	bar.name = "Jumpbar"
	var backing := UI.box(UI.BG)
	bar.add_theme_stylebox_override("panel", UI.padded(backing, 6, 5))
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 6)
	bar.add_child(row)
	for index in names.size():
		var button := UI.pill(names[index][0])
		button.name = "Jump%s" % names[index][0]
		button.add_theme_font_override("font", UI.REGULAR)
		button.pressed.connect(_jump_to.bind(index))
		row.add_child(button)
	return bar


func _scroll() -> ScrollContainer:
	var node := get_parent()
	while node != null and not node is ScrollContainer:
		node = node.get_parent()
	return node as ScrollContainer


func _jump_to(index: int) -> void:
	var scroll := _scroll()
	if scroll == null or index >= _sections.size():
		return
	var frame: Control = _sections[index]
	var offset := frame.global_position.y - scroll.global_position.y + scroll.scroll_vertical
	scroll.scroll_vertical = int(offset - _jumpbar.size.y - 4)


## The jump pills stay at the top of the page once they scroll past it (.jumpbar is sticky).
func _process(_delta: float) -> void:
	var scroll := _scroll()
	if scroll == null or not is_instance_valid(_jumpbar):
		return
	var past := _jumpbar.global_position.y < scroll.global_position.y and is_visible_in_tree()
	if past and not is_instance_valid(_pinned):
		_pinned = _jump_pills(_jump_names())
		_pinned.name = "PinnedJumpbar"
		_pinned.top_level = true
		add_child(_pinned)
		_pass_touches(_pinned)
	if is_instance_valid(_pinned):
		_pinned.visible = past
		_pinned.global_position = scroll.global_position
		_pinned.size = Vector2(scroll.size.x, _jumpbar.size.y)


func _jump_names() -> Array:
	var names: Array = []
	for button in _jumpbar.get_child(0).get_children():
		names.append([(button as Button).text, ""])
	return names


## One folding parchment frame (.frame): title in red small capitals, ruled underneath.
func _frame(title: String, summary := "", info := "") -> VBoxContainer:
	var margin := MarginContainer.new()
	margin.add_theme_constant_override("margin_left", 13)
	margin.add_theme_constant_override("margin_right", 13)
	var panel := PanelContainer.new()
	panel.add_theme_stylebox_override("panel", UI.padded(UI.box(UI.PANEL, UI.LINE2, 3, 1, 8), 16, 14))
	(panel.get_theme_stylebox("panel") as StyleBox).content_margin_bottom = 24
	panel.draw.connect(UI.ornaments.bind(panel))
	var content := VBoxContainer.new()
	content.add_theme_constant_override("separation", 6)
	panel.add_child(content)
	var head := HBoxContainer.new()
	head.custom_minimum_size.y = 36
	var name_label := UI.smallcaps(title, 23, UI.RED)
	name_label.autowrap_mode = TextServer.AUTOWRAP_OFF
	name_label.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN
	name_label.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	head.add_child(name_label)
	var note := UI.label(summary, 14, UI.MUTED, UI.ITALIC, false)
	note.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	head.add_child(note)
	if info != "":
		var help := Button.new()
		help.text = "i"
		help.custom_minimum_size = Vector2(44, 36)
		help.add_theme_font_override("font", UI.BOLD)
		help.add_theme_font_size_override("font_size", 13)
		var coin := UI.box(Color.TRANSPARENT, UI.MUTED, 10)
		coin.expand_margin_left = -12
		coin.expand_margin_right = -12
		coin.expand_margin_top = -8
		coin.expand_margin_bottom = -8
		UI.style_button(help, coin, UI.MUTED)
		help.pressed.connect(_open_dialog.bind(title, info, "", Callable()))
		head.add_child(help)
	var fold := Button.new()
	fold.name = "Fold"
	fold.custom_minimum_size = Vector2(44, 36)
	var lift := StyleBoxEmpty.new()
	lift.content_margin_bottom = 10
	UI.style_button(fold, lift, UI.MUTED)
	head.add_child(fold)
	content.add_child(head)
	var rule := Control.new()
	rule.custom_minimum_size.y = 4
	rule.mouse_filter = Control.MOUSE_FILTER_IGNORE
	rule.draw.connect(func() -> void:
		for y in [0, 3]:
			rule.draw_rect(Rect2(0, y, rule.size.x, 1), Color(UI.LINE2, 0.9)))
	content.add_child(rule)
	var body := VBoxContainer.new()
	body.name = "Body"
	body.add_theme_constant_override("separation", 6)
	content.add_child(body)
	body.visible = not _folded.get(title, false)
	fold.text = "⌄" if body.visible else "›"
	fold.add_theme_font_size_override("font_size", 22)
	fold.pressed.connect(func() -> void:
		body.visible = not body.visible
		_folded[title] = not body.visible
		fold.text = "⌄" if body.visible else "›"
		panel.queue_redraw())
	margin.add_child(panel)
	add_child(margin)
	_sections.append(margin)
	return body


func _government(body: VBoxContainer, nation: Dictionary, politics: Dictionary) -> void:
	var government: String = nation["gov"]
	var party: String = nation["ideo"]
	var upper: Dictionary = politics.get("upperHouse", nation.get("uh", {}))
	var elected := int(politics.get("govElect", int(government in ["const", "dem"]))) > 0
	var grid := GridContainer.new()
	grid.columns = 2
	grid.add_theme_constant_override("h_separation", 8)
	grid.add_theme_constant_override("v_separation", 8)
	body.add_child(grid)
	_tile(grid, "Government", str(GOVERNMENTS.get(government, government)), "elected" if elected else "appointed")
	_tile(grid, "In power", "%ss" % PARTIES.get(party, party), "")
	_tile(grid, "Next election", "%d months" % int(nation["elect"]) if elected else "none",
		"the voters decide" if elected else "the sovereign decides")
	_tile(grid, "Citizenship", str(CITIZENSHIP.get(nation["cit"], nation["cit"])), "who counts as a citizen")

	var support := float(upper.get(party, 0.0))
	_gauge(body, "Support in the chamber", support, _percent(support), UI.RED if support < 0.3 else UI.TURQ, 0.5)
	var anger := float(politics.get("anger", 0.0))
	_gauge(body, "Popular anger", anger / 10.0, "%.1f of 10" % anger, UI.RED if anger >= 4 else UI.GOLD, 0.4)
	_shares(body, "Upper house", upper)
	var last: Variant = nation.get("lastVote")
	if last is Dictionary:
		_shares(body, "Last election", last)
	DECISIONS.government(body, politics, party, elected, _order)


func _tile(grid: GridContainer, key: String, value: String, detail: String) -> void:
	var panel := PanelContainer.new()
	panel.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	panel.add_theme_stylebox_override("panel", UI.padded(UI.box(UI.PANEL2, UI.LINE, 2), 12, 8))
	var column := VBoxContainer.new()
	column.add_theme_constant_override("separation", 0)
	column.add_child(UI.smallcaps(key, 15, UI.MUTED))
	column.add_child(UI.label(value, 21, UI.INK, UI.BOLD))
	if detail != "":
		column.add_child(UI.label(detail, 14, UI.MUTED, UI.ITALIC))
	panel.add_child(column)
	grid.add_child(panel)


## A gauge row (.gz): label, bar with its pass mark, number on the right.
func _gauge(body: VBoxContainer, key: String, share: float, shown: String, fill: Color, mark: float) -> void:
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 10)
	row.custom_minimum_size.y = 36
	var name_label := UI.smallcaps(key, 15, UI.MUTED)
	name_label.size_flags_horizontal = Control.SIZE_FILL
	name_label.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	name_label.custom_minimum_size.x = 147
	row.add_child(name_label)
	var bar := Control.new()
	bar.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	bar.custom_minimum_size = Vector2(40, 16)
	bar.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	bar.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var track := UI.box(Color(UI.LINE, 0.7), Color.TRANSPARENT, 4)
	var level := UI.box(fill, Color.TRANSPARENT, 4)
	bar.draw.connect(func() -> void:
		bar.draw_style_box(track, Rect2(0, 4, bar.size.x, 8))
		var width := bar.size.x * clampf(share, 0.0, 1.0)
		if width >= 1.0:
			bar.draw_style_box(level, Rect2(0, 4, width, 8))
		bar.draw_rect(Rect2(bar.size.x * mark - 1, 0, 2, 16), Color(UI.INK, 0.7)))
	row.add_child(bar)
	var number := UI.label(shown, 15, UI.INK, UI.BOLD, false)
	number.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	number.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	number.custom_minimum_size.x = 42
	row.add_child(number)
	row.name = key.to_pascal_case()
	row.set_meta("plain", "%s: %s" % [key, shown])
	body.add_child(row)


## The stacked party bar and its legend (stackBar in src/ui3.js).
func _shares(body: VBoxContainer, heading: String, shares: Dictionary) -> void:
	body.add_child(UI.smallcaps(heading, 17))
	var bar := Control.new()
	bar.custom_minimum_size.y = 12
	bar.mouse_filter = Control.MOUSE_FILTER_IGNORE
	bar.draw.connect(func() -> void:
		var left := 0.0
		for party in PARTIES:
			var width := bar.size.x * float(shares.get(party, 0.0))
			if width > bar.size.x * 0.01:
				bar.draw_rect(Rect2(left, 0, width, bar.size.y), PARTY_COLOURS[party])
				left += width
		bar.draw_rect(Rect2(Vector2.ZERO, bar.size), UI.LINE2, false, 1.0))
	body.add_child(bar)
	var order: Array = PARTIES.keys().filter(func(party): return float(shares.get(party, 0.0)) > 0.02)
	order.sort_custom(func(a, b): return float(shares[a]) > float(shares[b]))
	var legend := HFlowContainer.new()
	legend.add_theme_constant_override("h_separation", 14)
	for party: String in order:
		var entry := HBoxContainer.new()
		var dot := ColorRect.new()
		dot.color = PARTY_COLOURS[party]
		dot.custom_minimum_size = Vector2(11, 11)
		dot.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		dot.mouse_filter = Control.MOUSE_FILTER_IGNORE
		entry.add_child(dot)
		entry.add_child(UI.label("%s %s" % [PARTIES[party], _percent(shares[party])], 15, UI.INK, null, false))
		legend.add_child(entry)
	body.add_child(legend)


func _reforms(body: VBoxContainer, kind: String, politics: Dictionary, reforms: Array) -> void:
	var support := float(politics.get("support", {}).get(kind, 0.0))
	var pressure := float(politics.get("pressure", {}).get(kind, 0.0))
	_gauge(body, "Upper house support", support, _percent(support), UI.TURQ if support >= 0.5 else UI.GOLD, 0.5)
	_gauge(body, "Popular pressure", pressure / 2.0, "%.2f" % pressure, UI.TURQ if pressure >= 1.2 else UI.GOLD, 0.6)
	for reform: Dictionary in reforms:
		if str(reform.get("kind")) != kind:
			continue
		var levels: Array = reform.get("levels", [])
		var level := int(reform.get("level", 0))
		if level < 0 or level >= levels.size():
			continue
		var next := str(levels[level + 1]) if level < levels.size() - 1 else ""
		var row := _row(body, str(reform["name"]), str(levels[level]), false)
		row.name = "Reform_%s" % reform["id"]
		row.add_child(_pips(level, levels.size() - 1))
		if next != "":
			var button := UI.pill(next, bool(reform.get("can", false)))
			button.name = "Pass"
			button.size_flags_vertical = Control.SIZE_SHRINK_CENTER
			# The franchise button stays live when refused, to show the parties' stand (as before).
			if not bool(reform.get("can", false)) and str(reform["id"]) != "vote":
				UI.disable(button)
			button.pressed.connect(_ask_pass.bind(reform, next))
			row.add_child(button)
		if str(reform.get("why", "")) != "":
			body.add_child(UI.label(str(reform["why"]), 14, UI.RED, UI.ITALIC))
		_line(body)


## A ledger row (.lr): bold name, a second line, and room for pips and a button.
func _row(body: VBoxContainer, title: String, detail: String, italic := true) -> HBoxContainer:
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 8)
	row.custom_minimum_size.y = 52
	var text := VBoxContainer.new()
	text.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	text.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	text.add_theme_constant_override("separation", 0)
	text.add_child(UI.label(title, 16, UI.INK, UI.BOLD))
	var second := UI.label(detail, 14, UI.MUTED if italic else UI.INK, UI.ITALIC if italic else UI.REGULAR)
	second.name = "Detail"
	text.add_child(second)
	row.add_child(text)
	body.add_child(row)
	return row


func _line(body: VBoxContainer) -> void:
	var line := ColorRect.new()
	line.color = Color(UI.LINE2, 0.55)
	line.custom_minimum_size.y = 1
	line.mouse_filter = Control.MOUSE_FILTER_IGNORE
	body.add_child(line)


func _pips(level: int, count: int) -> Control:
	var node := Control.new()
	node.custom_minimum_size = Vector2(count * 14, 12)
	node.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	node.draw.connect(func() -> void:
		for index in count:
			var centre := Vector2(index * 14 + 6, 6)
			if index < level:
				node.draw_circle(centre, 5.5, UI.RED)
			else:
				node.draw_arc(centre, 5.0, 0, TAU, 20, UI.LINE2, 1.5, true))
	return node


func _ask_pass(reform: Dictionary, next: String) -> void:
	var concession := bool(reform.get("concession", false))
	var body := "%s: %s." % [reform["name"], next]
	if concession:
		body += " Moderates accept it if the transition grant is paid."
	if not bool(reform.get("can", false)):
		_open_dialog("Pass a reform", "%s\n%s" % [body, reform.get("why", "")], "", Callable())
		return
	var command := {"kind": "law", "reform": reform["id"]}
	if concession:
		command["concession"] = true
	_open_dialog("Pass a reform", body, "Pass", _order.bind(command))


func _modernisation(body: VBoxContainer, nation: Dictionary) -> void:
	var points := float(nation.get("rp", 0.0))
	var done: Array = nation.get("modRef", [])
	var progress := float(nation.get("modern", 0.0))
	_gauge(body, "Progress", progress / 100.0, "%d%%" % floori(progress + 0.5), UI.GOLD, 0.8)
	body.add_child(UI.label("Research points: %d" % floori(points), 16))
	body.add_child(UI.label("Westernise at 100%, or at 80% with 25% literacy. One reform every 6 months.",
		14, UI.MUTED, UI.ITALIC))
	for track: Array in MODERNISATION:
		body.add_child(UI.smallcaps(track[1], 17))
		for reform: Array in track[2]:
			var had := done.has(reform[0])
			var state := ". Done." if had else (". Not enough research points." if points < float(reform[4]) else "")
			var row := _row(body, reform[1], "%s +%d%%, %d points%s" % [reform[2], reform[3], reform[4], state])
			var button := UI.pill("Done" if had else "Enact", not had and points >= float(reform[4]))
			button.name = "Enact_%s" % reform[0]
			button.size_flags_vertical = Control.SIZE_SHRINK_CENTER
			if had or points < float(reform[4]):
				UI.disable(button)
			button.pressed.connect(_order.bind({"kind": "reform", "reform": reform[0]}))
			row.add_child(button)
			_line(body)


func _movements(body: VBoxContainer, movements: Array) -> void:
	if movements.is_empty():
		body.add_child(UI.label("No movement threatens the state.", 16, UI.MUTED, UI.ITALIC))
		return
	for movement: Dictionary in movements.slice(0, 6):
		var key: String = movement["key"]
		var suffix := key.substr(2)
		var title := "%s rebels" % {"ANL": "Anarchist", "CON": "Legitimist"}.get(suffix, PARTIES.get(suffix, suffix))
		if key.begins_with("N:"):
			title = "%s nationalists" % (suffix.left(1).to_upper() + suffix.substr(1))
		var strength: float = movement["n"]
		var people := "%dk" % floori(strength + 0.5)
		if strength >= 1000000:
			people = "%.2fbn" % (strength / 1000000)
		elif strength >= 1000:
			people = ("%.0fM" if strength >= 10000 else "%.1fM") % (strength / 1000)
		body.add_child(UI.label("%s: %s" % [title, people], 16))
		_line(body)


func _order(command: Dictionary) -> void:
	_close_dialog()
	if not exec_command.is_valid():
		_show_result(tr("UI_ORDERS_UNAVAILABLE"))
		return
	var result: Variant = exec_command.call(command)
	if result is Dictionary and not bool(result.get("ok", false)):
		_show_result(str(result.get("why", result.get("txt", tr("UI_ORDER_REFUSED")))))
	elif result is Dictionary:
		_show_result(str(result.get("txt", tr("UI_ORDER_SENT"))))
	else:
		_show_result(tr("UI_ORDER_SENT"))


func _show_result(text: String) -> void:
	if is_instance_valid(_result):
		_result.text = text
		_result.visible = true


## The confirm sheet of the old game; with no action it is the "i" explanation.
func _open_dialog(title: String, body: String, confirm: String, action: Callable) -> void:
	_close_dialog()
	var close_text := "Cancel" if action.is_valid() else tr("UI_CLOSE")
	_dialog = UI.dialog(title, body, close_text, _close_dialog, confirm, action)
	add_child(_dialog)


func _close_dialog() -> void:
	if is_instance_valid(_dialog):
		_dialog.queue_free()
		_dialog.name = "ClosingDialog"
	_dialog = null


func _percent(share: float) -> String:
	return "%d%%" % floori(share * 100.0 + 0.5)
