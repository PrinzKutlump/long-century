extends SceneTree

const AudioManagerScript = preload("res://audio/audio_manager.gd")
const MusicPlayerScript = preload("res://audio/music_player.gd")
const SoundCuesScript = preload("res://audio/sound_cues.gd")

var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var manager := AudioManagerScript.new()
	root.add_child(manager)
	await process_frame

	# 1. Default state: sound off (level = 0.0)
	_expect(is_equal_approx(manager.level, 0.0), "Default sound level must be 0.0 (off)")
	_expect(not manager.cues.is_enabled(), "Sound must be disabled by default")
	_expect(not manager.play_cue("tap"), "Playing cue while sound is off must return false")
	manager.update_music(1836, false, 0.0, false)
	_expect(not manager.music.running, "Music must stay stopped while sound is off")

	# 2. All 6 JS cues exist and are 48 kHz stereo (B72)
	for cue_name in SoundCuesScript.CUE_NAMES:
		var stream: AudioStreamWAV = manager.cues.get_cue_stream(cue_name)
		_expect(stream != null, "Missing cue stream: " + cue_name)
		if stream != null:
			_expect(stream.stereo, "Cue must be stereo: " + cue_name)
			_expect(stream.mix_rate == 48000, "Cue must be 48 kHz: " + cue_name)
			_expect(stream.data.size() > 0, "Cue PCM data empty: " + cue_name)

	# 3. Turning sound on enables cues and music
	manager.set_level(AudioManagerScript.LEVEL_LOW)
	_expect(manager.cues.is_enabled(), "Sound should be enabled at LEVEL_LOW")
	for cue_name in SoundCuesScript.CUE_NAMES:
		_expect(manager.play_cue(cue_name), "Cue should play when enabled: " + cue_name)
	manager.update_music(1836, false, 0.0, false)
	_expect(manager.music.running, "Music should start when sound is on")
	_expect(manager.music.era == 1836 and manager.music.mood == "peace", "Expected 1836 peace")

	# 4. Era and mood transitions match src/ui_music.js
	manager.update_music(1855, false, 18.0, false)
	_expect(manager.music.era == 1848 and manager.music.mood == "tension", "Expected 1848 tension")
	manager.update_music(1885, true, 0.0, false)
	_expect(manager.music.era == 1871 and manager.music.mood == "war", "Expected 1871 war")
	manager.update_music(1916, true, 0.0, true)
	_expect(manager.music.era == 1914 and manager.music.mood == "crisis", "Expected 1914 crisis")

	# 5. B72 stereo check helper rejects mono streams
	var mono := AudioStreamWAV.new()
	mono.stereo = false
	mono.mix_rate = 48000
	_expect(not MusicPlayerScript.validate_music_stream(mono), "Mono stream must fail B72 validation")
	var stereo := AudioStreamWAV.new()
	stereo.stereo = true
	stereo.mix_rate = 48000
	_expect(MusicPlayerScript.validate_music_stream(stereo), "Stereo 48 kHz stream must pass B72 validation")

	# 6. App backgrounding pauses playback; turning sound off stops music
	manager.set_app_active(false)
	_expect(not manager.cues.is_enabled(), "Backgrounded app must disable cues")
	_expect(not manager.music.running, "Backgrounded app must stop music")
	manager.set_app_active(true)
	manager.set_level(AudioManagerScript.LEVEL_OFF)
	_expect(not manager.play_cue("seal"), "Setting level to OFF must block cues")
	_expect(not manager.music.running, "Setting level to OFF must stop music")

	manager.queue_free()
	for failure in failures:
		push_error(failure)
	print("audio_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
