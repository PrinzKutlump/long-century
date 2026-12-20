class_name AudioManager
extends Node

## Coordinates SoundCues and MusicPlayer with the shared Sound & music level (Off=0, Low=0.35, Medium=0.7).

const SoundCuesScript = preload("res://audio/sound_cues.gd")
const MusicPlayerScript = preload("res://audio/music_player.gd")

const LEVEL_OFF := 0.0
const LEVEL_LOW := 0.35
const LEVEL_MEDIUM := 0.7

## Licence line for every music slot (AUD1a, B405). No recorded stems ship yet: the
## fallback loops are synthesized in music_player.gd under the original CC0 rule.
const TRACK_LICENCES := {
	"menu": "Public Domain: Marche favorite du Sultan Mahmud, Donizetti, IMSLP PMLP410555",
	"peace_1836": "Public Domain: Nocturnes Op. 9, Chopin, Kistner 1832 PMLP02312",
	"peace_1848": "Public Domain: The Blue Danube Op. 314, Strauss II, pre-1900 score",
	"war": "Public Domain: The Stars and Stripes Forever, Sousa, 1897 PMLP03235",
	"crisis": "Public Domain: 3 Gymnopedies No. 1, Satie, BnF MS-8537 / 1895",
	"victory": "Public Domain: Rule, Britannia!, Arne, Waylett c.1740 PMLP146712",
	"procedural": "original (dedicated CC0): music_player.gd synth loops; sound_cues.gd cues",
}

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


func track_licence(slot: String) -> String:
	return str(TRACK_LICENCES.get(slot, TRACK_LICENCES["procedural"]))


func get_state() -> Dictionary:
	return {
		"level": level,
		"enabled": cues.is_enabled(),
		"music": music.get_state(),
	}
