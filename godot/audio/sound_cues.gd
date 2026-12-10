class_name SoundCues
extends Node

## Era sound cues ported from src/ui_audio.js (GD26, #759).
## Synthesizes all 6 JS cues at 48 kHz stereo and respects the shared sound level (off by default).

const SAMPLE_RATE := 48000
const CUE_NAMES: PackedStringArray = ["seal", "tap", "tick", "bell", "drum", "victory"]

var level: float = 0.0
var app_active: bool = true
var _streams: Dictionary = {}
var _players: Dictionary = {}
var _rng := RandomNumberGenerator.new()


func _ready() -> void:
	_rng.seed = 0x4C43534E
	_build_cues()


func is_enabled() -> bool:
	return app_active and level > 0.0


func set_level(value: float) -> void:
	level = clampf(value, 0.0, 1.0)
	_sync_players()


func set_app_active(active: bool) -> void:
	app_active = active
	_sync_players()


func play(cue_name: String) -> bool:
	if not is_enabled():
		return false
	if not _streams.has(cue_name):
		return false
	var player: AudioStreamPlayer = _get_or_create_player(cue_name)
	player.volume_db = linear_to_db(level)
	player.play()
	return true


func get_cue_stream(cue_name: String) -> AudioStreamWAV:
	return _streams.get(cue_name, null)


func _sync_players() -> void:
	var active := is_enabled()
	for cue_name in _players:
		var player: AudioStreamPlayer = _players[cue_name]
		if not active:
			player.stop()
		else:
			player.volume_db = linear_to_db(level)


func _get_or_create_player(cue_name: String) -> AudioStreamPlayer:
	if _players.has(cue_name):
		return _players[cue_name]
	var player := AudioStreamPlayer.new()
	player.name = "Cue_" + cue_name
	player.stream = _streams[cue_name]
	add_child(player)
	_players[cue_name] = player
	return player


func _build_cues() -> void:
	_streams["seal"] = _render_tones([
		{"freq": 196.0, "start": 0.0, "dur": 0.14, "wave": "triangle", "gain": 0.08, "to": 0.0},
		{"freq": 293.66, "start": 0.05, "dur": 0.22, "wave": "sine", "gain": 0.06, "to": 0.0},
	], 0.32)
	_streams["tap"] = _render_tones([
		{"freq": 1400.0, "start": 0.0, "dur": 0.03, "wave": "square", "gain": 0.12, "to": 0.0},
	], 0.08)
	_streams["tick"] = _render_tones([
		{"freq": 2000.0, "start": 0.0, "dur": 0.025, "wave": "triangle", "gain": 0.35, "to": 0.0},
	], 0.075)
	_streams["bell"] = _render_tones([
		{"freq": 392.0, "start": 0.0, "dur": 1.6, "wave": "sine", "gain": 0.35, "to": 0.0},
		{"freq": 784.0, "start": 0.0, "dur": 1.0, "wave": "sine", "gain": 0.12, "to": 0.0},
	], 1.65)
	_streams["drum"] = _render_tones([
		{"freq": 110.0, "start": 0.0, "dur": 0.4, "wave": "sine", "gain": 0.8, "to": 45.0},
		{"freq": 0.0, "start": 0.0, "dur": 0.2, "wave": "noise", "gain": 0.4, "to": 0.0},
	], 0.45)
	_streams["victory"] = _render_tones([
		{"freq": 523.0, "start": 0.0, "dur": 0.25, "wave": "triangle", "gain": 0.3, "to": 0.0},
		{"freq": 784.0, "start": 0.2, "dur": 0.4, "wave": "triangle", "gain": 0.3, "to": 0.0},
	], 0.65)


func _render_tones(tones: Array, total_sec: float) -> AudioStreamWAV:
	var frame_count := maxi(1, int(ceil(total_sec * SAMPLE_RATE)))
	var mix := PackedFloat32Array()
	mix.resize(frame_count)
	for tone in tones:
		_mix_tone(mix, tone)
	return _encode_stereo_wav(mix)


func _mix_tone(mix: PackedFloat32Array, tone: Dictionary) -> void:
	var start_idx := int(tone["start"] * SAMPLE_RATE)
	var dur: float = maxf(0.001, float(tone["dur"]))
	var end_idx := mini(mix.size(), start_idx + int((dur + 0.05) * SAMPLE_RATE))
	var f0: float = float(tone["freq"])
	var f1: float = float(tone["to"])
	var gain: float = float(tone["gain"])
	var wave: String = str(tone["wave"])
	var phase := 0.0
	for i in range(start_idx, end_idx):
		var t := float(i - start_idx) / SAMPLE_RATE
		if t > dur:
			break
		var env := _envelope(t, dur, wave == "noise")
		var sample := 0.0
		if wave == "noise":
			sample = (_rng.randf() * 2.0 - 1.0) * (1.0 - t / dur) * gain
		else:
			var freq := f0
			if f1 > 0.0 and f0 > 0.0:
				freq = f0 * pow(f1 / f0, t / dur)
			phase += TAU * freq / SAMPLE_RATE
			sample = _osc(wave, phase) * env * gain
		mix[i] = clampf(mix[i] + sample, -1.0, 1.0)


func _envelope(t: float, dur: float, is_noise: bool) -> float:
	if is_noise:
		return maxf(0.0, 1.0 - t / dur)
	if t < 0.01:
		return lerpf(0.0001, 1.0, t / 0.01)
	var decay_t := (t - 0.01) / maxf(0.001, dur - 0.01)
	return pow(0.0001, clampf(decay_t, 0.0, 1.0))


func _osc(wave: String, phase: float) -> float:
	var p := fposmod(phase, TAU) / TAU
	match wave:
		"square":
			return 1.0 if p < 0.5 else -1.0
		"triangle":
			return 1.0 - 4.0 * absf(p - 0.5)
		"sawtooth":
			return 2.0 * p - 1.0
		_:
			return sin(phase)


func _encode_stereo_wav(mono: PackedFloat32Array) -> AudioStreamWAV:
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
	wav.data = pcm
	return wav
