extends SceneTree

## AUD1b (B406): music and cue playback test for the Godot audio manager.
## Uses the procedural fallback loops and cues, so it needs no media files or network.
## Run headless: godot --headless --path godot --script res://tests/audio_playback_test.gd

const AudioManagerScript = preload("res://audio/audio_manager.gd")
const MusicPlayerScript = preload("res://audio/music_player.gd")
const SoundCuesScript = preload("res://audio/sound_cues.gd")

const LICENCE_SLOTS := [
	"menu", "peace_1836", "peace_1848", "war", "crisis", "victory", "procedural",
]
const TRANSITIONS := [
	[1836, false, 0.0, false, 1836, "peace"],
	[1855, false, 18.0, false, 1848, "tension"],
	[1885, true, 0.0, false, 1871, "war"],
	[1916, true, 0.0, true, 1914, "crisis"],
]

var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var manager := AudioManagerScript.new()
	root.add_child(manager)
	await process_frame

	_check_licences(manager)
	_check_off_state(manager)
	_check_cue_playback(manager)
	_check_music_playback(manager)
	_check_backgrounding(manager)

	manager.queue_free()
	for failure in failures:
		push_error(failure)
	print("audio_playback_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _check_licences(manager: Node) -> void:
	for slot: String in LICENCE_SLOTS:
		var line: String = manager.track_licence(slot)
		_expect(not line.is_empty(), "missing licence line for " + slot)
		_expect(line != "procedural", "known slot fell back to procedural: " + slot)
	_expect(manager.track_licence("unknown") == manager.track_licence("procedural"),
		"unknown slot should use the procedural licence line")


func _check_off_state(manager: Node) -> void:
	_expect(is_equal_approx(manager.level, 0.0), "sound must start off")
	_expect(not manager.cues.is_enabled(), "cues must be disabled when off")
	_expect(not manager.play_cue("tap"), "cues must not play while off")
	manager.update_music(1836, false, 0.0, false)
	_expect(not manager.music.running, "music must stay stopped while off")


func _check_cue_playback(manager: Node) -> void:
	manager.set_level(AudioManagerScript.LEVEL_LOW)
	_expect(manager.cues.is_enabled(), "cues must be enabled when sound is on")
	for cue_name: String in SoundCuesScript.CUE_NAMES:
		_expect(manager.play_cue(cue_name), "cue should play: " + cue_name)
		var player: AudioStreamPlayer = manager.cues._players.get(cue_name, null)
		_expect(player != null, "cue player missing: " + cue_name)
		if player == null:
			continue
		_expect(player.playing, "cue player not playing: " + cue_name)
		var stream: AudioStreamWAV = player.stream as AudioStreamWAV
		_expect(stream != null and stream.stereo and stream.mix_rate == 48000,
			"cue stream is not 48 kHz stereo: " + cue_name)
		if stream != null:
			_expect(stream.data.size() > 0, "cue stream has no PCM data: " + cue_name)


func _check_music_playback(manager: Node) -> void:
	for item: Array in TRANSITIONS:
		manager.update_music(int(item[0]), bool(item[1]), float(item[2]), bool(item[3]))
		_expect(manager.music.running, "music should be running for year %s" % item[0])
		_expect(manager.music.era == int(item[4]), "wrong era for year %s" % item[0])
		_expect(manager.music.mood == str(item[5]), "wrong mood for year %s" % item[0])
		for layer: String in MusicPlayerScript.LAYERS:
			var player: AudioStreamPlayer = manager.music._players.get(layer, null)
			_expect(player != null, "music layer missing: " + layer)
			if player == null:
				continue
			_expect(player.playing, "music layer not playing: " + layer)
			var stream: AudioStreamWAV = player.stream as AudioStreamWAV
			_expect(stream != null and stream.stereo and stream.mix_rate == 48000,
				"music layer stream is not 48 kHz stereo: " + layer)
			if stream != null:
				_expect(stream.loop_mode == AudioStreamWAV.LOOP_FORWARD, "music layer not looping: " + layer)
				_expect(stream.data.size() > 0, "music layer has no PCM data: " + layer)
	var state: Dictionary = manager.get_state()
	_expect(state.has("music") and state["music"].has("layers"), "audio state missing music layers")
	_expect(int(state["music"].get("layers", 0)) == MusicPlayerScript.LAYERS.size(), "wrong layer count")


func _check_backgrounding(manager: Node) -> void:
	manager.set_app_active(false)
	_expect(not manager.cues.is_enabled(), "background must disable cues")
	_expect(not manager.music.running, "background must stop music")
	for layer: String in MusicPlayerScript.LAYERS:
		var player: AudioStreamPlayer = manager.music._players[layer]
		_expect(not player.playing, "background must stop layer: " + layer)
	manager.set_app_active(true)
	manager.set_level(AudioManagerScript.LEVEL_OFF)
	_expect(not manager.play_cue("seal"), "off must block cues after resume")
	_expect(not manager.music.running, "off must stop music after resume")


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
