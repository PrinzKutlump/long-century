shader_type canvas_item;
render_mode unshaded;

// Land fills over the terrain. Each corner carries its province id, and the colour is looked up from the
// owner table, so a change of owner or a selection edits one texel and rebuilds nothing.

uniform sampler2D owner_map : filter_nearest, repeat_disable;    // R8 per id: owner index / 255
uniform sampler2D palette_map : filter_nearest, repeat_disable;  // one colour per owner index
uniform sampler2D ground_map : filter_linear_mipmap, repeat_disable;  // natural land colour
uniform sampler2D shade_map : filter_linear_mipmap, repeat_disable;   // relief light and shadow / 1.4
uniform vec2 map_size = vec2(4096.0, 2669.0);
uniform float terrain = 0.0;       // 0 when there are no terrain pictures
uniform float ground_share = 0.3;  // how much natural colour shows through the nation colour
uniform sampler2D sea_map : filter_linear_mipmap, repeat_disable;  // as sea.gdshader, for inland seas and lakes
uniform vec4 deep : source_color = vec4(0.05, 0.15, 0.26, 1.0);
uniform vec4 shallow : source_color = vec4(0.18, 0.48, 0.58, 1.0);
uniform vec4 foam : source_color = vec4(0.5, 0.77, 0.8, 1.0);
uniform int selected = 0;
uniform float lighten = 0.3;

varying flat vec4 paint;
varying flat float relief;  // 0 without terrain
varying flat float water;
varying vec2 at;

void vertex() {
	int id = int(UV.x + 0.5);
	int owner = int(texelFetch(owner_map, ivec2(id, 0), 0).r * 255.0 + 0.5);
	paint = texelFetch(palette_map, ivec2(owner, 0), 0);
	relief = terrain;
	water = id == 0 ? terrain : 0.0;
	if (id > 0 && id == selected) {
		paint.rgb = mix(paint.rgb, vec3(1.0), lighten);
	}
	at = VERTEX / map_size;
}

void fragment() {
	if (water > 0.5) {
		vec3 mask = texture(sea_map, at).rgb;
		COLOR = vec4(mix(deep.rgb, shallow.rgb, mask.r) * mask.b * 1.2 + foam.rgb * mask.g * 0.45, 1.0);
	} else {
		vec3 ground = texture(ground_map, at).rgb;
		vec3 laid = mix(paint.rgb, ground * 0.9, ground_share) * texture(shade_map, at).r * 1.32;
		COLOR = vec4(mix(paint.rgb, laid, relief), 1.0);
	}
}
