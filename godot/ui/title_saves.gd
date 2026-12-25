extends Control
## "Load a saved game" on the title page: one button for each save, newest first.

signal load_requested(slot: String)
signal closed

const PARTS = preload("res://ui/kit/parts.gd")
const T = preload("res://ui/kit/tokens.gd")
const WIDTH := 420.0

var _list: VBoxContainer


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	var dim := ColorRect.new()
	dim.color = Color(0, 0, 0, 0.6)
	dim.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(dim)
	var center := CenterContainer.new()
	center.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(center)
	var panel := PanelContainer.new()
	panel.custom_minimum_size = Vector2(WIDTH, 0)
	center.add_child(panel)
	var body := PARTS.column(T.GAP)
	panel.add_child(body)
	var head := PARTS.row()
	body.add_child(head)
	var title := PARTS.label(tr("UI_LOAD_GAME"), "Title", "SavesTitle")
	title.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	head.add_child(title)
	var close := PARTS.button("×", "", "CloseSaves")
	close.add_theme_font_size_override("font_size", 20)
	close.pressed.connect(func(): closed.emit())
	head.add_child(close)
	var scroll := ScrollContainer.new()
	scroll.custom_minimum_size = Vector2(0, 250)
	scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	scroll.scroll_deadzone = T.TAP_SLOP
	body.add_child(scroll)
	_list = PARTS.column(T.GAP)
	_list.name = "SaveList"
	scroll.add_child(_list)


func show_saves(rows: Array) -> void:
	if rows.is_empty():
		_list.add_child(PARTS.label(tr("UI_LOAD_NONE"), "Muted", "NoSaves"))
	for row: Dictionary in rows:
		var slot := str(row.get("slot", ""))
		var broken := bool(row.get("broken", false))
		var kind := tr("UI_LOAD_AUTO") if bool(row.get("auto", false)) else tr("UI_LOAD_SLOT") % slot.get_slice("_", 1)
		var months := tr("UI_MONTHS_SHORT").split(" ")
		var month := months[clampi(int(row.get("month", 1)) - 1, 0, months.size() - 1)]
		var text := tr("UI_LOAD_ROW") % [kind, str(row.get("name", "")), month, int(row.get("year", 1836))]
		var button := PARTS.button(text, "", "Load_" + slot, tr("UI_LOAD_BROKEN") if broken else "")
		button.clip_text = true
		button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		button.pressed.connect(func(): load_requested.emit(slot))
		_list.add_child(button)
