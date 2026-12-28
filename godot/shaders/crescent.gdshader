// The cut of a finishing blow: a broad blade of light with a white-hot edge, that is drawn in an instant, stands for a moment and is torn away from behind.
// u runs along the cut, v from the inside to the edge.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, fog_disabled, shadows_disabled;
uniform vec3 hot = vec3(1.0);
uniform vec3 mid = vec3(1.0, 0.5, 0.2);
uniform vec3 cool = vec3(0.4, 0.05, 0.02);
uniform float energy = 2.0;
uniform float progress = 0.0;
uniform float seed = 0.0;
uniform float round_ = 0.0;
float hash(vec2 v) { vec3 q = fract(vec3(v.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
void fragment() {
    float x = UV.x, y = UV.y, head = 1.12 * (1.0 - pow(1.0 - clamp(progress / 0.30, 0.0, 1.0), 2.0)), tail = pow(clamp((progress - 0.22) / 0.78, 0.0, 1.0), 1.4) * 1.15;
    float shape = mix(pow(max(sin(3.14159 * clamp(x, 0.0, 1.0)), 0.0), 0.55), 1.0, round_), inner = 1.0 - shape * 0.96; float t = clamp((y - inner) / max(1.0 - inner, 0.02), 0.0, 1.0) * step(inner, y);
    float streak = noise(vec2(x * 3.5 + seed, y * 26.0)) * 0.6 + noise(vec2(x * 9.0 - progress * 3.0 + seed, y * 61.0)) * 0.4; float drawn = smoothstep(head, head - 0.10, x), torn = smoothstep(tail - 0.18, tail + 0.12, x + (streak - 0.5) * 0.55);
    float edge = smoothstep(0.80, 0.955, t) * smoothstep(1.0, 0.975, y), body = pow(t, 1.7) * (0.34 + 0.95 * smoothstep(0.30, 0.8, streak)), veil = pow(t, 0.9) * 0.20; float lead = exp(-pow((x - head) * 9.0, 2.0)) * (1.0 - smoothstep(0.30, 0.42, progress));
    vec3 c = mix(mid, hot, 0.55) * edge * 0.80 + mix(cool, mid, smoothstep(0.3, 0.9, t)) * (body + veil) + mix(mid, hot, 0.6) * lead * pow(t, 1.5) * 0.7; ALBEDO = c * energy * drawn * torn * (1.0 - smoothstep(0.62, 1.0, progress));
}
