extends SceneTree

## GD24b layout test: title and settings at both landscape sizes (915x412, 640x360).

const TITLE = preload("res://ui/title.tscn")
const SETTINGS = preload("res://ui/settings.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")
var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	for target: Vector2i in [Vector2i(915, 412), Vector2i(640, 360)]:
		await _check_title(target)
		await _check_settings(target)
	for failure in failures:
		push_error(failure)
	quit(0 if failures.is_empty() else 1)


func _check_title(target: Vector2i) -> void:
	var viewport := SubViewport.new()
	viewport.size = target
	root.add_child(viewport)
	var screen := TITLE.instantiate()
	viewport.add_child(screen)
	await process_frame
	await process_frame
	var context := "%s title" % target
	_expect_text(screen, "Heading", "The Long Century", context)
	_expect_text(screen, "NewGame", "New game", context)
	_expect_text(screen, "Settings", "Settings", context)
	_check_bounds(screen, target, context,
		["Margin", "Center", "Page", "Kicker", "Heading", "Subtitle", "Intro", "Buttons", "NewGame", "Settings"])
	_check_targets(screen, context)
	_expect(not _has_cheat(screen), context + ": cheat text found")
	print("%s: layout ok" % context)
	viewport.queue_free()


func _check_settings(target: Vector2i) -> void:
	var viewport := SubViewport.new()
	viewport.size = target
	root.add_child(viewport)
	var screen := SETTINGS.instantiate()
	viewport.add_child(screen)
	await process_frame
	await process_frame
	var context := "%s settings" % target
	_expect_text(screen, "Title", "Settings", context)
	_expect_text(screen, "Close", "Close", context)
	_check_bounds(screen, target, context,
		["Margin", "Dialog", "Header", "Title", "Close", "Scroll", "SoundRow", "SoundToggle", "GameRow", "NewGame"])
	_check_targets(screen, context)
	for index in 5:
		_expect(screen.find_child("TextSize%d" % index, true, false) != null,
			context + ": text size button %d missing" % index)
	_expect(not _has_cheat(screen), context + ": cheat text found")
	print("%s: layout ok" % context)
	viewport.queue_free()


func _check_bounds(screen: Node, target: Vector2i, context: String, names: Array) -> void:
	var bounds := Rect2(Vector2.ZERO, Vector2(target))
	for node_name in names:
		var name_text := str(node_name)
		var control := screen.find_child(name_text, true, false) as Control
		_expect(control != null, context + ": missing " + name_text)
		if control:
			_expect(bounds.encloses(control.get_global_rect()), context + ": " + name_text + " overflows")


func _check_targets(screen: Node, context: String) -> void:
	for node in screen.find_children("*", "Button", true, false):
		var button := node as Button
		_expect(button.size.x >= 44 and button.size.y >= 44,
			context + ": " + str(button.name) + " undersized touch target")


func _expect_text(screen: Node, node_name: String, expected: String, context: String) -> void:
	var label := screen.find_child(node_name, true, false)
	_expect(label != null and str(label.get("text")) == expected,
		context + ": " + node_name + " translation missing")


func _has_cheat(screen: Node) -> bool:
	for node in screen.find_children("*", "Control", true, false):
		var text := str(node.get("text")).to_lower()
		if "million" in text or "cheat" in text:
			return true
	return false


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
