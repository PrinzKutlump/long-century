extends Control
## PLAY1b (#2073): New game nation picker. Screen only; the title starts the game.

signal nation_chosen(tag: String)
signal cancelled

const FLAG = preload("res://ui/nation_flag.gd")
const SUGGESTED := "OTT"
const TOUCH_SIZE := Vector2(120, 44)

var _nations: Array = []
var _filter := "all"
var _selected_tag := ""
var _list: VBoxContainer
var _start: Button
var _group: ButtonGroup

func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	_build()
	_render_rows()
func show_nations(nations: Array) -> void:
	_nations = nations
	_render_rows()
func _build() -> void:
	var background := ColorRect.new()
	background.color = Color(0.957, 0.925, 0.847)
	background.mouse_filter = Control.MOUSE_FILTER_IGNORE
	background.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(background)
	var margin := MarginContainer.new()
	margin.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	for side: String in ["left", "top", "right", "bottom"]:
		margin.add_theme_constant_override("margin_" + side, 12)
	add_child(margin)
	var page := VBoxContainer.new()
	page.add_theme_constant_override("separation", 6)
	margin.add_child(page)
	page.add_child(_label("Heading", "NP_TITLE"))
	var filters := HBoxContainer.new()
	filters.add_theme_constant_override("separation", 6)
	var group := ButtonGroup.new()
	for item: Array in [["FilterAll", "NP_FILTER_ALL", "all"], ["FilterGreat", "NP_FILTER_GREAT", "great"], ["FilterOthers", "NP_FILTER_OTHERS", "others"]]:
		var filter_button := _button(item[0], item[1])
		filter_button.toggle_mode = true
		filter_button.button_group = group
		filter_button.button_pressed = item[2] == _filter
		filter_button.custom_minimum_size = Vector2(64, 44)
		filter_button.pressed.connect(_set_filter.bind(item[2]))
		filters.add_child(filter_button)
	page.add_child(filters)
	var scroll := ScrollContainer.new()
	scroll.name = "Scroll"
	scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	scroll.size_flags_vertical = Control.SIZE_EXPAND_FILL
	page.add_child(scroll)
	_list = VBoxContainer.new()
	_list.name = "List"
	_list.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_list.add_theme_constant_override("separation", 4)
	scroll.add_child(_list)
	var actions := HBoxContainer.new()
	actions.alignment = BoxContainer.ALIGNMENT_END
	actions.add_theme_constant_override("separation", 8)
	page.add_child(actions)
	var back := _button("Back", "NP_BACK")
	back.pressed.connect(func(): cancelled.emit())
	actions.add_child(back)
	_start = _button("Start", "NP_START")
	_start.pressed.connect(_confirm)
	actions.add_child(_start)
	_update_start()
func _set_filter(value: String) -> void:
	_filter = value
	_selected_tag = ""
	_render_rows()
func _render_rows() -> void:
	for child in _list.get_children():
		_list.remove_child(child)
		child.queue_free()
	_group = ButtonGroup.new()
	var suggested: Dictionary = {}
	var rest: Array = []
	for raw in _nations:
		var nation: Dictionary = raw
		var great := bool(nation.get("great", false))
		if (_filter == "great" and not great) or (_filter == "others" and great):
			continue
		if str(nation.get("tag", "")) == SUGGESTED and suggested.is_empty():
			suggested = nation
		else:
			rest.append(nation)
	if not suggested.is_empty():
		_list.add_child(_label("SuggestedHeading", "NP_SUGGESTED"))
		_list.add_child(_row(suggested))
	for nation: Dictionary in rest:
		_list.add_child(_row(nation))
	_update_start()
func _row(nation: Dictionary) -> Button:
	var tag := str(nation.get("tag", ""))
	var button := _button("Row_" + tag, "NP_ROW")
	button.text = tr("NP_ROW") % [str(nation.get("name", tag)), _people(float(nation.get("population", 0.0))), int(nation.get("provinces", 0))]
	button.icon = FLAG.texture_for(tag, "")
	button.add_theme_constant_override("icon_max_width", 32)
	button.toggle_mode = true
	button.button_group = _group
	button.button_pressed = tag == _selected_tag
	button.alignment = HORIZONTAL_ALIGNMENT_LEFT
	button.custom_minimum_size = Vector2(0, 48)
	button.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	button.pressed.connect(_select.bind(tag))
	return button
func _people(value: float) -> String:
	if value >= 1000.0:
		var millions := value / 1000.0
		return tr("NP_PEOPLE_M") % (str(roundi(millions)) if value >= 10000.0 else "%.1f" % millions)
	return tr("NP_PEOPLE_K") % str(roundi(value))
func _label(node_name: String, key: String) -> Label:
	var label := Label.new()
	label.name = node_name
	label.text = tr(key)
	return label

func _button(node_name: String, key: String) -> Button:
	var button := Button.new()
	button.name = node_name
	button.text = tr(key)
	button.custom_minimum_size = TOUCH_SIZE
	return button

func _select(tag: String) -> void:
	_selected_tag = tag
	_update_start()

func _update_start() -> void:
	if not is_instance_valid(_start):
		return
	_start.disabled = _selected_tag.is_empty()
	_start.tooltip_text = tr("NP_START_WHY") if _start.disabled else ""
func _confirm() -> void:
	if not _selected_tag.is_empty():
		nation_chosen.emit(_selected_tag)
