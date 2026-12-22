extends SceneTree

## CRASH1b (#1515, B404): crash report sender obeys consent and the Settings switch.

const CRASH_REPORT = preload("res://crash_report.gd")
const SETTINGS = preload("res://ui/settings.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")
var failures: Array[String] = []
var _paths: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	_check_no_file_or_key()
	_check_denied_sends_nothing()
	_check_allowed_but_url_empty()
	await _check_settings_toggle()
	_cleanup()
	for failure in failures:
		push_error(failure)
	print("crash_report_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _new_path(tag: String) -> String:
	var path := "user://crash_report_test_%s_%d.cfg" % [tag, Time.get_ticks_usec()]
	_paths.append(path)
	if FileAccess.file_exists(path):
		DirAccess.remove_absolute(ProjectSettings.globalize_path(path))
	return path


func _write_consent(path: String, allowed: Variant, has_choice := true) -> void:
	var config := ConfigFile.new()
	config.set_value("crash", "has_choice", has_choice)
	config.set_value("crash", "allowed", allowed)
	config.save(path)


func _cleanup() -> void:
	for path in _paths:
		if FileAccess.file_exists(path):
			DirAccess.remove_absolute(ProjectSettings.globalize_path(path))


func _reader(path: String) -> Node:
	var report: Node = CRASH_REPORT.new()
	report.set("settings_path", path)
	return report


func _check_no_file_or_key() -> void:
	var missing_file := _new_path("missing")
	var report := _reader(missing_file)
	_expect(not report.call("allowed"), "allowed() true without a consent file")
	report.free()

	var missing_key := _new_path("nokey")
	var config := ConfigFile.new()
	config.set_value("crash", "has_choice", true)
	config.save(missing_key)
	report = _reader(missing_key)
	_expect(not report.call("allowed"), "allowed() true without the allowed key")
	report.free()


func _check_denied_sends_nothing() -> void:
	var path := _new_path("denied")
	_write_consent(path, false)
	var report := _reader(path)
	_expect(not report.call("allowed"), "allowed() true after Not now")
	_expect(not report.call("submit", {"last_error": "boom"}), "submit() sent after Not now")
	_expect(report.get_child_count() == 0, "denied report created a sender")
	report.free()


func _check_allowed_but_url_empty() -> void:
	var path := _new_path("allowed")
	_write_consent(path, true)
	var report := _reader(path)
	_expect(report.call("allowed"), "allowed() false after Allow")
	_expect(not report.call("submit", {"error": "last boom"}), "submit() sent with an empty endpoint")
	_expect(report.get_child_count() == 0, "empty endpoint created a sender")
	report.free()


func _check_settings_toggle() -> void:
	var path := _new_path("settings")
	_write_consent(path, false)
	var settings: Control = SETTINGS.instantiate()
	settings.set("crash_settings_path", path)
	root.add_child(settings)
	await process_frame
	var toggle := settings.find_child("CrashReportsToggle", true, false) as CheckButton
	_expect(toggle != null, "Settings has no crash reports switch")
	if toggle != null:
		_expect(not toggle.button_pressed, "Settings switch starts on after Not now")
		toggle.button_pressed = true
		toggle.toggled.emit(true)
		await process_frame
		var config := ConfigFile.new()
		_expect(config.load(path) == OK, "Settings did not write the consent file")
		_expect(bool(config.get_value("crash", "allowed", false)), "switch on did not set allowed")
		_expect(bool(config.get_value("crash", "has_choice", false)), "switch on cleared has_choice")
		toggle.button_pressed = false
		toggle.toggled.emit(false)
		await process_frame
		config = ConfigFile.new()
		_expect(config.load(path) == OK, "Settings did not update the consent file")
		_expect(not bool(config.get_value("crash", "allowed", true)), "switch off did not clear allowed")
		_expect(bool(config.get_value("crash", "has_choice", false)), "switch off cleared has_choice")
	settings.queue_free()
	await process_frame


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
