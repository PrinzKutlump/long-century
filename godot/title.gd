extends Label

## Shows the title briefly, then opens the province map (GD3).

const MAP_SCENE = "res://map/map.tscn"


func _ready() -> void:
	await get_tree().create_timer(0.8).timeout
	if ResourceLoader.exists(MAP_SCENE):
		get_tree().change_scene_to_file(MAP_SCENE)
