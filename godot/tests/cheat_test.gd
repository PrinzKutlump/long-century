extends SceneTree

## GD24c: the Settings cheat. It appears only in test builds, only when the host
## supplies the ExecCommand route, and every press sends one cheat command.

const SETTINGS = preload("res://ui/settings.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")
const AMOUNT := 100000000.0

var failures: Array[String] = []
var _calls: Array[Dictionary] = []
var _treasury := 0.0
var _uses := 0


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	await _check_test_build_adds_money()
	await _check_release_build_hides_cheat()
	await _check_bare_scene_hides_cheat()
	await _check_layout()
	for failure in failures:
		push_error(failure)
	print("Cheat settings: %d failures" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _adapter(command: Dictionary) -> Dictionary:
	_calls.append(command)
	_treasury += float(command.get("amount", 0))
	_uses += 1
	return {"ok": true, "cheat": _uses, "treasury": _treasury}


func _check_test_build_adds_money() -> void:
	_reset()
	var screen := await _screen(true)
	var button := screen.find_child("CheatButton", true, false) as Button
	_expect(button != null, "test build: cheat button missing")
	if button == null:
		_free(screen)
		return
	for _press in 3:
		button.pressed.emit()
	_expect(_calls.size() == 3, "test build: %d commands for 3 presses" % _calls.size())
	for command in _calls:
		_expect(command.get("kind") == "cheat", "test build: wrong kind %s" % command.get("kind"))
		_expect(float(command.get("amount", 0)) == AMOUNT, "test build: wrong amount %s" % command.get("amount"))
	_expect(_treasury == AMOUNT * 3, "test build: treasury %s after 3 presses" % _treasury)
	var hint := screen.find_child("CheatHint", true, false) as Label
	_expect(hint != null and "3" in hint.text, "test build: hint does not show 3 uses")
	_free(screen)


func _check_release_build_hides_cheat() -> void:
	_reset()
	var screen := await _screen(false)
	_expect(screen.find_child("CheatButton", true, false) == null, "release build: cheat button present")
	_free(screen)


func _check_bare_scene_hides_cheat() -> void:
	var screen := SETTINGS.instantiate()
	root.add_child(screen)
	await process_frame
	_expect(screen.find_child("CheatButton", true, false) == null, "bare scene: cheat button present")
	_free(screen)


func _check_layout() -> void:
	for target: Vector2i in [Vector2i(915, 412), Vector2i(640, 360)]:
		for text_scale: float in [1.0, 1.25]:
			_reset()
			var viewport := SubViewport.new()
			viewport.size = target
			root.add_child(viewport)
			var screen := SETTINGS.instantiate()
			screen.configure(Callable(self, "_adapter"), true)
			viewport.add_child(screen)
			await process_frame
			screen.call("_set_text_scale", text_scale)
			await process_frame
			var button := screen.find_child("CheatButton", true, false) as Button
			var hint := screen.find_child("CheatHint", true, false) as Control
			var scroll := screen.find_child("Scroll", true, false) as ScrollContainer
			var context := "%s at %d%% text" % [target, roundi(text_scale * 100.0)]
			_expect(button != null, context + ": cheat button missing")
			# The cheat row is the last row of the scrolling Settings list, so a player scrolls to it.
			# Each control must be fully inside the visible part of that list once it has been scrolled to.
			if button != null and scroll != null:
				scroll.ensure_control_visible(button)
				await process_frame
				_expect(button.size.x >= 44 and button.size.y >= 44, context + ": cheat button undersized")
				_expect(scroll.get_global_rect().encloses(button.get_global_rect()), context + ": cheat button overflows")
			if hint != null and scroll != null:
				scroll.ensure_control_visible(hint)
				await process_frame
				_expect(scroll.get_global_rect().encloses(hint.get_global_rect()), context + ": cheat hint overflows")
			viewport.queue_free()
			await process_frame


func _screen(test_build: bool) -> Control:
	var screen := SETTINGS.instantiate()
	screen.configure(Callable(self, "_adapter"), test_build)
	root.add_child(screen)
	await process_frame
	return screen


func _reset() -> void:
	_calls.clear()
	_treasury = 0.0
	_uses = 0


func _free(node: Node) -> void:
	node.queue_free()


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
