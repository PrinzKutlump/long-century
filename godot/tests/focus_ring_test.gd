extends SceneTree

## Owner, 23 Dec 2026: a tapped pill button showed a square outline. No control may draw a focus
## ring on this touch game. Screens are reached with real InputEventScreenTouch taps.

var failures: Array[String] = []
var checked := 0


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	# A script error stops this coroutine before quit(), which would hang the CI job until it times out.
	create_timer(60.0).timeout.connect(func() -> void:
		printerr("focus_ring_test: did not finish")
		quit(1))
	root.size = Vector2i(915, 412)
	root.content_scale_size = Vector2i(915, 412)
	var title: Control = load("res://ui/title.tscn").instantiate()
	root.add_child(title)
	current_scene = title
	await _frames(4)
	_check("title")
	await _tap(title.find_child("Settings", true, false))
	_check("settings")
	for child: Node in root.get_children():
		if child != root.get_node_or_null("CampaignHost") and child.name == "Settings":
			child.queue_free()

	var host := root.get_node_or_null("CampaignHost")
	if host == null or not host.has_method("StartNewGame"):
		failures.append("campaign host was not started")
		_finish()
		return
	host.call("StartNewGame", 7, "OTT")
	var shell: Control = load("res://ui/shell.tscn").instantiate()
	root.add_child(shell)
	await _frames(4)
	shell.set_campaign_view(host.call("GetCampaignView"))
	await _frames(4)
	for page: String in ["", "nat", "eco", "research", "works", "pol", "mil", "trade", "dip"]:
		shell.open_campaign_page(page)
		await _frames(4)
		_check("page " + page)
	_expect(checked > 20, "only %d buttons were checked" % checked)
	_finish()


func _finish() -> void:
	for failure in failures:
		printerr("focus_ring_test: " + failure)
	print("focus_ring_test: %d failure(s), %d buttons checked" % [failures.size(), checked])
	quit(1 if not failures.is_empty() else 0)


func _check(screen: String) -> void:
	for node: Node in root.find_children("*", "BaseButton", true, false):
		checked += 1
		var style := (node as Control).get_theme_stylebox("focus")
		_expect(style is StyleBoxEmpty, "%s: %s draws a %s focus ring" % [screen, root.get_path_to(node), style.get_class()])


func _tap(control: Control) -> void:
	if control == null:
		failures.append("button to tap is missing")
		return
	for pressed: bool in [true, false]:
		var event := InputEventScreenTouch.new()
		event.position = control.get_global_rect().get_center()
		event.pressed = pressed
		Input.parse_input_event(event)
		await _frames(2)
	await _frames(3)


func _frames(count: int) -> void:
	for index in count:
		await process_frame


func _expect(condition: bool, message: String) -> void:
	if not condition and not failures.has(message):
		failures.append(message)
