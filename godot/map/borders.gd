extends MeshInstance2D
# Throwaway stress test: loads a pre-baked border mesh and keeps lines one screen width.
var map: Node

func setup(owner_map: Node) -> void:
	map = owner_map
	var dir := "res://map/generated/"
	if not FileAccess.file_exists(dir + "borders_pos.bin"):
		return
	var t := Time.get_ticks_msec()
	var arrays := []
	arrays.resize(Mesh.ARRAY_MAX)
	var pos := FileAccess.get_file_as_bytes(dir + "borders_pos.bin").to_float32_array()
	var nor := FileAccess.get_file_as_bytes(dir + "borders_nor.bin").to_float32_array()
	var col := FileAccess.get_file_as_bytes(dir + "borders_col.bin").to_float32_array()
	var v2 := PackedVector2Array(); v2.resize(pos.size() / 2)
	var uv := PackedVector2Array(); uv.resize(pos.size() / 2)
	var cc := PackedColorArray(); cc.resize(pos.size() / 2)
	for i in v2.size():
		v2[i] = Vector2(pos[2 * i], pos[2 * i + 1])
		uv[i] = Vector2(nor[2 * i], nor[2 * i + 1])
		cc[i] = Color(col[4 * i], col[4 * i + 1], 0, 1)
	arrays[Mesh.ARRAY_VERTEX] = v2
	arrays[Mesh.ARRAY_TEX_UV] = uv
	arrays[Mesh.ARRAY_COLOR] = cc
	arrays[Mesh.ARRAY_INDEX] = FileAccess.get_file_as_bytes(dir + "borders_idx.bin").to_int32_array()
	var m := ArrayMesh.new()
	m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
	mesh = m
	material = ShaderMaterial.new()
	material.shader = load("res://map/borders.gdshader")
	print("Border mesh: %d vertices, built in %d ms" % [v2.size(), Time.get_ticks_msec() - t])

func _process(_d: float) -> void:
	if material and map:
		material.set_shader_parameter("zoom", map.zoom)
		material.set_shader_parameter("fit", map.fit_scale)
