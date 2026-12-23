shader_type canvas_item;

// Overview map below 3x zoom (dynamic, GIS2f). The ID picture says which province each pixel
// belongs to; the owner table says who owns it, so an ownership change only edits one
// texel. Borders and coasts are found from neighbouring pixels, so they stay correct as owners change.

uniform sampler2D id_map : filter_nearest, repeat_disable;       // R + 256 G = province id, 0 = sea
uniform sampler2D owner_map : filter_nearest, repeat_disable;    // R8 per province id: owner index / 255
uniform sampler2D palette_map : filter_nearest, repeat_disable;  // one RGBA colour per owner index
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
	vec2 texel = 1.0 / vec2(textureSize(id_map, 0));
	float id = id_at(UV);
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
	bool coast = n1 < 0.5 || n2 < 0.5 || n3 < 0.5 || n4 < 0.5;
	bool border = (n1 >= 0.5 && owner_of(n1) != own) || (n2 >= 0.5 && owner_of(n2) != own)
		|| (n3 >= 0.5 && owner_of(n3) != own) || (n4 >= 0.5 && owner_of(n4) != own);
	if (border) {
		colour.rgb = mix(colour.rgb, border_colour.rgb, border_colour.a);
	} else if (coast && id >= 0.5) {
		colour.rgb = mix(colour.rgb, coast_colour.rgb, coast_colour.a);
	}
	// Sea (id 0) is transparent, so the map's sea colour shows through.
	COLOR = vec4(colour.rgb, id >= 0.5 ? 1.0 : 0.0);
}
