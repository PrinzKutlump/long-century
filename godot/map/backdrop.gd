extends Node2D

# Neutral ground for all land (owner, 23 Dec 2026). The 415 province shapes cover only part of
# the world, so this is drawn under them: land with no province no longer reads as sea.
# Drawing only: it has no province ids, taps on it behave like sea, and the sim never sees it.

const LAND = preload("res://map/land.gd")

# The mask edge is re-sharpened on screen, so coasts stay crisp at any zoom and cost one quad.
const EDGE_SHADER := """shader_type canvas_item;
void fragment() {
	float a = texture(TEXTURE, UV).r;
	float w = max(fwidth(a) * 0.75, 0.001);
	COLOR = vec4(COLOR.rgb, smoothstep(0.5 - w, 0.5 + w, a));
}
"""

var ground := TextureRect.new()
var vertex_count := 0  # gap pieces only


func load_land(mask: Texture2D, size: Vector2, colour: Color) -> void:
	var shader := Shader.new()
	shader.code = EDGE_SHADER
	var shade := ShaderMaterial.new()
	shade.shader = shader
	ground.texture = mask
	ground.size = size
	ground.material = shade
	ground.self_modulate = colour
	ground.mouse_filter = Control.MOUSE_FILTER_IGNORE
	ground.show_behind_parent = true
	add_child(ground)


var gap_shapes := PackedInt32Array()  # shape id of each gap piece
var gap_owners := PackedInt32Array()  # its owner colour slot
var gap_corners: Array = []
var palette: Array = []
var _mesh: ArrayMesh


# Pieces of land the province shapes miss; each takes the colour of the shape it belongs to.
func load_gaps(gaps: Array, fills: Array, colours: Array) -> void:
	palette = colours
	gap_shapes.clear()
	gap_owners.clear()
	gap_corners.clear()
	vertex_count = 0
	for gap: Dictionary in gaps:
		var ring: Array = gap.r
		var outline := PackedVector2Array()
		for index in range(0, ring.size(), 2):
			outline.append(Vector2(ring[index], ring[index + 1]))
		var corners := LAND.triangles_for(outline)
		if corners.is_empty():
			continue
		gap_shapes.append(int(gap.i))
		gap_owners.append(int(fills[int(gap.i) - 1].o))
		gap_corners.append(corners)
		vertex_count += corners.size()
	_rebuild()


func sync_owners(owners: PackedInt32Array) -> void:
	var changed := false
	for index in gap_shapes.size():
		var owner: int = owners[gap_shapes[index] - 1]
		changed = changed or gap_owners[index] != owner
		gap_owners[index] = owner
	if changed:
		_rebuild()


func change_owner(province: int, owner: int) -> void:
	var changed := false
	for index in gap_shapes.size():
		if gap_shapes[index] == province and gap_owners[index] != owner:
			gap_owners[index] = owner
			changed = true
	if changed:
		_rebuild()


func _rebuild() -> void:
	var vertices := PackedVector2Array()
	var colours := PackedColorArray()
	for index in gap_corners.size():
		var colour := Color.html(palette[gap_owners[index]])
		for corner in gap_corners[index]:
			vertices.append(corner)
			colours.append(colour)
	_mesh = null
	if not vertices.is_empty():
		var arrays := []
		arrays.resize(Mesh.ARRAY_MAX)
		arrays[Mesh.ARRAY_VERTEX] = vertices
		arrays[Mesh.ARRAY_COLOR] = colours
		_mesh = ArrayMesh.new()
		_mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
	queue_redraw()


func _draw() -> void:
	if _mesh != null:
		draw_mesh(_mesh, null)
