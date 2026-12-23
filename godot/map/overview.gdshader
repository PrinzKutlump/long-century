shader_type canvas_item;

// Overview map below 3x zoom (dynamic, GIS2f). The ID picture says which province each pixel
// belongs to; the owner table says who owns it, so an ownership change only edits one
// texel. Borders and coasts are found from neighbouring pixels, so they stay correct as owners change.

uniform sampler2D id_map : filter_nearest, repeat_disable;       // R + 256 G = province id, 0 = sea
uniform sampler2D owner_map : filter_nearest, repeat_disable;    // R8 per province id: owner index / 255
uniform sampler2D palette_map : filter_nearest, repeat_disable;  // one RGBA colour per owner index
uniform sampler2D land_mask : filter_linear, repeat_disable;     // all land, half size
uniform vec4 land_colour : source_color = vec4(0.87, 0.84, 0.75, 1.0);
uniform float province_count = 415.0;
uniform float owner_count = 1.0;
uniform float selected = 0.0;
uniform vec4 border_colour : source_color = vec4(0.24, 0.20, 0.14, 0.75);
uniform vec4 coast_colour : source_color = vec4(0.45, 0.52, 0.48, 0.9);

float id_at(vec2 uv) {
	vec4 c = texture(id_map, uv);
	return floor(c.r * 255.0 + 0.5) + 256.0 * floor(c.g * 255.0 + 0.5);
}

float owner_of(float id) {
	return floor(texture(owner_map, vec2((id + 0.5) / (province_count + 1.0), 0.5)).r * 255.0 + 0.5);
}

void fragment() {
	float id = id_at(UV);
	if (id < 0.5) {
		// No shape here: neutral ground where there is land, clear where there is sea.
		COLOR = vec4(land_colour.rgb, smoothstep(0.35, 0.65, texture(land_mask, UV).r));
	} else {
		vec2 texel = 1.0 / vec2(textureSize(id_map, 0));
		float own = owner_of(id);
		vec4 colour = texture(palette_map, vec2((own + 0.5) / owner_count, 0.5));
		if (id == selected) {
			colour.rgb = mix(colour.rgb, vec3(1.0), 0.32);
		}
		// Look one pixel each way. Sea beside land is a coast; another owner beside land is a nation border.
		float n1 = id_at(UV + vec2(texel.x, 0.0));
		float n2 = id_at(UV - vec2(texel.x, 0.0));
		float n3 = id_at(UV + vec2(0.0, texel.y));
		float n4 = id_at(UV - vec2(0.0, texel.y));
		bool bare = n1 < 0.5 || n2 < 0.5 || n3 < 0.5 || n4 < 0.5;
		// Beside no shape: a coast if that is sea, else a border against unowned land.
		bool coast = bare && min(min(texture(land_mask, UV + vec2(texel.x, 0.0)).r, texture(land_mask, UV - vec2(texel.x, 0.0)).r),
			min(texture(land_mask, UV + vec2(0.0, texel.y)).r, texture(land_mask, UV - vec2(0.0, texel.y)).r)) < 0.5;
		bool border = (bare && !coast) || (n1 >= 0.5 && owner_of(n1) != own) || (n2 >= 0.5 && owner_of(n2) != own)
			|| (n3 >= 0.5 && owner_of(n3) != own) || (n4 >= 0.5 && owner_of(n4) != own);
		if (border) {
			colour.rgb = mix(colour.rgb, border_colour.rgb, border_colour.a);
		} else if (coast) {
			colour.rgb = mix(colour.rgb, coast_colour.rgb, coast_colour.a);
		}
		COLOR = vec4(colour.rgb, 1.0);
	}
}
