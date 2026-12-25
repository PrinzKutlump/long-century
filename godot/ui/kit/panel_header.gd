extends HBoxContainer
## Icon or flag, title, one line under it and, at the right, a big figure with a note.

const T = preload("res://ui/kit/tokens.gd")
const PARTS = preload("res://ui/kit/parts.gd")

var flag: TextureRect
var title: Label
var sub: Label
var figure: Label
var note: Label


func _init(title_name: String = "Title", flag_name: String = "Flag") -> void:
	add_theme_constant_override("separation", T.GAP)
	size_flags_horizontal = Control.SIZE_EXPAND_FILL
	flag = TextureRect.new()
	flag.name = flag_name
	flag.custom_minimum_size = Vector2(36, 24)
	flag.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	flag.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	flag.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	flag.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	flag.visible = false
	add_child(flag)
	var words := PARTS.column(0)
	words.alignment = BoxContainer.ALIGNMENT_CENTER
	add_child(words)
	title = PARTS.label("", "Title", title_name)
	title.clip_text = true
	words.add_child(title)
	sub = PARTS.label("", "Muted", "Sub")
	sub.clip_text = true
	sub.visible = false
	words.add_child(sub)
	var side := PARTS.column(0)
	side.size_flags_horizontal = Control.SIZE_SHRINK_END
	side.alignment = BoxContainer.ALIGNMENT_CENTER
	add_child(side)
	figure = PARTS.label("", "Figure", "Big")
	figure.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	figure.visible = false
	side.add_child(figure)
	note = PARTS.label("", "Muted", "BigNote")
	note.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	note.visible = false
	side.add_child(note)


func set_sub(text: String) -> void:
	sub.text = text
	sub.visible = not text.is_empty()


func set_figure(text: String, under: String, color: Color) -> void:
	figure.text = text
	figure.visible = not text.is_empty()
	figure.add_theme_color_override("font_color", color)
	note.text = under
	note.visible = not under.is_empty()
