shader_type spatial;
// A wall of mist where a room goes on but the fight does not. One sees it when somebody comes near.
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled;
uniform vec3 tint = vec3(1.0, .6, .3); uniform vec3 hero; uniform vec3 other; uniform float layer = 0.0; uniform float struck = 0.0;
varying vec3 place;
float hash(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
float cloud(vec2 p) { return noise(p) * .5 + noise(p * 2.1 + 7.3) * .3 + noise(p * 4.3 + 3.1) * .2; }
void vertex() { place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	float up = UV.y, along = UV.x + layer * 3.7, t = TIME * (.35 + layer * .08);
	float body = cloud(vec2(along * .55 + sin(t * .3 + up * 2.0) * .15, up * 2.2 - t)), thread = pow(1.0 - abs(noise(vec2(along * 1.4, up * 1.6 - t * 1.7)) * 2.0 - 1.0), 7.0);
	float near = smoothstep(9.0, 2.0, distance(place.xz, hero.xz)), far = smoothstep(7.0, 2.0, distance(place.xz, other.xz)) * .35;
	float shape = smoothstep(.30, .85, body) * (1.0 - smoothstep(.25, 1.0, up)) + thread * .55 * (1.0 - up) + smoothstep(.10, .0, up) * .5;
	float soft = clamp(1.0 - abs(dot(normalize(VIEW), NORMAL)) * .3, 0.0, 1.0);
	ALBEDO = tint * shape * soft * (max(near, far) * .62 + struck * near); 
	ALPHA = 1.0;
}
