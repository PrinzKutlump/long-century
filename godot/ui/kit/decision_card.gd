extends PanelContainer
## The centred decision card: picture left, text and choices right, effect chips under each choice.
## Choices are updated only by show_card, so a button is never replaced under a finger.

signal chosen(id: String)

const T = preload("res://ui/kit/tokens.gd")
const PARTS = preload("res://ui/kit/parts.gd")
const SIZE := Vector2(660, 368)
const PICTURE_W := 232.0

var picture: TextureRect
var _title: Label
var _text: Label
var _choices: VBoxContainer


func _init() -> void:
	var row := PARTS.row(T.PAD)
	add_child(row)
	picture = TextureRect.new()
	picture.custom_minimum_size = Vector2(PICTURE_W, 0)
	picture.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	picture.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_COVERED
	row.add_child(picture)
	var scroll := ScrollContainer.new()
	scroll.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	scroll.scroll_deadzone = T.TAP_SLOP
	row.add_child(scroll)
	var box := PARTS.column(T.GAP)
	scroll.add_child(box)
	_title = PARTS.label("", "Title", "CardTitle", true)
	_text = PARTS.label("", "", "CardText", true)
	_choices = PARTS.column(T.GAP)
	for child: Control in [_title, _text, _choices]:
		box.add_child(child)


## 660x368, narrower on a small screen so nothing runs off it.
func _ready() -> void:
	var width := minf(SIZE.x, get_viewport_rect().size.x - 24.0)
	custom_minimum_size = Vector2(width, minf(SIZE.y, get_viewport_rect().size.y - 24.0))
	picture.custom_minimum_size.x = minf(PICTURE_W, width * 0.3)


## options: [{id, label, effects: [[text, is_gain], ...]}, ...]
func show_card(title: String, text: String, options: Array) -> void:
	_title.text = title
	_text.text = text
	for child in _choices.get_children():
		_choices.remove_child(child)
		child.queue_free()
	for option: Dictionary in options:
		var id: String = option["id"]
		var button := PARTS.button(option["label"], "", "Choice_" + id)
		button.pressed.connect(func(): chosen.emit(id))
		_choices.add_child(button)
		var chips := PARTS.row(4)
		for effect: Array in option.get("effects", []):
			chips.add_child(PARTS.chip(effect[0], effect[1]))
		_choices.add_child(chips)
