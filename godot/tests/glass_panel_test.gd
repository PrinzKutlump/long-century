extends SceneTree

## GLS2 (#2046): shared glass Theme values, contrast and Low Detail.

const THEME_PATH := "res://ui/theme.tres"

var _failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var theme := load(THEME_PATH) as Theme
	_expect(theme != null, "theme.tres did not load as a Theme")
	if theme != null:
		_check_top_bar(theme)
		_check_panel(theme)
		_check_buttons(theme)
		_check_divider(theme)
		_check_low_detail(theme)
		_check_contrast(theme)
	_check_scenes()
	for failure in _failures:
		push_error(failure)
	print("glass_panel_test: %d failure(s)" % _failures.size())
	quit(0 if _failures.is_empty() else 1)


func _check_top_bar(theme: Theme) -> void:
	for type_name: String in ["GlassTopBar", "GlassRail"]:
		var box := theme.get_stylebox("panel", type_name) as StyleBoxFlat
		_expect(box != null, type_name + " panel style missing")
		if box == null:
			continue
		_color_near(box.bg_color, "#f4ecd8", 0.84, type_name + " fill")
		_check_border(box, 1, "#9b7820", 0.55, type_name)
		var light := theme.get_stylebox("top_light", type_name) as StyleBoxFlat
		_expect(light != null and not light.draw_center and light.border_width_top == 1,
			type_name + " top light missing")
		if light != null:
			_color_near(light.border_color, "#ffffff", 0.70, type_name + " top light colour")


func _check_panel(theme: Theme) -> void:
	for type_name: String in ["GlassPanel", "PanelContainer"]:
		var box := theme.get_stylebox("panel", type_name) as StyleBoxFlat
		_expect(box != null, type_name + " panel style missing")
		if box == null:
			continue
		_color_near(box.bg_color, "#f4ecd8", 0.86, type_name + " fill")
		_check_border(box, 1, "#9b7820", 0.70, type_name)
		_expect(box.corner_radius_top_left == 6 and box.corner_radius_top_right == 6
			and box.corner_radius_bottom_left == 6 and box.corner_radius_bottom_right == 6,
			type_name + " corner radius differs")
		_color_near(box.shadow_color, "#f4ecd8", 0.25, type_name + " halo")
		_expect(box.shadow_size == 3, type_name + " halo width differs")
	var light := theme.get_stylebox("top_light", "GlassPanel") as StyleBoxFlat
	_expect(light != null and not light.draw_center and light.border_width_top == 1,
		"GlassPanel top light missing")
	if light != null:
		_color_near(light.border_color, "#ffffff", 0.75, "GlassPanel top light colour")


func _check_buttons(theme: Theme) -> void:
	# B595: the old game's cream pill and red call-to-action replace the gold bevel.
	var normal := theme.get_stylebox("normal", "Button") as StyleBoxFlat
	_expect(normal != null, "Button normal must be a flat pill")
	if normal != null:
		_color_near(normal.bg_color, "#faf3e1", 1.0, "Button fill")
		_expect(normal.corner_radius_top_left >= 22, "Button is not a pill")
	for color_name: String in ["font_color", "font_hover_color", "font_pressed_color", "font_focus_color"]:
		_color_near(theme.get_color(color_name, "Button"), "#2a1d0e", 1.0, "Button " + color_name)
	_expect(theme.get_stylebox("normal", "PrimaryButton") is StyleBoxTexture, "PrimaryButton must be the red pill")
	_color_near(theme.get_color("font_color", "PrimaryButton"), "#fff6e2", 1.0, "PrimaryButton font")

func _check_divider(theme: Theme) -> void:
	var line := theme.get_stylebox("separator", "HSeparator") as StyleBoxLine
	_expect(line != null, "HSeparator divider style missing")
	if line != null:
		_expect(line.thickness == 1, "divider thickness differs")
		_color_near(line.color, "#9b7820", 0.30, "divider colour")


func _check_low_detail(theme: Theme) -> void:
	var glass := theme.get_stylebox("panel", _panel_type(false)) as StyleBoxFlat
	_expect(glass != null and glass.bg_color.a < 1.0, "glass panel should be translucent")
	var low := theme.get_stylebox("panel", _panel_type(true)) as StyleBoxFlat
	_expect(low != null, "Low Detail panel style missing")
	if low == null:
		return
	_color_near(low.bg_color, "#f4ecd8", 1.0, "Low Detail fill must be solid")
	_expect(low.bg_color.a == 1.0, "Low Detail fill has transparency")
	_expect(low.shadow_size == 0, "Low Detail panel must not use a halo or pre-blur")
	_expect(not theme.has_stylebox("top_light", "GlassLowDetail"),
		"Low Detail must not use a translucent top light")


func _panel_type(low_detail: bool) -> String:
	return "GlassLowDetail" if low_detail else "GlassPanel"


func _check_contrast(theme: Theme) -> void:
	var text := theme.get_color("font_color", "Label")
	_color_near(text, "#2a1d0e", 1.0, "body text colour")
	var panel := theme.get_stylebox("panel", "GlassPanel") as StyleBoxFlat
	if panel == null:
		return
	var paper := Color(panel.bg_color.r, panel.bg_color.g, panel.bg_color.b, 1.0)
	var ratio := _contrast(text, paper)
	_expect(ratio >= 4.5, "body text contrast %.2f is below 4.5:1" % ratio)
	print("body text contrast %.2f:1" % ratio)


func _check_scenes() -> void:
	var directory := DirAccess.open("res://ui")
	_expect(directory != null, "ui folder missing")
	if directory == null:
		return
	for file: String in directory.get_files():
		if not file.ends_with(".tscn"):
			continue
		var text := FileAccess.get_file_as_string("res://ui/" + file)
		_expect(not text.contains("theme_override_styles/panel"), file + " overrides its panel style")
		if text.contains("type=\"PanelContainer\""):
			_expect(text.contains("res://ui/theme.tres"), file + " panel does not use the shared theme")


func _check_border(box: StyleBoxFlat, width: int, hex: String, alpha: float, context: String) -> void:
	_expect(box.border_width_left == width and box.border_width_top == width
		and box.border_width_right == width and box.border_width_bottom == width,
		context + " border width differs")
	_color_near(box.border_color, hex, alpha, context + " border colour")


func _color_near(actual: Color, hex: String, alpha: float, message: String) -> void:
	var expected := Color(hex)
	expected.a = alpha
	_expect(actual.is_equal_approx(expected), message + " differs: %s != %s" % [actual, expected])


func _luminance(color: Color) -> float:
	var values := [color.r, color.g, color.b]
	for index in values.size():
		var value: float = values[index]
		values[index] = value / 12.92 if value <= 0.03928 else pow((value + 0.055) / 1.055, 2.4)
	return 0.2126 * values[0] + 0.7152 * values[1] + 0.0722 * values[2]


func _contrast(a: Color, b: Color) -> float:
	var lighter := maxf(_luminance(a), _luminance(b))
	var darker := minf(_luminance(a), _luminance(b))
	return (lighter + 0.05) / (darker + 0.05)


func _expect(condition: bool, message: String) -> void:
	if not condition:
		_failures.append(message)
