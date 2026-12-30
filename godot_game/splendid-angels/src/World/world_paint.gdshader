shader_type canvas_item;
// Shows the street drained, in black-and-white ink, or in full colour, depending on who freed it.

uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_linear;
uniform sampler2D mask : repeat_disable, filter_linear;
uniform vec2 view_origin;
uniform vec2 view_size = vec2(1920.0, 1080.0);
uniform vec2 map_size = vec2(1920.0, 1080.0);

float grey(vec3 c) {
	return dot(c, vec3(0.3, 0.59, 0.11));
}

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = smoothstep(0.0, 1.0, fract(p));
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

void fragment() {
	vec2 world = view_origin + SCREEN_UV * view_size;
	vec3 base = texture(screen, SCREEN_UV).rgb;
	float light = grey(base);

	// Ragged edges, like wet paint.
	vec2 ragged = world + (vec2(noise(world / 26.0), noise(world / 26.0 + 40.0)) - 0.5) * 70.0;
	vec2 freed = smoothstep(0.35, 0.6, texture(mask, ragged / map_size).rg);

	vec3 drained = mix(vec3(0.33, 0.34, 0.39), vec3(light), 0.45) * vec3(0.78, 0.8, 0.88);

	vec2 px = 1.6 * SCREEN_PIXEL_SIZE;
	float gx = grey(texture(screen, SCREEN_UV + vec2(px.x, 0.0)).rgb) - grey(texture(screen, SCREEN_UV - vec2(px.x, 0.0)).rgb);
	float gy = grey(texture(screen, SCREEN_UV + vec2(0.0, px.y)).rgb) - grey(texture(screen, SCREEN_UV - vec2(0.0, px.y)).rgb);
	// Soft edges, such as far buildings, get a paler line than the street in front.
	float edge = length(vec2(gx, gy));
	float line = smoothstep(0.05, 0.12, edge) * mix(0.3, 1.0, smoothstep(0.22, 0.5, edge));
	float hatch = step(0.5, fract((world.x + world.y) / 13.0));
	float cross_hatch = step(0.55, fract((world.x - world.y) / 13.0));
	float shade = light > 0.62 ? 1.0 : (light > 0.4 ? mix(0.8, 1.0, hatch) : (light > 0.2 ? mix(0.35, 0.95, hatch * cross_hatch) : 0.12));
	vec3 ink = mix(vec3(0.97, 0.95, 0.9) * shade, vec3(0.08, 0.07, 0.1), line);

	vec3 vivid = clamp(mix(vec3(light), base, 1.2) * 1.04, 0.0, 1.0);

	COLOR = vec4(mix(mix(drained, ink, freed.r), vivid, freed.g), 1.0);
}
