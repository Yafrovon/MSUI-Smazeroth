// The wall that stands on a line of dangerous floor: flames, shadow, spray or thrown up earth. y runs from 0 on the ground to 1 at the top.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, fog_disabled, shadows_disabled;
uniform int matter = 0;
uniform vec3 hot = vec3(1.0, 0.85, 0.45);
uniform vec3 mid = vec3(1.0, 0.35, 0.05);
uniform vec3 cool = vec3(0.5, 0.05, 0.0);
uniform float live = 0.0;
uniform float age = 0.0;
uniform float around = 10.0; // how long the wall is, in yards
uniform float high = 1.0;
uniform float gap = 0.0;
uniform float gap_at = 0.0;
uniform bool ring = false;
varying vec3 at;
float hash(vec2 v) { vec3 q = fract(vec3(v.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
float fbm(vec2 p) { return noise(p) * 0.55 + noise(p * 2.1 + 7.3) * 0.30 + noise(p * 4.3 + 3.1) * 0.15; }
void vertex() { at = VERTEX; }
void fragment() {
    float y = clamp(at.y + 0.5, 0.0, 1.0), x; float cut = 1.0;
    if (ring) { float a = atan(at.x, at.z); x = abs(a) / 6.2831853 * around; if (gap > 0.0) { float g = a - gap_at; g -= floor(g / 6.2831853 + 0.5) * 6.2831853; cut = smoothstep(gap * 0.5, gap * 0.5 + 0.05, abs(g)); } } else x = (at.z + 0.5) * around;
    float rise = matter == 3 ? 1.6 : matter == 1 ? 1.3 : 2.6; vec2 q = vec2(x * 0.9, y * high * 1.1 - age * rise); float f = fbm(q) * 0.65 + fbm(q * 2.3 + 11.0) * 0.35; float body = smoothstep(y * 0.95 - 0.10, y * 0.95 + 0.22, f * (1.0 - y * 0.35)) * (1.0 - smoothstep(0.55, 1.0, y)), foot = exp(-y * high * 3.2);
    float core = smoothstep(0.45, 0.8, f) * (1.0 - y); vec3 c = mix(cool, mid, smoothstep(0.1, 0.6, body * (1.2 - y))) * body + hot * core * body * 0.75 + mix(mid, hot, 0.4) * foot * 0.55; ALBEDO = c * live * cut * (matter == 3 ? 0.45 : matter == 1 ? 0.55 : 0.50);
}
