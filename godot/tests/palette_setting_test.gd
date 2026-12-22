extends SceneTree

## UI5b: palette selection API and Settings row persistence in one session.

const Palettes = preload("res://map/palettes.gd")
const SETTINGS = preload("res://ui/settings.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var failures: Array[String] = []
	_expect(Palettes.current == "normal", "initial palette must be normal", failures)
	_expect(Palettes.set_current("red_green"), "set_current(red_green) must return true", failures)
	_expect(Palettes.current == "red_green", "current must become red_green", failures)
	_expect(not Palettes.set_current("nope"), "unknown palette must return false", failures)
	_expect(Palettes.current == "red_green", "unknown palette must leave current unchanged", failures)
	await _check_settings_row(failures)
	_expect(Palettes.set_current("normal"), "reset to normal must return true", failures)
	_expect(Palettes.current == "normal", "reset must set current to normal", failures)
	for failure in failures:
		push_error(failure)
	print("palette_setting_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _check_settings_row(failures: Array[String]) -> void:
	TranslationServer.add_translation(ENGLISH)
	var screen: Control = SETTINGS.instantiate()
	root.add_child(screen)
	await process_frame
	var heading := screen.find_child("PaletteHeading", true, false) as Label
	_expect(heading != null and heading.text == "Colour palette", "missing palette heading", failures)
	var names := ["Palette0", "Palette1", "Palette2"]
	var texts := ["Standard", "Red-green friendly", "Blue-yellow friendly"]
	for index in names.size():
		var button := screen.find_child(names[index], true, false) as Button
		_expect(button != null, "missing " + names[index], failures)
		if button == null:
			continue
		_expect(button.text == texts[index], names[index] + " label", failures)
		_expect(button.toggle_mode, names[index] + " must be toggle", failures)
		_expect(button.custom_minimum_size.x >= 44 and button.custom_minimum_size.y >= 44,
			names[index] + " touch size", failures)
		_expect(button.button_pressed == (index == 1), names[index] + " initial pressed state", failures)
	var red := screen.find_child("Palette1", true, false) as Button
	if red != null:
		red.pressed.emit()
	_expect(Palettes.current == "red_green", "pressing red-green selects it", failures)
	root.remove_child(screen)
	screen.queue_free()
	await process_frame
	var reopened: Control = SETTINGS.instantiate()
	root.add_child(reopened)
	await process_frame
	var red_again := reopened.find_child("Palette1", true, false) as Button
	_expect(red_again != null and red_again.button_pressed, "reopened Settings keeps red_green pressed", failures)
	root.remove_child(reopened)
	reopened.queue_free()


func _expect(condition: bool, message: String, failures: Array[String]) -> void:
	if not condition:
		failures.append(message)
