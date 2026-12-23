extends VBoxContainer
## PLAY1b (#2073), old look (B608): the nation cards under the title page, as src/ui5.js showStart.
## A tap on a card starts that nation. The title page owns the scroll and the difficulty pills.

signal nation_chosen(tag: String)

const LOOK = preload("res://ui/parchment.gd")
const FLAG = preload("res://ui/nation_flag.gd")
const GAP := 10
const TWO_COLUMNS_FROM := 700.0
## Difficulty that does not follow from rank (DIFFO in src/ui5.js). Data, not a rule per nation.
const DIFFICULTY := {"RUS": "medium", "AUS": "medium", "OTT": "hard", "CHI": "hard", "JAP": "medium", "EGY": "hard"}
const DIF_COLOR := {"easy": LOOK.TURQ, "medium": LOOK.GOLD, "hard": LOOK.RED}
const SECTIONS := [["great", "NP_GREAT"], ["secondary", "NP_SECONDARY"], ["rest", "NP_REST"]]

var page_width := 893.0
var _nations: Array = []
var _filter := "all"


func _ready() -> void:
	add_theme_constant_override("separation", GAP)
	_render()


func show_nations(nations: Array) -> void:
	_nations = nations
	_render()


func set_filter(value: String) -> void:
	_filter = value
	_render()


static func difficulty(nation: Dictionary) -> String:
	var fixed := str(DIFFICULTY.get(str(nation.get("tag", "")), ""))
	if not fixed.is_empty():
		return fixed
	var rank := int(nation.get("rank", 99))
	if rank <= 6:
		return "easy"
	return "medium" if rank <= 31 and (bool(nation.get("civ", false)) or rank <= 10) else "hard"


func _render() -> void:
	if not is_inside_tree():
		return
	for child in get_children():
		remove_child(child)
		child.queue_free()
	var ordered := _nations.duplicate()
	ordered.sort_custom(func(a, b): return int(a.get("rank", 0)) < int(b.get("rank", 0)))
	var columns := 2 if page_width >= TWO_COLUMNS_FROM else 1
	var card_width := floorf((page_width - GAP * (columns - 1)) / columns)
	for section: Array in SECTIONS:
		var members := ordered.filter(_shown.bind(section[0]))
		if members.is_empty():
			continue
		add_child(_heading(section[0], tr(section[1])))
		var grid := GridContainer.new()
		grid.columns = columns
		grid.add_theme_constant_override("h_separation", GAP)
		grid.add_theme_constant_override("v_separation", GAP)
		add_child(grid)
		for nation: Dictionary in members:
			grid.add_child(_card(nation, card_width))


func _shown(nation: Dictionary, section: String) -> bool:
	return _section(nation) == section and (_filter == "all" or difficulty(nation) == _filter)


func _section(nation: Dictionary) -> String:
	if bool(nation.get("great", false)):
		return "great"
	return "secondary" if bool(nation.get("secondary", false)) else "rest"


func _heading(id: String, text: String) -> Control:
	var head := LOOK.smallcaps(text, 21, LOOK.RED)
	head.name = "Section_" + id
	head.custom_minimum_size.y = 32
	head.draw.connect(func(): head.draw_line(Vector2(0, head.size.y - 1), Vector2(head.size.x, head.size.y - 1), LOOK.LINE2, 1.0))
	return head


func _card(nation: Dictionary, width: float) -> PanelContainer:
	var tag := str(nation.get("tag", ""))
	var card := PanelContainer.new()
	card.name = "Card_" + tag
	card.custom_minimum_size.x = width
	var radius := 12 if width < page_width else 3
	card.add_theme_stylebox_override("panel", LOOK.padded(LOOK.box(LOOK.PANEL, LOOK.LINE2, radius, 1, 4), 14, 11))
	var inner := LOOK.box(Color.TRANSPARENT, Color(LOOK.LINE2, 0.55), maxi(radius - 3, 0))
	inner.draw_center = false
	card.draw.connect(func(): card.draw_style_box(inner, Rect2(Vector2(4, 4), card.size - Vector2(8, 8))))
	var column := VBoxContainer.new()
	column.add_theme_constant_override("separation", 7)
	column.mouse_filter = Control.MOUSE_FILTER_IGNORE
	card.add_child(column)
	column.add_child(_card_head(nation))
	column.add_child(_figures(nation))
	var blurb := LOOK.label(_situation(nation), 15)
	blurb.name = "Blurb"
	blurb.custom_minimum_size.x = width - 28
	column.add_child(blurb)
	var hit := Button.new()
	hit.name = "Row_" + tag
	LOOK.style_button(hit, StyleBoxEmpty.new(), LOOK.INK, LOOK.box(Color(LOOK.GOLD, 0.14), Color.TRANSPARENT, radius))
	hit.add_theme_stylebox_override("hover", StyleBoxEmpty.new())
	hit.pressed.connect(func(): nation_chosen.emit(tag))
	card.add_child(hit)
	return card


func _card_head(nation: Dictionary) -> HBoxContainer:
	var head := HBoxContainer.new()
	head.add_theme_constant_override("separation", 11)
	head.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var flag := TextureRect.new()
	flag.name = "Flag"
	flag.texture = FLAG.texture_for(str(nation.get("tag", "")))
	flag.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	flag.custom_minimum_size = Vector2(48, 32)
	flag.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	flag.mouse_filter = Control.MOUSE_FILTER_IGNORE
	head.add_child(flag)
	var names := VBoxContainer.new()
	names.add_theme_constant_override("separation", 0)
	names.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	names.mouse_filter = Control.MOUSE_FILTER_IGNORE
	head.add_child(names)
	names.add_child(LOOK.smallcaps(str(nation.get("name", "")), 20))
	var government := str(nation.get("government", ""))
	if not bool(nation.get("civ", false)):
		government = tr("NP_UNRECOGNIZED") % government
	names.add_child(LOOK.label(government, 14, LOOK.MUTED, LOOK.ITALIC))
	var level := difficulty(nation)
	var badge := PanelContainer.new()
	badge.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	badge.mouse_filter = Control.MOUSE_FILTER_IGNORE
	badge.add_theme_stylebox_override("panel", LOOK.padded(LOOK.box(Color(LOOK.PANEL, 0.0), DIF_COLOR[level], 999), 10, 0))
	var word := LOOK.smallcaps(tr("NP_" + level.to_upper()), 14, DIF_COLOR[level], true)
	word.name = "Difficulty"
	word.custom_minimum_size.x = 6.0 + 9.0 * word.get_meta("plain").length()
	badge.add_child(word)
	head.add_child(badge)
	return head


func _figures(nation: Dictionary) -> HBoxContainer:
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 6)
	row.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var lands := int(nation.get("provinces", 0))
	for item: Array in [["NP_PEOPLE", _people(float(nation.get("population", 0.0)))],
			["NP_RANK", _ordinal(int(nation.get("rank", 0)))],
			["NP_LANDS", tr("NP_PROVINCES" if lands > 1 else "NP_PROVINCE") % lands]]:
		var cell := VBoxContainer.new()
		cell.add_theme_constant_override("separation", 0)
		cell.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		cell.size_flags_stretch_ratio = 1.0
		cell.mouse_filter = Control.MOUSE_FILTER_IGNORE
		var rule := ColorRect.new()
		rule.color = LOOK.LINE
		rule.custom_minimum_size.y = 1
		rule.mouse_filter = Control.MOUSE_FILTER_IGNORE
		cell.add_child(rule)
		cell.add_child(LOOK.smallcaps(tr(item[0]), 13, LOOK.MUTED))
		cell.add_child(LOOK.label(item[1], 16, LOOK.INK, LOOK.BOLD, false))
		row.add_child(cell)
	return row


func _situation(nation: Dictionary) -> String:
	var key := "NP_SITU_" + str(nation.get("tag", ""))
	if tr(key) != key:
		return tr(key)
	if not bool(nation.get("civ", false)):
		return tr("NP_SITU_UNCIV")
	return tr("NP_SITU_SMALL" if float(nation.get("population", 0.0)) < 3000.0 else "NP_SITU_MIDDLE")


## ppl() in the old game; the value is in thousands.
static func _people(k: float) -> String:
	if k >= 1000000.0:
		return "%.2fbn" % (k / 1000000.0)
	if k >= 1000.0:
		return ("%.0fM" if k >= 10000.0 else "%.1fM") % (k / 1000.0)
	return "%dk" % roundi(k)


static func _ordinal(n: int) -> String:
	var tail := "th"
	if n % 100 < 11 or n % 100 > 13:
		tail = ["th", "st", "nd", "rd", "th", "th", "th", "th", "th", "th"][n % 10]
	return "%d%s" % [n, tail]
