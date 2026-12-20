extends SceneTree

## ADS1b (#1506): no ad may show while a campaign month is running.
## The shell must never carry a visible ad surface, and when ADS1c adds
## res://ui/ad_button.gd its month-running gate must hide it.

const SHELL = preload("res://ui/shell.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")
const AD_BUTTON_PATH := "res://ui/ad_button.gd"
const VIEW := {
	"month": 12, "country": "SWI", "name": "Switzerland", "treasury": 100.0,
	"decision": null, "reports": [], "battles": [], "ledger": [],
}

var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	await _check_shell_has_no_visible_ad()
	if ResourceLoader.exists(AD_BUTTON_PATH):
		await _check_ad_button_blocks_during_month()
	else:
		print("ad_not_in_month: ad_button.gd not present yet; shell has no ad surface")
	for failure in failures:
		push_error(failure)
	print("ad_not_in_month: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _check_shell_has_no_visible_ad() -> void:
	var viewport := SubViewport.new()
	viewport.size = Vector2i(915, 412)
	root.add_child(viewport)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	viewport.add_child(shell)
	await process_frame
	shell.set_campaign_view(VIEW)
	await process_frame
	for node in shell.find_children("*", "Control", true, false):
		var node_name := str(node.name).to_lower()
		var is_ad := "adbutton" in node_name or "adcontrol" in node_name or "adbanner" in node_name or "adoverlay" in node_name
		if is_ad and node.is_visible_in_tree():
			_expect(false, "ad control %s is visible in the shell during a month" % node.name)
	# The menu can be open during a month; no ad surface may appear in the sheet either.
	shell.call("open_campaign_page", "guide")
	await process_frame
	for node in shell.find_children("*", "Control", true, false):
		var node_name := str(node.name).to_lower()
		var is_ad := "adbutton" in node_name or "adcontrol" in node_name or "adbanner" in node_name or "adoverlay" in node_name
		if is_ad and node.is_visible_in_tree():
			_expect(false, "ad control %s is visible in the campaign sheet during a month" % node.name)
	viewport.queue_free()
	await process_frame


func _check_ad_button_blocks_during_month() -> void:
	var script: Script = load(AD_BUTTON_PATH)
	var button: Node = script.new()
	root.add_child(button)
	await process_frame
	if not button.has_method("set_month_running"):
		_expect(false, "ad_button.gd must expose set_month_running(running: bool)")
	else:
		button.call("set_month_running", true)
		await process_frame
		if button is CanvasItem:
			_expect(not button.visible, "ad button is visible while a month is running")
		if button.has_method("can_show"):
			_expect(not button.call("can_show"), "ad button allows an ad while a month is running")
		if button.has_method("disabled_reason"):
			_expect(str(button.call("disabled_reason")) != "", "ad button has no reason while a month is running")
	button.queue_free()
	await process_frame


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
