shader_type canvas_item;
render_mode unshaded, blend_disabled;

// The sea: deep and shallow water with a glow along the coasts, from the masks terrain_bake.py makes.

uniform sampler2D sea_map : filter_linear_mipmap, repeat_disable;
uniform vec4 deep : source_color = vec4(0.05, 0.15, 0.26, 1.0);
uniform vec4 shallow : source_color = vec4(0.18, 0.48, 0.58, 1.0);
uniform vec4 foam : source_color = vec4(0.5, 0.77, 0.8, 1.0);

void fragment() {
	vec3 mask = texture(sea_map, UV).rgb;
	COLOR = vec4(mix(deep.rgb, shallow.rgb, mask.r) * mask.b * 1.2 + foam.rgb * mask.g * 0.45, 1.0);
}
