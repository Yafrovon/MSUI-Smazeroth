// A dome of force: bright where one looks along its skin and where it cuts the ground, with currents running up it. It bursts into threads at the end.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, fog_disabled, shadows_disabled;
uniform sampler2D depth_map : hint_depth_texture, repeat_disable, filter_nearest;
uniform vec3 hot = vec3(1.0);
uniform vec3 mid = vec3(1.0, 0.3, 0.9);
uniform vec3 cool = vec3(0.4, 0.05, 0.8);
uniform float energy = 1.6;
uniform float progress = 0.0;
uniform float seed = 0.0;
uniform float cells = 0.0; // 1: like ice, in facets
varying vec3 at;
float hash(vec2 v) { vec3 q = fract(vec3(v.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
float ridge(vec2 p) { return clamp(1.0 - abs(noise(p) * 2.0 - 1.0), 0.0, 1.0); }
void vertex() { at = VERTEX; }
void fragment() {
    float look = clamp(abs(dot(NORMAL, VIEW)), 0.0, 1.0), rim = pow(1.0 - look, 2.6), high = at.y; float turn = atan(at.x, at.z);
    // Two maps that never show the seam behind the back.
    float s = smoothstep(2.2, 3.0, abs(turn)); vec2 a = vec2(turn * 2.2, high * 3.0 - progress * 2.4 + seed), b = vec2((turn > 0.0 ? turn - 6.28318 : turn) * 2.2 + 40.0, high * 3.0 - progress * 2.4 + seed); float cur = mix(pow(ridge(a), 7.0) + 0.6 * pow(ridge(a * 2.3 + 7.0), 6.0), pow(ridge(b), 7.0) + 0.6 * pow(ridge(b * 2.3 + 7.0), 6.0), s);
    float d = texture(depth_map, SCREEN_UV).r; vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, d, 1.0); float cut = exp(-abs(VERTEX.z - v.z / v.w) * 7.0);
    float fade = pow(clamp(1.0 - progress, 0.0, 1.0), 1.3), burst = smoothstep(progress * 1.25 - 0.30, progress * 1.25 + 0.05, noise(vec2(turn * 5.0, high * 6.0) + seed) * 0.8 + 0.35);
    float body = rim * 0.62 + cur * (0.26 + 0.3 * rim) + 0.07 + cut * 0.40; vec3 c = mix(cool, mid, clamp(rim * 1.6 + cur * 0.8 + 0.15, 0.0, 1.0)) * body + hot * (pow(rim, 4.0) * 0.30 + cur * cur * 0.06 + cut * cut * 0.12); ALBEDO = c * energy * fade * burst * smoothstep(0.0, 0.06, progress);
}
