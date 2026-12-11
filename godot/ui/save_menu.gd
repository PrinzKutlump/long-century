class_name SaveMenu
extends VBoxContainer

## Godot save/load/autosave menu (GD25, #758). Landscape-safe with 44 px touch targets and SEC1 label checks.

signal save_requested(slot_id: String, label: String)
signal load_requested(slot_id: String)
signal delete_requested(slot_id: String)
signal autosave_requested()

const MIN_TARGET_HEIGHT := 44.0
const MAX_LABEL_LEN := 64
const DEFAULT_SLOTS: PackedStringArray = ["slot_1", "slot_2", "slot_3"]

var _status_label: Label
var _slot_list: VBoxContainer
var _label_edit: LineEdit


func _ready() -> void:
	add_theme_constant_override("separation", 8)
	_build_header()
	_slot_list = VBoxContainer.new()
	_slot_list.name = "SlotList"
	_slot_list.add_theme_constant_override("separation", 6)
	add_child(_slot_list)
	refresh_slots([])


static func sanitize_label(raw: String) -> String:
	var out := ""
	for i in range(raw.length()):
		var code := raw.unicode_at(i)
		if code >= 32 and code != 127:
			out += raw[i]
		if out.length() >= MAX_LABEL_LEN:
			break
	return out.strip_edges()


func refresh_slots(slots: Array) -> void:
	for child in _slot_list.get_children():
		child.queue_free()

	var by_id := {}
	for item in slots:
		if item is Dictionary and item.has("slot"):
			by_id[str(item["slot"])] = item

	_add_slot_row("autosave", by_id.get("autosave", {}), false)
	for slot_id in DEFAULT_SLOTS:
		_add_slot_row(slot_id, by_id.get(slot_id, {}), true)


func set_status(text: String) -> void:
	if _status_label:
		_status_label.text = text


func _build_header() -> void:
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 6)
	add_child(row)

	_label_edit = LineEdit.new()
	_label_edit.placeholder_text = "Campaign label"
	_label_edit.max_length = MAX_LABEL_LEN
	_label_edit.custom_minimum_size = Vector2(0, MIN_TARGET_HEIGHT)
	_label_edit.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	row.add_child(_label_edit)

	var auto_btn := Button.new()
	auto_btn.text = "Autosave"
	auto_btn.custom_minimum_size = Vector2(88, MIN_TARGET_HEIGHT)
	auto_btn.pressed.connect(func(): autosave_requested.emit())
	row.add_child(auto_btn)

	_status_label = Label.new()
	_status_label.text = "Saves stored offline."
	_status_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	add_child(_status_label)


func _add_slot_row(slot_id: String, meta: Dictionary, can_save: bool) -> void:
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 6)
	_slot_list.add_child(row)

	var info := Label.new()
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	info.custom_minimum_size = Vector2(0, MIN_TARGET_HEIGHT)
	if meta.is_empty():
		info.text = "%s — Empty" % slot_id
	else:
		var kb := int(ceil(float(meta.get("byteSize", 0)) / 1024.0))
		info.text = "%s — %s (%d, %d KB)" % [
			slot_id,
			str(meta.get("label", "")),
			int(meta.get("year", 1836)),
			kb,
		]
	row.add_child(info)

	if can_save:
		var save_btn := Button.new()
		save_btn.text = "Save"
		save_btn.custom_minimum_size = Vector2(64, MIN_TARGET_HEIGHT)
		save_btn.pressed.connect(func():
			var clean := sanitize_label(_label_edit.text)
			save_requested.emit(slot_id, clean)
		)
		row.add_child(save_btn)

	var load_btn := Button.new()
	load_btn.text = "Load"
	load_btn.custom_minimum_size = Vector2(64, MIN_TARGET_HEIGHT)
	load_btn.disabled = meta.is_empty()
	if load_btn.disabled:
		load_btn.tooltip_text = "No save in this slot yet."
	load_btn.pressed.connect(func(): load_requested.emit(slot_id))
	row.add_child(load_btn)

	if can_save and not meta.is_empty():
		var del_btn := Button.new()
		del_btn.text = "Del"
		del_btn.custom_minimum_size = Vector2(52, MIN_TARGET_HEIGHT)
		del_btn.pressed.connect(func(): delete_requested.emit(slot_id))
		row.add_child(del_btn)
