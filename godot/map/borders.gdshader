shader_type canvas_item;
// Throwaway stress test: constant screen-width anti-aliased border lines.
uniform float zoom = 1.0;
uniform float fit = 1.0;
varying float across;
varying float kind;
void vertex() {
	kind = COLOR.g;
	float width = kind > 0.5 ? 2.4 : 1.1;
	VERTEX += UV * (0.5 * width + 0.75) / zoom;
	across = COLOR.r * 2.0 - 1.0;
}
void fragment() {
	float width = kind > 0.5 ? 2.4 : 1.1;
	float half_px = 0.5 * width + 0.75;
	float dist_px = abs(across) * half_px;
	float a = clamp(0.5 * width + 0.5 - dist_px, 0.0, 1.0);
	// Province lines fade in as the player zooms in; country lines always show.
	float show = kind > 0.5 ? 0.85 : 0.45 * smoothstep(1.5, 3.5, zoom / fit);
	COLOR = vec4(vec3(kind > 0.5 ? 0.06 : 0.0), a * show);
}
