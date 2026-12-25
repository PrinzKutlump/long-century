extends Control
## B610 (round 9, choice B): choose a nation from a wall of flags; the chosen one's panel and Play
## button are at the right. Screen only; the title starts the game.

signal nation_chosen(tag: String)
signal cancelled

const FLAG = preload("res://ui/nation_flag.gd")
const T = preload("res://ui/kit/tokens.gd")
const PARTS = preload("res://ui/kit/parts.gd")
const THEME = preload("res://ui/kit/theme.gd")
const SettingsStore = preload("res://ui/settings_store.gd")
const RULES = preload("res://ui/nation_rating.gd")
const MAP = preload("res://art/title/map_1836.webp")
const SUGGESTED := "OTT"
const PANEL_W := 338.0
const TILE_MIN := 150.0
const TILE_H := 52.0
const TILE_GAP := 6
const FILTERS := [["FilterAll", "NP_FILTER_ALL", "all"], ["FilterEasy", "NP_EASY", "easy"],
	["FilterMedium", "NP_MEDIUM", "medium"], ["FilterHard", "NP_HARD", "hard"]]

var _nations: Array = []  # best standing first
var _filter := "all"
var _selected_tag := ""
var _list: GridContainer
var _scroll: ScrollContainer
var _panel: PanelContainer
var _heading: Label
var _filters: HBoxContainer
var _flag: TextureRect
var _name: Label
var _kind: Label
var _figures := {}
var _traits: VBoxContainer
var _start: Button


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	theme = THEME.build(SettingsStore.font_size(T.SIZE_BODY))
	_build()
	resized.connect(_layout)
	_layout()
	_render_rows()


func show_nations(nations: Array) -> void:
	_nations = nations.duplicate()
	_nations.sort_custom(func(a: Dictionary, b: Dictionary) -> bool: return int(a.get("rank", 0)) < int(b.get("rank", 0)))
	_render_rows()


func _build() -> void:
	var picture := TextureRect.new()
	picture.texture = MAP
	picture.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	picture.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_COVERED
	_full(picture)
	var dim := ColorRect.new()
	dim.color = Color(0.024, 0.039, 0.063, 0.65)
	_full(dim)
	_heading = PARTS.label(tr("NP_TITLE"), "Title", "Heading")
	_heading.add_theme_font_size_override("font_size", 20)
	add_child(_heading)
	_filters = PARTS.row(TILE_GAP)
	add_child(_filters)
	var group := ButtonGroup.new()
	for item: Array in FILTERS:
		var button := PARTS.button(tr(item[1]), "", item[0])
		button.toggle_mode = true
		button.button_group = group
		button.button_pressed = item[2] == _filter
		button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		button.add_theme_stylebox_override("pressed", theme.get_stylebox("normal", "Primary"))
		button.add_theme_stylebox_override("hover_pressed", theme.get_stylebox("normal", "Primary"))
		button.add_theme_color_override("font_pressed_color", T.ACC_INK)
		button.add_theme_color_override("font_hover_pressed_color", T.ACC_INK)
		button.pressed.connect(_set_filter.bind(item[2]))
		_filters.add_child(button)
	_scroll = ScrollContainer.new()
	_scroll.name = "Scroll"
	_scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	_scroll.scroll_deadzone = T.TAP_SLOP
	add_child(_scroll)
	_list = GridContainer.new()
	_list.name = "List"
	_list.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_list.add_theme_constant_override("h_separation", TILE_GAP)
	_list.add_theme_constant_override("v_separation", TILE_GAP)
	_scroll.add_child(_list)
	_build_panel()


func _full(node: Control) -> void:
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	node.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(node)


func _build_panel() -> void:
	_panel = PanelContainer.new()
	_panel.name = "Panel"
	add_child(_panel)
	var body := PARTS.column(T.GAP)
	_panel.add_child(body)
	var head := PARTS.row()
	body.add_child(head)
	_flag = _flag_rect(Vector2(34, 24))
	head.add_child(_flag)
	var words := PARTS.column(0)
	head.add_child(words)
	_name = PARTS.label("", "Title", "Name")
	_name.clip_text = true
	_name.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	words.add_child(_name)
	_kind = PARTS.label("", "Muted", "Kind")
	words.add_child(_kind)
	var back := PARTS.button("×", "", "Back")
	back.add_theme_font_size_override("font_size", 20)
	back.pressed.connect(func(): cancelled.emit())
	head.add_child(back)
	var stats := PARTS.row(6)
	body.add_child(stats)
	for item: Array in [["People", "UI_PEOPLE"], ["Rank", "UI_RANK"], ["Army", "UI_ARMY"]]:
		var tile := PARTS.card("Stat" + item[0])
		var box := PARTS.column(0)
		tile.add_child(box)
		box.add_child(PARTS.label(tr(item[1]), "Muted"))
		_figures[item[0]] = PARTS.label("", "Figure", item[0] + "Value")
		box.add_child(_figures[item[0]])
		stats.add_child(tile)
	var card := PARTS.card("Traits")
	body.add_child(card)
	_traits = PARTS.column(2)
	card.add_child(_traits)
	var space := Control.new()
	space.size_flags_vertical = Control.SIZE_EXPAND_FILL
	space.mouse_filter = Control.MOUSE_FILTER_IGNORE
	body.add_child(space)
	_start = PARTS.button("", "Primary", "Start")
	_start.custom_minimum_size = Vector2(T.TOUCH, 50)
	_start.clip_text = true
	_start.pressed.connect(_confirm)
	body.add_child(_start)


## Panel at the right, the flags in the room left of it.
func _layout() -> void:
	var width := minf(PANEL_W, size.x * T.PANEL_SHARE)
	_panel.position = Vector2(size.x - width - 10.0, T.EDGE)
	_panel.size = Vector2(width, size.y - 2.0 * T.EDGE - T.PANEL_DEPTH)
	var room := size.x - width - 34.0
	_heading.position = Vector2(14, 14)
	_filters.position = Vector2(14, 56)
	_filters.size = Vector2(room, T.TOUCH)
	_scroll.position = Vector2(14, 114)
	_scroll.size = Vector2(room, size.y - 114.0 - T.EDGE)
	_list.columns = maxi(1, int((room + TILE_GAP) / (TILE_MIN + TILE_GAP)))


func _set_filter(value: String) -> void:
	_filter = value
	_render_rows()
	_scroll.scroll_vertical = 0


func _render_rows() -> void:
	if not is_instance_valid(_list):
		return
	for child in _list.get_children():
		_list.remove_child(child)
		child.queue_free()
	var group := ButtonGroup.new()
	var shown: Array = _nations.filter(func(n: Dictionary) -> bool: return _filter == "all" or RULES.difficulty(n) == _filter)
	var tags: Array = shown.map(func(n: Dictionary) -> String: return str(n.tag))
	if not tags.has(_selected_tag) and not tags.is_empty():
		_selected_tag = SUGGESTED if tags.has(SUGGESTED) else str(tags[0])
	for nation: Dictionary in shown:
		var row := _row(nation)
		row.button_group = group
		row.button_pressed = str(nation.tag) == _selected_tag
		_list.add_child(row)
	_show_panel()


func _row(nation: Dictionary) -> Button:
	var tag := str(nation.get("tag", ""))
	var button := PARTS.button("", "", "Row_" + tag)
	button.toggle_mode = true
	button.custom_minimum_size = Vector2(0, TILE_H)
	button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	var plain := THEME.well()
	var chosen := THEME.well()
	chosen.border_color = T.ACC
	chosen.border_blend = false
	chosen.set_border_width_all(2)
	for state in ["normal", "hover"]:
		button.add_theme_stylebox_override(state, plain)
	for state in ["pressed", "hover_pressed"]:
		button.add_theme_stylebox_override(state, chosen)
	var inside := PARTS.row(T.GAP)
	inside.mouse_filter = Control.MOUSE_FILTER_IGNORE
	inside.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	inside.offset_left = 8
	inside.offset_right = -6
	button.add_child(inside)
	var flag := _flag_rect(Vector2(30, 20))
	flag.texture = FLAG.texture_for(tag, "")
	inside.add_child(flag)
	var words := PARTS.column(0)
	words.alignment = BoxContainer.ALIGNMENT_CENTER
	words.mouse_filter = Control.MOUSE_FILTER_IGNORE
	inside.add_child(words)
	var title := PARTS.label(str(nation.get("name", tag)), "Small", "NationName")
	title.clip_text = true
	title.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	words.add_child(title)
	var level := RULES.difficulty(nation)
	var rating := PARTS.label(tr("NP_" + level.to_upper()), "Muted", "Rating")
	rating.add_theme_color_override("font_color", {"easy": T.GOOD, "medium": T.ACC, "hard": T.BAD}[level])
	words.add_child(rating)
	button.pressed.connect(_select.bind(tag))
	return button


func _flag_rect(box: Vector2) -> TextureRect:
	var out := TextureRect.new()
	out.custom_minimum_size = box
	out.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	out.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	out.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	out.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return out


func _select(tag: String) -> void:
	_selected_tag = tag
	_show_panel()


func _show_panel() -> void:
	var found := _nations.filter(func(n: Dictionary) -> bool: return str(n.tag) == _selected_tag)
	_start.disabled = found.is_empty()
	if found.is_empty():
		return
	var nation: Dictionary = found[0]
	var title := str(nation.get("name", _selected_tag))
	_flag.texture = FLAG.texture_for(_selected_tag, "")
	_name.text = title
	var standing := "NP_SMALLER" if bool(nation.get("civ", false)) else "NP_OLD_STATE"
	if bool(nation.get("great", false)):
		standing = "NP_GREAT"
	_kind.text = "%s · %s" % [tr(standing),
		tr("NP_" + RULES.difficulty(nation).to_upper())]
	_figures["People"].text = PARTS.people(float(nation.get("population", 0.0)))
	_figures["Rank"].text = RULES.ordinal(int(nation.get("rank", 0)))
	_figures["Army"].text = str(int(nation.get("brigades", 0)))
	for child in _traits.get_children():
		_traits.remove_child(child)
		child.queue_free()
	for line: Array in RULES.traits(nation, _nations):
		var label := PARTS.label(("+ " if line[0] else "− ") + str(line[1]), "Good" if line[0] else "Bad", "", true)
		label.add_theme_font_size_override("font_size", 13)
		_traits.add_child(label)
	_start.text = tr("NP_PLAY") % title


func _confirm() -> void:
	if not _selected_tag.is_empty():
		nation_chosen.emit(_selected_tag)
