extends Node
## Caps the game at 60 frames a second, and 30 while the clock is paused and nobody is touching the screen.

const IDLE_SECONDS := 2.0

var enabled := DisplayServer.get_name() != "headless"
var _idle := 0.0


func _input(event: InputEvent) -> void:
	if event is InputEventScreenTouch or event is InputEventScreenDrag \
			or event is InputEventMouseButton or event is InputEventMouseMotion:
		_idle = 0.0
		if enabled and Engine.max_fps != 60:
			Engine.max_fps = 60


func _process(delta: float) -> void:
	if not enabled or not has_node("/root/CampaignHost"):
		return
	_idle += delta
	var paused: bool = bool(get_node("/root/CampaignHost").call("ClockState")["paused"])
	var wanted := 30 if paused and _idle >= IDLE_SECONDS else 60
	if Engine.max_fps != wanted:
		Engine.max_fps = wanted
