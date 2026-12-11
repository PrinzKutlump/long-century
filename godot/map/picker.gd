extends RefCounted

var size := Vector2i.ZERO
var ids := PackedByteArray()


func decode(image: Image) -> void:
	image.convert(Image.FORMAT_RG8)
	size = image.get_size()
	ids = image.get_data()


func province_at(pixel: Vector2i) -> int:
	if not Rect2i(Vector2i.ZERO, size).has_point(pixel):
		return 0
	return ids.decode_u16((pixel.y * size.x + pixel.x) * 2)
