class_name AudioManager
extends Node

## Coordinates SoundCues and MusicPlayer with the shared Sound & music level (Off=0, Low=0.35, Medium=0.7).

const SoundCuesScript = preload("res://audio/sound_cues.gd")
const MusicPlayerScript = preload("res://audio/music_player.gd")

const LEVEL_OFF := 0.0
const LEVEL_LOW := 0.35
const LEVEL_MEDIUM := 0.7

var cues: Node
var music: Node
var level: float = LEVEL_OFF


func _ready() -> void:
	cues = SoundCuesScript.new()
	cues.name = "SoundCues"
	add_child(cues)

	music = MusicPlayerScript.new()
	music.name = "MusicPlayer"
	add_child(music)

	set_level(LEVEL_OFF)


func _notification(what: int) -> void:
	if what == NOTIFICATION_APPLICATION_FOCUS_OUT or what == NOTIFICATION_APPLICATION_PAUSED:
		set_app_active(false)
	elif what == NOTIFICATION_APPLICATION_FOCUS_IN or what == NOTIFICATION_APPLICATION_RESUMED:
		set_app_active(true)


func set_level(value: float) -> void:
	level = clampf(value, 0.0, 1.0)
	cues.set_level(level)
	music.set_level(level)
	if level <= 0.0:
		music.stop()


func set_app_active(active: bool) -> void:
	cues.set_app_active(active)
	music.set_app_active(active)


func play_cue(cue_name: String) -> bool:
	return cues.play(cue_name)


func update_music(year: int, at_war: bool = false, infamy: float = 0.0, in_crisis: bool = false, top_movement: int = 0) -> void:
	music.update_state(year, at_war, infamy, in_crisis, top_movement)


func get_state() -> Dictionary:
	return {
		"level": level,
		"enabled": cues.is_enabled(),
		"music": music.get_state(),
	}
