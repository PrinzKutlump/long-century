extends Label
## The count of new letters, sitting on the Menu button. Letters in the first view count as read;
## later ones stay new until the dispatches are opened.

const T = preload("res://ui/kit/tokens.gd")
const THEME = preload("res://ui/kit/theme.gd")

var total := 0
var _read := {}  # letters already seen, by month and text


func _init() -> void:
	name = "Unread"
	theme_type_variation = "Small"
	add_theme_color_override("font_color", T.ACC_INK)
	add_theme_stylebox_override("normal", THEME.box(T.BAD, 9, 2))
	horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	custom_minimum_size = Vector2(18, 18)
	position = Vector2(T.TOUCH - 16.0, -4.0)
	visible = false


func count_in(view: Dictionary, mark_read: bool) -> void:
	total = 0
	var nation := str(view.get("name", ""))
	for report: Dictionary in view.get("reports", []):
		var key := "%s %s" % [report.get("month"), report.get("text")]
		if mark_read:
			_read[key] = true
		elif not _read.has(key) and nation != "" and str(report.get("text", "")).contains(nation):
			total += 1
	text = str(mini(total, 99))
	visible = total > 0
