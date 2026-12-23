extends SceneTree

## GD24b layout test: title and settings at 915x412 and 640x360.

const TITLE = preload("res://ui/title.tscn")
const SETTINGS = preload("res://ui/settings.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")
var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	for target: Vector2i in [Vector2i(915, 412), Vector2i(640, 360)]:
		await _check(TITLE.instantiate(), target, "title")
		await _check(SETTINGS.instantiate(), target, "settings")
	for failure in failures:
		push_error(failure)
	quit(0 if failures.is_empty() else 1)


func _check(screen: Control, target: Vector2i, kind: String) -> void:
	var viewport := SubViewport.new()
	viewport.size = target
	root.add_child(viewport)
	viewport.add_child(screen)
	await process_frame
	await process_frame
	var names := ["Heading", "NewGame", "Settings"] if kind == "title" else ["Title", "Close", "SoundToggle", "TextSize0", "TextSize4"]
	var bounds := Rect2(Vector2.ZERO, Vector2(target))
	for node_name in names:
		var control := screen.find_child(str(node_name), true, false) as Control
		if control == null:
			failures.append("%s %s: missing %s" % [target, kind, node_name])
		elif not bounds.encloses(control.get_global_rect()):
			failures.append("%s %s: %s overflows" % [target, kind, node_name])
		elif control is Button and (control.size.x < 44 or control.size.y < 44):
			failures.append("%s %s: %s undersized" % [target, kind, node_name])
	var expected := "The Long Century" if kind == "title" else "Settings"
	var heading := screen.find_child("Heading" if kind == "title" else "Title", true, false)
	if heading == null or str(heading.get_meta("plain", heading.get("text"))) != expected:
		failures.append("%s %s: translation missing" % [target, kind])
	for node in screen.find_children("*", "Control", true, false):
		var text := str(node.get("text")).to_lower()
		if "million" in text or "cheat" in text:
			failures.append("%s %s: cheat text" % [target, kind])
	print("%s %s: layout ok" % [target, kind])
	viewport.queue_free()
