shader_type canvas_item;
render_mode unshaded;

// Borders and coasts as thin quads with smooth edges. What a line is (coast, nation border, province
// line, the player's outline) is decided here from the two sides' current owners, so it stays right
// when land changes hands. Widths stay the same on screen at any zoom without rebuilding anything.
// Vertex data: UV = (left id * 1024 + right id, corner 0..3), COLOR.rg = the segment's direction.

const int GLOW = 0;
const int LINES = 1;

uniform sampler2D owner_map : filter_nearest, repeat_disable;
uniform int layer = 1;
uniform int player = -1;          // the player's owner index
uniform float width = 1.0;        // screen pixels: nation border, or the glow
uniform float coast_width = 1.0;
uniform float province_width = 0.0;  // 0 hides province lines
uniform float player_width = 1.0;
uniform float unit = 1.0;         // map units in one screen pixel
uniform float pixel = 0.4;        // screen pixels in one real pixel
uniform vec4 colour : source_color = vec4(0.0, 0.0, 0.0, 1.0);
uniform vec4 coast_colour : source_color = vec4(0.4, 0.5, 0.6, 1.0);
uniform vec4 province_colour : source_color = vec4(0.0, 0.0, 0.0, 0.5);
uniform vec4 player_colour : source_color = vec4(1.0, 0.8, 0.4, 1.0);

varying float across;
varying flat float half_width;
varying flat vec4 paint;

int owner_of(int id) {
	return int(texelFetch(owner_map, ivec2(id, 0), 0).r * 255.0 + 0.5);
}

void vertex() {
	int packed = int(UV.x + 0.5);
	int a = packed / 1024;
	int b = packed - a * 1024;
	bool coast = a == 0 || b == 0;
	int own_a = owner_of(a);
	int own_b = owner_of(b);
	bool show = false;
	float wide = width;
	paint = colour;
	if (layer == GLOW) {
		show = coast;
	} else if ((a != 0 && own_a == player && (b == 0 || own_b != player))
			|| (b != 0 && own_b == player && (a == 0 || own_a != player))) {
		// The player's own land against anything else, sea included.
		show = true;
		paint = player_colour;
		wide = player_width;
	} else if (coast) {
		show = true;
		paint = coast_colour;
		wide = coast_width;
	} else if (own_a != own_b) {
		show = true;
	} else {
		show = province_width > 0.0;
		paint = province_colour;
		wide = province_width;
	}
	int corner = int(UV.y + 0.5);
	float side = corner >= 2 ? 1.0 : -1.0;
	float end = (corner == 1 || corner == 3) ? 1.0 : -1.0;
	vec2 along = normalize(COLOR.rg * 2.0 - 1.0);
	half_width = wide * 0.5;
	float reach = half_width + pixel;
	across = side * reach;
	if (show) {
		// The small overrun past each end closes the notch at a bend.
		VERTEX += (vec2(-along.y, along.x) * side * reach + along * end * half_width * 0.6) * unit;
	} else {
		VERTEX = vec2(0.0);
	}
}

void fragment() {
	float cover = clamp((half_width - abs(across)) / pixel + 0.5, 0.0, 1.0);
	COLOR = vec4(paint.rgb, paint.a * cover);
}
