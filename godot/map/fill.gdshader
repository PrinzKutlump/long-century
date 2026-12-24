shader_type canvas_item;
render_mode unshaded;

// Land fills. Each corner carries its province id, and the colour is looked up from the owner table,
// so a change of owner or a selection edits one texel and rebuilds nothing.

uniform sampler2D owner_map : filter_nearest, repeat_disable;    // R8 per id: owner index / 255
uniform sampler2D palette_map : filter_nearest, repeat_disable;  // one colour per owner index
uniform int selected = 0;
uniform float lighten = 0.3;

varying flat vec4 paint;

void vertex() {
	int id = int(UV.x + 0.5);
	int owner = int(texelFetch(owner_map, ivec2(id, 0), 0).r * 255.0 + 0.5);
	paint = texelFetch(palette_map, ivec2(owner, 0), 0);
	if (id > 0 && id == selected) {
		paint.rgb = mix(paint.rgb, vec3(1.0), lighten);
	}
}

void fragment() {
	COLOR = paint;
}
