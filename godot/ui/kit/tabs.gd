extends PanelContainer
## At most four tabs, one selected.

signal selected(id: String)

const PARTS = preload("res://ui/kit/parts.gd")
var current := ""
var _row: HBoxContainer
var _group := ButtonGroup.new()
var _buttons := {}


func _init() -> void:
	theme_type_variation = "Card"
	_row = PARTS.row(2)
	add_child(_row)


func _ready() -> void:
	var tight := get_theme_stylebox("panel").duplicate() as StyleBox
	tight.set_content_margin_all(4)
	add_theme_stylebox_override("panel", tight)


## items: [[id, caption, node_name], ...]
func setup(items: Array, start: String) -> void:
	for child in _row.get_children():
		_row.remove_child(child)
		child.queue_free()
	current = start
	_buttons.clear()
	for item: Array in items.slice(0, 4):
		var tab := PARTS.button(item[1], "Tab", item[2])
		tab.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		tab.toggle_mode = true
		tab.button_group = _group
		tab.button_pressed = item[0] == start
		tab.pressed.connect(select.bind(item[0]))
		_row.add_child(tab)
		_buttons[item[0]] = tab


func select(id: String) -> void:
	if id == current:
		return
	current = id
	if _buttons.has(id):
		(_buttons[id] as Button).button_pressed = true
	selected.emit(id)
