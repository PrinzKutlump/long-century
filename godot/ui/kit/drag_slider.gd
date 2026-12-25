extends "res://ui/scroll_slider.gd"
## The kit's slider track: scroll_slider's touch rules, with the finger mapped to the knob's centre.

const T = preload("res://ui/kit/tokens.gd")


func _set_from(x: float) -> void:
	var span := maxf(size.x - T.KNOB, 1.0)
	value = lerpf(min_value, max_value, clampf((x - T.KNOB / 2.0) / span, 0.0, 1.0))
