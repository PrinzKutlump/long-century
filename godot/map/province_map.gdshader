shader_type canvas_item;
render_mode unshaded;

uniform sampler2D province_ids : filter_nearest, repeat_disable;
uniform sampler2D province_owners : filter_nearest, repeat_disable;
uniform sampler2D owner_colours : source_color, filter_nearest, repeat_disable;
uniform int selected = 0;

void fragment() {
	ivec2 size = textureSize(province_ids, 0);
	ivec2 pixel = clamp(ivec2(UV * vec2(size)), ivec2(0), size - 1);
	ivec2 bytes = ivec2(round(texelFetch(province_ids, pixel, 0).rg * 255.0));
	int province = bytes.x + bytes.y * 256;
	int owner = int(round(texelFetch(province_owners, bytes, 0).r * 255.0));
	vec4 base_colour = texelFetch(owner_colours, ivec2(owner, 0), 0);
	COLOR = province != 0 && province == selected ? mix(base_colour, vec4(1.0), 0.32) : base_colour;
}
