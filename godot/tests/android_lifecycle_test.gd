extends SceneTree

const LifecycleScript = preload("res://app/android_lifecycle.gd")

var failures: Array[String] = []
var pause_events: int = 0
var resume_events: int = 0
var back_events: int = 0


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var lifecycle := LifecycleScript.new()
	root.add_child(lifecycle)
	await process_frame

	lifecycle.app_paused.connect(func(): pause_events += 1)
	lifecycle.app_resumed.connect(func(): resume_events += 1)
	lifecycle.back_requested.connect(func(): back_events += 1)

	# 1. 20 app-switch pause/resume cycles without crash or state loss
	for i in range(20):
		lifecycle.notification(Node.NOTIFICATION_APPLICATION_PAUSED)
		_expect(lifecycle.is_paused, "Expected paused on cycle %d" % i)
		lifecycle.notification(Node.NOTIFICATION_APPLICATION_RESUMED)
		_expect(not lifecycle.is_paused, "Expected resumed on cycle %d" % i)

	_expect(pause_events == 20, "Expected 20 pause events, got %d" % pause_events)
	_expect(resume_events == 20, "Expected 20 resume events, got %d" % resume_events)
	_expect(lifecycle.resume_count == 20, "Expected resume_count == 20")

	# 2. Android back button emits back_requested
	lifecycle.notification(Node.NOTIFICATION_WM_GO_BACK_REQUEST)
	_expect(back_events == 1, "Expected back_requested to emit once")

	# 3. Edge-to-edge safe-area margin calculation
	var margins: Dictionary = LifecycleScript.compute_safe_margins(
		Vector2i(2340, 1080),
		Rect2i(80, 0, 2220, 1050)
	)
	_expect(margins["left"] == 80, "Expected left cutout margin 80")
	_expect(margins["top"] == 0, "Expected top margin 0")
	_expect(margins["right"] == 40, "Expected right margin 40")
	_expect(margins["bottom"] == 30, "Expected bottom gesture margin 30")

	lifecycle.queue_free()
	for failure in failures:
		push_error(failure)
	print("android_lifecycle_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
