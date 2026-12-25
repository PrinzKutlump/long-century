extends SceneTree

## C5: every rail item, tab and menu page still opens by touch after the shell was split.

const SHELL = preload("res://ui/shell.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")
const TABLE = preload("res://ui/shell_pages.gd")

var _failures := 0
var _shell: Control


func _initialize() -> void:
	create_timer(60.0).timeout.connect(func() -> void:
		push_error("timed out")
		quit(1))
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	root.size = Vector2i(915, 412)
	var host := root.get_node("CampaignHost")
	host.call("StartNewGame", 7, "SWI")
	_shell = SHELL.instantiate()
	root.add_child(_shell)
	_shell.set_campaign_view(host.call("GetCampaignView"))
	await _frames(3)
	var skip := _shell.find_child("Skip", true, false) as Button
	if skip != null and skip.is_visible_in_tree():
		await _tap(skip)
	for group: String in TABLE.GROUPS:
		var pages: Array = TABLE.GROUPS[group]
		await _tap(_rail(group))
		_expect_page(pages[0])
		for page: String in pages.slice(1):
			await _tap(_shell.find_child("Tab_" + page, true, false))
			_expect_page(page)
		_shell.set_sheet_open(false)
		await _frames(2)
	for page: String in TABLE.MENU:
		await _tap(_shell.get_node("TopRight/Menu"))
		var caption := tr(TABLE.PAGES[page]["label"])
		for button: Node in _shell.sheet_host.find_children("*", "Button", true, false):
			if (button as Button).text.begins_with(caption):
				await _tap(button)
				break
		_expect_page(page)
		_shell.set_sheet_open(false)
		await _frames(2)
	print("shell_pages_touch_test: %d failure(s)" % _failures)
	quit(mini(_failures, 1))


func _rail(group: String) -> Control:
	for button: Node in _shell.get_node("Rail").find_children("*", "Button", true, false):
		if str(button.name).to_lower().contains(group):
			return button
	return null


func _expect_page(page: String) -> void:
	var open: Control = _shell._campaign_page
	var right: bool = _shell.get_node("Sheet").visible and is_instance_valid(open) \
		and open.get_script() == TABLE.PAGES[page]["script"]
	if not right:
		_failures += 1
		push_error("touch did not open the page: " + page)


func _tap(control: Control) -> void:
	if control == null:
		_failures += 1
		push_error("no button to tap")
		return
	await _frames(12)  # let a sliding panel come to rest
	var at := root.get_final_transform() * (control.get_global_transform_with_canvas() * (control.size / 2.0))
	for down: bool in [true, false]:
		var touch := InputEventScreenTouch.new()
		touch.pressed = down
		touch.position = at
		Input.parse_input_event(touch)
		await process_frame
	await _frames(3)


func _frames(count: int) -> void:
	for i in count:
		await process_frame
