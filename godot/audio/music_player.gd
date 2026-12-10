class_name MusicPlayer
extends Node

## Adaptive 3-layer era & mood music player ported from src/ui_music.js (GD26, #759).
## Supports stereo OGG/Opus stems (B72) and falls back to procedural stereo synth per era/mood.

const SAMPLE_RATE := 48000
const LAYERS: PackedStringArray = ["mel", "har", "rhy"]

const ERAS: Dictionary = {
	1836: {"bpm": 66, "wave": "sine", "root": 57, "sc": [0, 2, 4, 7, 9], "h": "triangle"},
	1848: {"bpm": 76, "wave": "triangle", "root": 55, "sc": [0, 2, 3, 5, 7, 8, 10], "h": "sine"},
	1871: {"bpm": 104, "wave": "sawtooth", "root": 53, "sc": [0, 2, 4, 5, 7, 9, 11], "h": "square"},
	1914: {"bpm": 120, "wave": "square", "root": 55, "sc": [0, 2, 4, 7, 9, 10], "h": "triangle"},
}

const MOOD_GAINS: Dictionary = {
	"peace": {"mel": 0.55, "har": 0.50, "rhy": 0.00},
	"tension": {"mel": 0.30, "har": 0.20, "rhy": 0.45},
	"war": {"mel": 0.50, "har": 0.45, "rhy": 1.00},
	"crisis": {"mel": 0.00, "har": 0.80, "rhy": 0.00},
}

var stems: Dictionary = {}
var level: float = 0.0
var app_active: bool = true
var running: bool = false
var era: int = 1836
var mood: String = "peace"
var layer_gains: Dictionary = {"mel": 0.0, "har": 0.0, "rhy": 0.0}
var _players: Dictionary = {}
var _synth_cache: Dictionary = {}


func _ready() -> void:
	for k in LAYERS:
		var player := AudioStreamPlayer.new()
		player.name = "Music_" + k
		add_child(player)
		_players[k] = player


static func era_of(year: int) -> int:
	if year < 1848:
		return 1836
	if year < 1871:
		return 1848
	if year < 1914:
		return 1871
	return 1914


static func mood_of(at_war: bool, infamy: float, in_crisis: bool, top_movement: int = 0) -> String:
	if in_crisis:
		return "crisis"
	if at_war:
		return "war"
	if infamy >= 15.0 or top_movement > 2000:
		return "tension"
	return "peace"


static func validate_music_stream(stream: AudioStream) -> bool:
	if stream == null:
		return false
	if stream is AudioStreamWAV:
		var wav := stream as AudioStreamWAV
		return wav.stereo and wav.mix_rate >= SAMPLE_RATE
	if stream.has_method("is_monophonic"):
		return not bool(stream.call("is_monophonic"))
	return true


func set_level(value: float) -> void:
	level = clampf(value, 0.0, 1.0)
	if level <= 0.0 or not app_active:
		stop()
	elif running:
		_apply_volumes()


func set_app_active(active: bool) -> void:
	app_active = active
	if not app_active:
		stop()
	elif level > 0.0 and running:
		_apply_volumes()


func start(year: int = 1836, at_war: bool = false, infamy: float = 0.0, in_crisis: bool = false, top_movement: int = 0) -> void:
	era = era_of(year)
	mood = mood_of(at_war, infamy, in_crisis, top_movement)
	if level <= 0.0 or not app_active:
		running = false
		stop()
		return
	running = true
	_load_era_layers(era, mood)
	_apply_gains(mood)
	_apply_volumes()
	for k in LAYERS:
		var player: AudioStreamPlayer = _players[k]
		if player.stream != null and not player.playing:
			player.play()


func stop() -> void:
	running = false
	for k in LAYERS:
		if _players.has(k):
			var player: AudioStreamPlayer = _players[k]
			player.stop()


func update_state(year: int, at_war: bool, infamy: float, in_crisis: bool, top_movement: int = 0) -> void:
	if level <= 0.0 or not app_active:
		if running:
			stop()
		return
	var next_era := era_of(year)
	var next_mood := mood_of(at_war, infamy, in_crisis, top_movement)
	if not running:
		start(year, at_war, infamy, in_crisis, top_movement)
		return
	if next_era != era:
		era = next_era
		mood = next_mood
		_load_era_layers(era, mood)
		_apply_gains(mood)
		_apply_volumes()
		for k in LAYERS:
			var player: AudioStreamPlayer = _players[k]
			if player.stream != null:
				player.play()
	elif next_mood != mood:
		mood = next_mood
		_apply_gains(mood)
		_apply_volumes()


func get_state() -> Dictionary:
	return {
		"on": running,
		"era": era,
		"mood": mood,
		"layers": LAYERS.size(),
		"vol": level,
		"gains": layer_gains.duplicate(),
	}


func _apply_gains(active_mood: String) -> void:
	var target: Dictionary = MOOD_GAINS.get(active_mood, MOOD_GAINS["peace"])
	for k in LAYERS:
		layer_gains[k] = float(target.get(k, 0.0))


func _apply_volumes() -> void:
	var bus_scale := 0.6 * level
	for k in LAYERS:
		var player: AudioStreamPlayer = _players[k]
		var g := float(layer_gains.get(k, 0.0)) * bus_scale
		player.volume_db = -80.0 if g <= 0.0001 else linear_to_db(g)


func _load_era_layers(target_era: int, target_mood: String) -> void:
	var key := "%d.%s" % [target_era, target_mood]
	var stem_map: Dictionary = stems.get(key, {})
	for k in LAYERS:
		var stream: AudioStream = null
		var path: String = str(stem_map.get(k, ""))
		if not path.is_empty() and ResourceLoader.exists(path):
			var loaded := ResourceLoader.load(path)
			if loaded is AudioStream and validate_music_stream(loaded):
				stream = loaded
		if stream == null:
			stream = _get_synth_loop(target_era, k, target_mood == "war")
		_players[k].stream = stream


func _get_synth_loop(target_era: int, layer: String, is_war: bool) -> AudioStreamWAV:
	var cache_key := "%d.%s.%s" % [target_era, layer, "war" if is_war else "std"]
	if _synth_cache.has(cache_key):
		return _synth_cache[cache_key]
	var e: Dictionary = ERAS.get(target_era, ERAS[1836])
	var beat_dur := 60.0 / float(e["bpm"])
	var total_beats := 8
	var total_sec := beat_dur * total_beats
	var frame_count := maxi(1, int(round(total_sec * SAMPLE_RATE)))
	var mix := PackedFloat32Array()
	mix.resize(frame_count)
	var walk := [0, 2, 1, 3, 2, 4, 3, 1]
	var chord_roots := [0, 3, 4, 2]
	for b in range(total_beats):
		var t0 := b * beat_dur
		if layer == "mel" and b % 2 == 0:
			var midi := _degree(e, walk[(b >> 1) % 8] + 5)
			_add_synth_note(mix, _midi_hz(midi), t0, beat_dur * 1.8, str(e["wave"]), 0.16)
		elif layer == "har" and b % 4 == 0:
			var r: int = chord_roots[(b >> 2) % 4]
			for d in [0, 2, 4]:
				var midi := _degree(e, r + d) - 12
				_add_synth_note(mix, _midi_hz(midi), t0, beat_dur * 3.8, str(e["h"]), 0.08)
		elif layer == "rhy":
			_add_rhythm_hit(mix, t0, 0.8 if is_war else 0.5)
			if is_war:
				_add_rhythm_hit(mix, t0 + beat_dur * 0.5, 0.35)
	var wav := _encode_stereo_loop(mix)
	_synth_cache[cache_key] = wav
	return wav


func _degree(e: Dictionary, idx: int) -> int:
	var sc: Array = e["sc"]
	var n := sc.size()
	var mod := ((idx % n) + n) % n
	var oct := floori(float(idx) / float(n))
	return int(e["root"]) + int(sc[mod]) + 12 * oct


func _midi_hz(midi: int) -> float:
	return 440.0 * pow(2.0, float(midi - 69) / 12.0)


func _add_synth_note(mix: PackedFloat32Array, freq: float, start: float, dur: float, wave: String, gain: float) -> void:
	var start_idx := int(start * SAMPLE_RATE)
	var end_idx := mini(mix.size(), start_idx + int(dur * SAMPLE_RATE))
	var phase := 0.0
	for i in range(start_idx, end_idx):
		var t := float(i - start_idx) / SAMPLE_RATE
		var env := t / 0.04 if t < 0.04 else pow(0.0001, clampf((t - 0.04) / maxf(0.01, dur - 0.04), 0.0, 1.0))
		phase += TAU * freq / SAMPLE_RATE
		var p := fposmod(phase, TAU) / TAU
		var s := sin(phase)
		if wave == "square":
			s = 1.0 if p < 0.5 else -1.0
		elif wave == "triangle":
			s = 1.0 - 4.0 * absf(p - 0.5)
		elif wave == "sawtooth":
			s = 2.0 * p - 1.0
		mix[i] = clampf(mix[i] + s * env * gain, -1.0, 1.0)


func _add_rhythm_hit(mix: PackedFloat32Array, start: float, gain: float) -> void:
	var start_idx := int(start * SAMPLE_RATE)
	var dur := 0.25
	var end_idx := mini(mix.size(), start_idx + int(dur * SAMPLE_RATE))
	var phase := 0.0
	for i in range(start_idx, end_idx):
		var t := float(i - start_idx) / SAMPLE_RATE
		var freq := 120.0 * pow(40.0 / 120.0, clampf(t / 0.18, 0.0, 1.0))
		var env := pow(0.0001, clampf(t / dur, 0.0, 1.0))
		phase += TAU * freq / SAMPLE_RATE
		mix[i] = clampf(mix[i] + sin(phase) * env * gain, -1.0, 1.0)


func _encode_stereo_loop(mono: PackedFloat32Array) -> AudioStreamWAV:
	var pcm := PackedByteArray()
	pcm.resize(mono.size() * 4)
	for i in range(mono.size()):
		var s := clampi(int(round(mono[i] * 32767.0)), -32768, 32767)
		var lo := s & 0xFF
		var hi := (s >> 8) & 0xFF
		var base := i * 4
		pcm[base] = lo
		pcm[base + 1] = hi
		pcm[base + 2] = lo
		pcm[base + 3] = hi
	var wav := AudioStreamWAV.new()
	wav.format = AudioStreamWAV.FORMAT_16_BITS
	wav.mix_rate = SAMPLE_RATE
	wav.stereo = true
	wav.loop_mode = AudioStreamWAV.LOOP_FORWARD
	wav.loop_end = mono.size()
	wav.data = pcm
	return wav
