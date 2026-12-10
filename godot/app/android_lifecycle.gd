class_name AndroidLifecycle
extends Node

## Handles Android back button, app pause/resume, and edge-to-edge safe areas (GD27, #760).

signal back_requested()
signal app_paused()
signal app_resumed()

var is_paused: bool = false
var resume_count: int = 0


func _notification(what: int) -> void:
	match what:
		NOTIFICATION_WM_GO_BACK_REQUEST:
			back_requested.emit()
		NOTIFICATION_APPLICATION_PAUSED, NOTIFICATION_APPLICATION_FOCUS_OUT:
			set_paused(true)
		NOTIFICATION_APPLICATION_RESUMED, NOTIFICATION_APPLICATION_FOCUS_IN:
			set_paused(false)


func set_paused(paused: bool) -> void:
	if paused == is_paused:
		return
	is_paused = paused
	if is_paused:
		app_paused.emit()
	else:
		resume_count += 1
		app_resumed.emit()


static func compute_safe_margins(screen_size: Vector2i, safe_rect: Rect2i) -> Dictionary:
	if screen_size.x <= 0 or screen_size.y <= 0 or safe_rect.size.x <= 0 or safe_rect.size.y <= 0:
		return {"left": 0, "top": 0, "right": 0, "bottom": 0}
	var left := maxi(0, safe_rect.position.x)
	var top := maxi(0, safe_rect.position.y)
	var right := maxi(0, screen_size.x - (safe_rect.position.x + safe_rect.size.x))
	var bottom := maxi(0, screen_size.y - (safe_rect.position.y + safe_rect.size.y))
	return {"left": left, "top": top, "right": right, "bottom": bottom}
