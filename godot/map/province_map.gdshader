shader_type canvas_item;
render_mode unshaded;

// Province id = R + G*256, read with texelFetch; owners compared as integers (MAPID1).
// Edges: the four nearest ID pixels vote with bilinear weights, colours with the same
// owner pool their votes, and the winner blends into the runner-up over about one screen
// pixel. This hides the pixel staircase without touching IDs or the tap picker (GD3c).

uniform sampler2D province_ids : filter_nearest, repeat_disable;
uniform sampler2D province_owners : filter_nearest, repeat_disable;
uniform sampler2D owner_colours : source_color, filter_nearest, repeat_disable;
uniform int selected = 0;

int province_at(ivec2 pixel, ivec2 size) {
	ivec2 bytes = ivec2(round(texelFetch(province_ids, clamp(pixel, ivec2(0), size - 1), 0).rg * 255.0));
	return bytes.x + bytes.y * 256;
}

// Colour key: owner byte, plus 256 for the selected province.
int key_of(int province) {
	int owner = int(round(texelFetch(province_owners, ivec2(province % 256, province / 256), 0).r * 255.0));
	return province != 0 && province == selected ? owner + 256 : owner;
}

vec4 colour_of(int key) {
	vec4 base_colour = texelFetch(owner_colours, ivec2(key % 256, 0), 0);
	return key >= 256 ? mix(base_colour, vec4(1.0), 0.32) : base_colour;
}

vec4 edge_colour(int p0, int p1, int p2, int p3, vec2 t, float lead_per_pixel) {
	int keys[4] = int[4](key_of(p0), key_of(p1), key_of(p2), key_of(p3));
	float weights[4] = float[4]((1.0 - t.x) * (1.0 - t.y), t.x * (1.0 - t.y), (1.0 - t.x) * t.y, t.x * t.y);
	int best = keys[0];
	float best_vote = -1.0;
	int second = -1;
	float second_vote = 0.0;
	for (int i = 0; i < 4; i++) {
		float vote = 0.0;
		for (int j = 0; j < 4; j++) {
			vote += keys[j] == keys[i] ? weights[j] : 0.0;
		}
		if (keys[i] == best) {
			best_vote = max(best_vote, vote);
		} else if (vote > best_vote) {
			second = best;
			second_vote = max(best_vote, 0.0);
			best = keys[i];
			best_vote = vote;
		} else if (keys[i] != second && vote > second_vote) {
			second = keys[i];
			second_vote = vote;
		}
	}
	vec4 colour = colour_of(best);
	float lead = best_vote - second_vote;
	float blend = clamp(0.5 + 0.5 * lead / max(lead_per_pixel, 1e-5), 0.5, 1.0);
	return second < 0 ? colour : mix(colour_of(second), colour, blend);
}

// Owner without the selection highlight, for border tests.
int owner_of(int province) {
	return int(round(texelFetch(province_owners, ivec2(province % 256, province / 256), 0).r * 255.0));
}

// GD4 borders, in screen pixels: province lines about 1 px, country lines about 2 px.
// The four cardinal neighbours at a fixed texel distance are compared with the centre.
// vec2(x, y): x = any border line (province or coast), y = a border between two nations.
vec2 border_at(ivec2 centre, int province, int owner, int reach, ivec2 size) {
	vec2 found = vec2(0.0);
	for (int d = 0; d < 4; d++) {
		ivec2 step = d == 0 ? ivec2(reach, 0) : d == 1 ? ivec2(-reach, 0) : d == 2 ? ivec2(0, reach) : ivec2(0, -reach);
		int other = province_at(centre + step, size);
		if (other != province) {
			found.x = 1.0;
			// Nation border only where both sides are land; ocean edges are coasts.
			if (other != 0 && province != 0 && owner_of(other) != owner) {
				found.y = 1.0;
			}
		}
	}
	return found;
}

void fragment() {
	ivec2 size = textureSize(province_ids, 0);
	vec2 texel = UV * vec2(size) - 0.5;
	vec2 cell = floor(texel);
	vec2 t = texel - cell;
	// Derivatives taken here, outside any branch; the vote lead changes by about 2 per ID pixel.
	vec2 texels_per_pixel = fwidth(texel);
	float per_pixel = max(texels_per_pixel.x, texels_per_pixel.y);
	float lead_per_pixel = 2.0 * per_pixel;
	ivec2 origin = ivec2(cell);
	int p0 = province_at(origin, size);
	int p1 = province_at(origin + ivec2(1, 0), size);
	int p2 = province_at(origin + ivec2(0, 1), size);
	int p3 = province_at(origin + ivec2(1, 1), size);
	// Inside a province (most of the screen): one owner lookup, no blending.
	vec4 colour = p0 == p1 && p0 == p2 && p0 == p3 ? colour_of(key_of(p0)) : edge_colour(p0, p1, p2, p3, t, lead_per_pixel);

	// Thin lines are drawn at about 1 screen pixel, nation lines at about 2 (GD4).
	int province_reach = max(1, int(ceil(0.5 * per_pixel)));
	int nation_reach = max(1, int(ceil(per_pixel)));
	vec2 province_edge = border_at(origin, p0, owner_of(p0), province_reach, size);
	vec2 nation_edge = border_at(origin, p0, owner_of(p0), nation_reach, size);
	vec4 ink = vec4(0.10, 0.09, 0.07, 1.0);
	if (nation_edge.y > 0.0) {
		colour = mix(colour, ink, 0.85);
	} else if (province_edge.x > 0.0) {
		colour = mix(colour, ink, 0.35);
	}
	COLOR = colour;
}
