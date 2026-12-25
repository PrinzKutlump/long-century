extends SceneTree

## O9 (#2191): the palette API and Settings rows, then text size, palette and sound pressed
## with real touches, saved to disk, read back after a restart, and applied to title and shell.
## Run: godot --headless --path godot --script res://tests/palette_setting_test.gd

const Store = preload("res://ui/settings_store.gd")
const Palettes = preload("res://map/palettes.gd")
const SETTINGS = preload("res://ui/settings.tscn")
const TITLE = preload("res://ui/title.tscn")
const SHELL = preload("res://ui/shell.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")
const TEST_FILE := "test_settings.cfg"
const JITTER := Vector2(2, 4)

var failures: Array[String] = []


func _initialize() -> void:
	create_timer(150.0).timeout.connect(func():
		printerr("palette_setting_test: timed out")
		quit(1))
	Store.path = "user://" + TEST_FILE
	_remove_test_file()
	call_deferred("_run")


func _run() -> void:
	Input.set_emulate_touch_from_mouse(true)
	root.size = Vector2i(915, 412)
	TranslationServer.add_translation(ENGLISH)
	_expect(Palettes.current == "normal", "initial palette must be normal")
	_expect(Palettes.set_current("red_green"), "set_current(red_green) must return true")
	_expect(Palettes.current == "red_green", "current must become red_green")
	_expect(not Palettes.set_current("nope"), "unknown palette must return false")
	_expect(Palettes.current == "red_green", "unknown palette must leave current unchanged")
	await _check_settings_touch()
	await _check_restart()
	await _check_screen_fonts()
	await _check_live_shell()
	_finish()


## The Settings rows, then TextSize3, Palette1 and SoundToggle pressed with real touches.
func _check_settings_touch() -> void:
	var screen: Control = SETTINGS.instantiate()
	root.add_child(screen)
	await process_frame
	var heading := screen.find_child("PaletteHeading", true, false) as Label
	_expect(heading != null and heading.text == "Colour palette", "missing palette heading")
	var names := ["Palette0", "Palette1", "Palette2"]
	var texts := ["Standard", "Red-green friendly", "Blue-yellow friendly"]
	for index in names.size():
		var button := screen.find_child(names[index], true, false) as Button
		_expect(button != null, "missing " + names[index])
		if button == null:
			continue
		_expect(button.text == texts[index], names[index] + " label")
		_expect(button.toggle_mode, names[index] + " must be toggle")
		_expect(button.custom_minimum_size.x >= 44 and button.custom_minimum_size.y >= 44,
			names[index] + " touch size")
		_expect(button.button_pressed == (index == 1), names[index] + " initial pressed state")
	await _press(screen, "Palette1")
	_expect(Palettes.current == "red_green", "touching red-green selects it")
	await _press(screen, "TextSize3")
	_expect(Store.text_scale == 1.25, "touching 125%% stores text_scale 1.25, got %s" % Store.text_scale)
	_expect(screen.theme != null and screen.theme.default_font_size == roundi(16 * 1.25),
		"the Settings window scales its own text")
	await _press(screen, "SoundToggle")
	_expect(Store.sound_on == false, "touching the sound toggle stores sound off")
	_expect(_muted(), "touching the sound toggle mutes Master")
	root.remove_child(screen)
	screen.queue_free()
	await process_frame


## A fresh process, as after a restart: only the file carries the choices over.
func _check_restart() -> void:
	Store.text_scale = 1.0
	Store.sound_on = true
	Palettes.set_current("normal")
	_unmute()
	Store.load_and_apply()
	_expect(Store.text_scale == 1.25, "restart must read text_scale 1.25, got %s" % Store.text_scale)
	_expect(Store.sound_on == false, "restart must read sound_on false, got %s" % Store.sound_on)
	_expect(Palettes.current == "red_green", "restart must read the palette red_green")
	_expect(_muted(), "restart must mute Master")
	var screen: Control = SETTINGS.instantiate()
	root.add_child(screen)
	await _frames(3)
	var red := screen.find_child("Palette1", true, false) as Button
	_expect(red != null and red.button_pressed, "reopened Settings keeps red_green pressed")
	var big := screen.find_child("TextSize3", true, false) as Button
	_expect(big != null and big.button_pressed, "reopened Settings keeps 125% pressed")
	var sound := screen.find_child("SoundToggle", true, false) as Button
	_expect(sound != null and not sound.button_pressed, "reopened Settings keeps sound off")
	_expect(_muted(), "reopening Settings must not unmute the sound")
	root.remove_child(screen)
	screen.queue_free()
	await process_frame


## With the saved file, the title and the shell build their theme at the saved text size.
func _check_screen_fonts() -> void:
	var expected := roundi(14 * 1.25)
	var viewport := SubViewport.new()
	viewport.size = Vector2i(915, 412)
	root.add_child(viewport)
	var title := TITLE.instantiate()
	viewport.add_child(title)
	await _frames(2)
	_expect(title.theme != null and title.theme.default_font_size == expected,
		"title font size must be %d at 125%% text, got %s" % [expected,
			title.theme.default_font_size if title.theme != null else -1])
	title.queue_free()
	await _frames(2)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	viewport.add_child(shell)
	await _frames(2)
	_expect(shell.theme != null and shell.theme.default_font_size == expected,
		"shell font size must be %d at 125%% text, got %s" % [expected,
			shell.theme.default_font_size if shell.theme != null else -1])
	shell.queue_free()
	viewport.queue_free()
	await process_frame


## Live change: Settings opened from the shell, 90% touched, Closed; the shell follows at once.
func _check_live_shell() -> void:
	var shell := SHELL.instantiate()
	shell.map_scene = null
	root.add_child(shell)
	await _frames(3)
	var menu: RefCounted = shell.get("_menu")
	_expect(menu != null, "the shell has no side menu")
	if menu == null:
		shell.queue_free()
		return
	menu.call("open_settings_page")
	await _frames(2)
	var page: Control = menu.get("_settings_page")
	_expect(page != null, "open_settings_page did not open the page")
	if page != null:
		await _press(page, "TextSize0")
		await _press(page, "Close")
		await _frames(3)
	var after := roundi(14 * 0.9)
	_expect(shell.theme != null and shell.theme.default_font_size == after,
		"closing Settings must scale the shell to %d, got %s" % [after,
			shell.theme.default_font_size if shell.theme != null else -1])
	shell.queue_free()
	await process_frame


func _finish() -> void:
	_remove_test_file()
	Store.path = "user://settings.cfg"
	Store.text_scale = 1.0
	Store.sound_on = true
	_expect(Palettes.set_current("normal"), "reset to normal must return true")
	_expect(Palettes.current == "normal", "reset must set current to normal")
	_unmute()
	for failure in failures:
		push_error(failure)
	print("palette_setting_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _muted() -> bool:
	var master := AudioServer.get_bus_index("Master")
	return master >= 0 and AudioServer.is_bus_mute(master)


func _unmute() -> void:
	var master := AudioServer.get_bus_index("Master")
	if master >= 0:
		AudioServer.set_bus_mute(master, false)


func _remove_test_file() -> void:
	var dir := DirAccess.open("user://")
	if dir != null and dir.file_exists(TEST_FILE):
		dir.remove(TEST_FILE)


func _press(screen: Control, node_name: String) -> void:
	var control := screen.find_child(node_name, true, false) as Control
	if control == null:
		failures.append("missing " + node_name)
		return
	var scroll := screen.find_child("Scroll", true, false) as ScrollContainer
	if scroll != null and scroll.is_ancestor_of(control):
		scroll.ensure_control_visible(control)
		await _frames(2)
	await _tap(control)


func _tap(control: Control) -> void:
	var at := control.get_global_rect().get_center()
	_touch(at, true)
	await _frames(2)
	var drag := InputEventScreenDrag.new()
	drag.index = 0
	drag.position = at + JITTER
	drag.relative = JITTER
	Input.parse_input_event(drag)
	await _frames(2)
	_touch(at + JITTER, false)
	await _frames(3)


func _touch(at: Vector2, pressed: bool) -> void:
	var event := InputEventScreenTouch.new()
	event.index = 0
	event.position = at
	event.pressed = pressed
	Input.parse_input_event(event)


func _frames(count: int) -> void:
	for _index in count:
		await process_frame


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
