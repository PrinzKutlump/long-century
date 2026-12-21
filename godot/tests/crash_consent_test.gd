extends SceneTree
## CRASH1a (#1514, B403): show the crash-report consent once, store Allow/Not now,
## and keep the screen hidden once a choice exists.
const CRASH_CONSENT = preload("res://ui/crash_consent.gd")
const ENGLISH = preload("res://ui/strings.en.translation")
var failures: Array[String] = []
var _paths: Array[String] = []
func _initialize() -> void:
	call_deferred("_run")
func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	await _check_first_run_shows()
	await _check_has_choice_hides()
	await _check_allow_writes_true()
	await _check_not_now_writes_false()
	await _check_layout(Vector2i(915, 412))
	await _check_layout(Vector2i(640, 360))
	_cleanup()
	for failure in failures:
		push_error(failure)
	print("crash_consent_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)
func _new_path(tag: String) -> String:
	var path := "user://crash_consent_test_%s_%d.cfg" % [tag, Time.get_ticks_usec()]
	_paths.append(path)
	if FileAccess.file_exists(path):
		DirAccess.remove_absolute(ProjectSettings.globalize_path(path))
	return path
func _cleanup() -> void:
	for path in _paths:
		if FileAccess.file_exists(path):
			DirAccess.remove_absolute(ProjectSettings.globalize_path(path))
func _check_first_run_shows() -> void:
	var consent: Control = CRASH_CONSENT.new()
	consent.configure(_new_path("first"))
	root.add_child(consent)
	await process_frame
	var panel := consent.find_child("ConsentPanel", true, false) as Control
	var title := consent.find_child("ConsentTitle", true, false) as Label
	var body := consent.find_child("ConsentBody", true, false) as Label
	_expect(panel != null and panel.visible, "no config: consent panel not shown")
	_expect(consent.visible, "no config: consent root hidden")
	_expect(title != null and not title.text.is_empty(), "no config: title missing")
	_expect(body != null and not body.text.is_empty(), "no config: body missing")
	_expect(not consent.has_choice and not consent.can_send_reports(), "no config: choice set early")
	var allow := consent.find_child("AllowButton", true, false) as Button
	var not_now := consent.find_child("NotNowButton", true, false) as Button
	_expect(allow != null and allow.size.x >= 44 and allow.size.y >= 44, "allow button missing or small")
	_expect(not_now != null and not_now.size.x >= 44 and not_now.size.y >= 44, "not now button missing or small")
	consent.queue_free()
	await process_frame
func _check_has_choice_hides() -> void:
	var path := _new_path("chosen")
	var settings := ConfigFile.new()
	settings.set_value("crash", "has_choice", true)
	settings.set_value("crash", "allowed", false)
	settings.save(path)
	var consent: Control = CRASH_CONSENT.new()
	consent.configure(path)
	root.add_child(consent)
	await process_frame
	var panel := consent.find_child("ConsentPanel", true, false) as Control
	_expect(consent.has_choice, "has_choice true was not loaded")
	_expect(not consent.visible, "has_choice true still shows screen")
	_expect(panel == null or not panel.visible, "has_choice true still shows panel")
	consent.queue_free()
	await process_frame
func _check_allow_writes_true() -> void:
	var path := _new_path("allow")
	var consent: Control = CRASH_CONSENT.new()
	consent.configure(path)
	root.add_child(consent)
	await process_frame
	var chosen: Array[bool] = []
	consent.consent_chosen.connect(func(allowed: bool): chosen.append(allowed))
	var allow := consent.find_child("AllowButton", true, false) as Button
	allow.pressed.emit()
	await process_frame
	_expect(chosen == [true], "allow did not emit true")
	_expect(consent.has_choice and consent.can_send_reports(), "allow did not permit reports")
	_expect(not consent.visible, "allow left screen visible")
	var settings := ConfigFile.new()
	_expect(settings.load(path) == OK, "allow did not write config")
	_expect(bool(settings.get_value("crash", "has_choice", false)), "allow has_choice not true")
	_expect(bool(settings.get_value("crash", "allowed", false)), "allow allowed not true")
	consent.queue_free()
	await process_frame
func _check_not_now_writes_false() -> void:
	var path := _new_path("notnow")
	var consent: Control = CRASH_CONSENT.new()
	consent.configure(path)
	root.add_child(consent)
	await process_frame
	var chosen: Array[bool] = []
	consent.consent_chosen.connect(func(allowed: bool): chosen.append(allowed))
	var not_now := consent.find_child("NotNowButton", true, false) as Button
	not_now.pressed.emit()
	await process_frame
	_expect(chosen == [false], "not now did not emit false")
	_expect(consent.has_choice and not consent.can_send_reports(), "not now kept reports allowed")
	_expect(not consent.visible, "not now left screen visible")
	var settings := ConfigFile.new()
	_expect(settings.load(path) == OK, "not now did not write config")
	_expect(bool(settings.get_value("crash", "has_choice", false)), "not now has_choice not true")
	_expect(not bool(settings.get_value("crash", "allowed", true)), "not now allowed not false")
	consent.queue_free()
	await process_frame
func _check_layout(target: Vector2i) -> void:
	var viewport := SubViewport.new()
	viewport.size = target
	root.add_child(viewport)
	var consent: Control = CRASH_CONSENT.new()
	consent.configure(_new_path("layout"))
	viewport.add_child(consent)
	await process_frame
	var bounds := Rect2(Vector2.ZERO, Vector2(target))
	for node_name in ["ConsentPanel", "ConsentTitle", "ConsentBody", "AllowButton", "NotNowButton"]:
		var control := consent.find_child(node_name, true, false) as Control
		_expect(control != null, "%s: missing %s" % [target, node_name])
		if control != null:
			_expect(bounds.encloses(control.get_global_rect()), "%s: %s overflows" % [target, node_name])
			if control is Button:
				_expect(control.size.x >= 44 and control.size.y >= 44, "%s: %s undersized" % [target, node_name])
	viewport.queue_free()
	await process_frame
func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
