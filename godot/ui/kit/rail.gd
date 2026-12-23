extends VBoxContainer
## The five labelled buttons on the left. The open one is filled gold.

signal picked(id: String)

const T = preload("res://ui/kit/tokens.gd")
const PARTS = preload("res://ui/kit/parts.gd")
const ICON = preload("res://ui/kit/icon.gd")
const ITEMS := [
	["nation", "Nation", "UI_RAIL_NATION"], ["economy", "Economy", "UI_RAIL_ECONOMY"],
	["army", "Army", "UI_RAIL_ARMY"], ["world", "World", "UI_RAIL_WORLD"], ["reform", "Reform", "UI_RAIL_REFORM"],
]

var _buttons := {}


func build() -> void:
	add_theme_constant_override("separation", T.RAIL_STEP - int(T.RAIL_ITEM.y))
	for item: Array in ITEMS:
		var button := PARTS.button(tr(item[2]), "Rail", item[1])
		button.custom_minimum_size = T.RAIL_ITEM
		button.toggle_mode = true
		add_child(button)
		ICON.on(button, item[0])
		# A tap asks the shell; the shell decides what is lit.
		button.pressed.connect(func():
			button.set_pressed_no_signal(not button.button_pressed)
			picked.emit(item[0]))
		_buttons[item[0]] = button


func select(id: String) -> void:
	for key: String in _buttons:
		(_buttons[key] as Button).set_pressed_no_signal(key == id)


## A short screen (640x360) closes the gaps and shrinks the items, never under the touch size.
func fit(height: float) -> void:
	var roomy := height >= ITEMS.size() * T.RAIL_STEP
	var gap := T.RAIL_STEP - int(T.RAIL_ITEM.y) if roomy else 4
	add_theme_constant_override("separation", gap)
	var item := clampf(floorf(height / ITEMS.size()) - gap, T.TOUCH, T.RAIL_ITEM.y)
	for button: Button in _buttons.values():
		button.custom_minimum_size.y = item
