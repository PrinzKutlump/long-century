extends RefCounted

## O9 (#2191): the settings that survive a restart: text size, palette and sound on or off.
## Screens preload this file; it is not an autoload, and only this file writes the cfg.

const Palettes = preload("res://map/palettes.gd")

static var path := "user://settings.cfg"
static var text_scale := 1.0
static var sound_on := true


## Resets to the defaults, then reads path. A missing file or key keeps the default.
static func load_and_apply() -> void:
	text_scale = 1.0
	sound_on = true
	Palettes.set_current("normal")
	var config := ConfigFile.new()
	if config.load(path) == OK:
		text_scale = clampf(float(config.get_value("display", "text_scale", 1.0)), 0.9, 1.5)
		sound_on = bool(config.get_value("audio", "sound_on", true))
		Palettes.set_current(str(config.get_value("display", "palette", "normal")))
	apply_sound()


## Writes the three values to path.
static func save() -> void:
	var config := ConfigFile.new()
	config.set_value("display", "text_scale", text_scale)
	config.set_value("display", "palette", Palettes.current)
	config.set_value("audio", "sound_on", sound_on)
	config.save(path)


## Mutes or unmutes the Master bus; the cues and their level stay as they are.
static func apply_sound() -> void:
	var master := AudioServer.get_bus_index("Master")
	if master >= 0:
		AudioServer.set_bus_mute(master, not sound_on)


## A base size at the chosen text size.
static func font_size(base: int) -> int:
	return roundi(base * text_scale)
