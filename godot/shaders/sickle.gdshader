// A blade of light with a body: thick in the middle, sharp at its rim. It runs along its own arc and leaves it again.
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, fog_disabled;
uniform vec3 hot; uniform vec3 mid; uniform vec3 cool; uniform float energy = 1.5; uniform float progress = 0.0; uniform float seed = 0.0; uniform float bow = 1.25;
varying float along;
void vertex() {
	float head = 1.0 - pow(1.0 - clamp(progress / .34, 0.0, 1.0), 2.2), tail = smoothstep(.30, 1.0, progress); head = head * 1.12; tail = tail * 1.12 - .02; along = UV.x;
	float a = mix(-bow, bow, UV.x), k = smoothstep(0.0, .16, head - UV.x) * smoothstep(0.0, .16, UV.x - tail);
	VERTEX = mix(vec3(sin(a), cos(a) - 1.0, 0.0), VERTEX, k);
}
void fragment() {
	float face = abs(dot(normalize(NORMAL), normalize(VIEW))), rim = abs(UV.y * 2.0 - 1.0), run = .5 + .5 * sin(along * 34.0 - TIME * 30.0 + seed);
	vec3 c = mix(mix(mid, cool, .7), mid, face * .85); c = mix(c, hot, smoothstep(.55, 1.0, rim) * .55); c = mix(c, hot, .10 * run * face);
	ALBEDO = c * energy * .56;
}
