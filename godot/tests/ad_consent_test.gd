extends SceneTree

## ADS1e (#1509): EU/UK consent text is shown before any ad request, choices persist,
## refusal keeps ads off and the game remains playable offline.

const ADS_CONSENT = preload("res://ui/ad_consent.gd")
const ENGLISH = preload("res://ui/strings.en.translation")
const BODY_PHRASES := ["Google AdMob", "stored on this device", "offline"]

var failures: Array[String] = []
var _paths: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	_expect(ADS_CONSENT.is_eu_or_uk("de_DE"), "Germany must use EU consent")
	_expect(ADS_CONSENT.is_eu_or_uk("en_GB"), "UK must use consent text")
	_expect(not ADS_CONSENT.is_eu_or_uk("en_US"), "US is outside EU/UK")
	await _check_eu_uk_text("de_DE")
	await _check_eu_uk_text("en_GB")
	await _check_choice_and_refusal()
	await _check_layout(Vector2i(915, 412))
	await _check_layout(Vector2i(640, 360))
	_cleanup()
	for failure in failures:
		push_error(failure)
	print("ad_consent_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _new_path(tag: String) -> String:
	var path := "user://ad_consent_test_%s_%d.cfg" % [tag, Time.get_ticks_usec()]
	_paths.append(path)
	if FileAccess.file_exists(path):
		DirAccess.remove_absolute(ProjectSettings.globalize_path(path))
	return path


func _cleanup() -> void:
	for path in _paths:
		if FileAccess.file_exists(path):
			DirAccess.remove_absolute(ProjectSettings.globalize_path(path))


func _check_eu_uk_text(locale_code: String) -> void:
	var path := _new_path("text")
	var consent: Control = ADS_CONSENT.new()
	consent.configure(locale_code, path)
	root.add_child(consent)
	await process_frame
	var panel := consent.find_child("ConsentPanel", true, false) as Control
	var body := consent.find_child("ConsentBody", true, false) as Label
	_expect(panel != null and panel.visible, locale_code + ": consent panel not shown on first run")
	_expect(panel == null or consent.visible, locale_code + ": consent root hidden")
	_expect(body != null, locale_code + ": body label missing")
	if body != null:
		for phrase in BODY_PHRASES:
			_expect(phrase in body.text, locale_code + ": missing phrase " + phrase)
	var allow := consent.find_child("AllowButton", true, false) as Button
	var refuse := consent.find_child("RefuseButton", true, false) as Button
	_expect(allow != null and allow.size.x >= 44 and allow.size.y >= 44, locale_code + ": allow button missing or undersized")
	_expect(refuse != null and refuse.size.x >= 44 and refuse.size.y >= 44, locale_code + ": refuse button missing or undersized")
	_expect(not consent.can_request_ads(), locale_code + ": ad request allowed before choice")
	consent.queue_free()
	await process_frame


func _check_choice_and_refusal() -> void:
	var allow_path := _new_path("allow")
	var consent: Control = ADS_CONSENT.new()
	consent.configure("de_DE", allow_path)
	root.add_child(consent)
	await process_frame
	var chosen: Array[bool] = []
	consent.consent_chosen.connect(func(allowed: bool): chosen.append(allowed))
	var allow := consent.find_child("AllowButton", true, false) as Button
	allow.pressed.emit()
	await process_frame
	_expect(chosen == [true], "allow choice was not emitted")
	_expect(consent.has_choice and consent.can_request_ads(), "allow did not permit ads")
	_expect(not consent.visible, "consent stayed visible after allow")
	var again: Control = ADS_CONSENT.new()
	again.configure("de_DE", allow_path)
	root.add_child(again)
	await process_frame
	_expect(again.has_choice and again.can_request_ads(), "allow choice was not stored")
	_expect(not again.visible, "stored allow choice still shows consent")
	again.open_consent()
	await process_frame
	_expect(again.visible, "change consent does not reopen the text")
	again.queue_free()
	consent.queue_free()
	await process_frame

	var refuse_path := _new_path("refuse")
	var refused: Control = ADS_CONSENT.new()
	refused.configure("en_GB", refuse_path)
	root.add_child(refused)
	await process_frame
	var refused_chosen: Array[bool] = []
	refused.consent_chosen.connect(func(allowed: bool): refused_chosen.append(allowed))
	var refuse := refused.find_child("RefuseButton", true, false) as Button
	refuse.pressed.emit()
	await process_frame
	_expect(refused_chosen == [false], "refusal choice was not emitted")
	_expect(refused.has_choice and not refused.can_request_ads(), "refusal must keep ads off")
	_expect(not refused.visible, "consent stayed visible after refusal")
	var reloaded: Control = ADS_CONSENT.new()
	reloaded.configure("en_GB", refuse_path)
	root.add_child(reloaded)
	await process_frame
	_expect(reloaded.has_choice and not reloaded.can_request_ads(), "refusal choice was not stored")
	_expect(not reloaded.visible, "stored refusal still shows consent")
	reloaded.queue_free()
	refused.queue_free()
	await process_frame


func _check_layout(target: Vector2i) -> void:
	var viewport := SubViewport.new()
	viewport.size = target
	root.add_child(viewport)
	var consent: Control = ADS_CONSENT.new()
	consent.configure("fr_FR", _new_path("layout"))
	viewport.add_child(consent)
	await process_frame
	var bounds := Rect2(Vector2.ZERO, Vector2(target))
	for node_name in ["ConsentPanel", "ConsentTitle", "ConsentBody", "AllowButton", "RefuseButton"]:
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
