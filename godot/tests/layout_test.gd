extends SceneTree

const SHELL = preload("res://ui/shell.tscn")
var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	for target: Vector2i in [Vector2i(915, 412), Vector2i(640, 360)]:
		for text_scale: float in [1.0, 1.25]:
			await _check_layout(target, text_scale)
	for failure in failures:
		push_error(failure)
	quit(0 if failures.is_empty() else 1)


func _check_layout(target: Vector2i, text_scale: float) -> void:
	var viewport := SubViewport.new()
	viewport.size = target
	root.add_child(viewport)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	shell.theme = shell.theme.duplicate()
	shell.theme.default_font_size = roundi(shell.theme.default_font_size * text_scale)
	viewport.add_child(shell)
	var menu: Button = shell.get_node("TopStrip/Gauges/Menu")
	var close: Button = shell.get_node("Sheet/Body/Close")
	var map: Control = shell.get_node("Map")
	var sheet: Control = shell.get_node("Sheet")
	var strip: Control = shell.get_node("TopStrip")
	var rail: Control = shell.get_node("Rail")
	await process_frame
	var closed_width := map.size.x
	menu.pressed.emit()
	await process_frame
	var map_share := map.size.x / target.x
	var chrome_share := (strip.size.x * strip.size.y + rail.size.x * rail.size.y) / (target.x * target.y)
	var bounds := Rect2(Vector2.ZERO, Vector2(target))
	var context := "%s at %d%% text" % [target, roundi(text_scale * 100.0)]
	# The old game's pages lie over the whole map; the icon rail stays beside them.
	_expect(sheet.visible and not sheet.get_global_rect().intersects(rail.get_global_rect()),
		context + ": page covers the rail")
	_expect(map_share >= 0.55, context + ": map takes under 55%")
	_expect(chrome_share <= 0.15, context + ": chrome exceeds 15%")
	_expect(menu.tooltip_text == "Menu" and close.text == "Close", context + ": translations unavailable")
	for button in [menu, close]:
		_expect(button.size.x >= 44 and button.size.y >= 44, context + ": undersized touch target")
	for control in [map, sheet, strip, rail, menu, close, shell.get_node("TopStrip/Gauges")]:
		_expect(bounds.encloses(control.get_global_rect()), context + ": " + str(control.name) + " overflows")
	close.pressed.emit()
	await process_frame
	_expect(not sheet.visible and is_equal_approx(map.size.x, closed_width), context + ": closing failed")
	print("%s: map %.2f%%, chrome %.2f%%" % [context, map_share * 100, chrome_share * 100])
	viewport.queue_free()


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
