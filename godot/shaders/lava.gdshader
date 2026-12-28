// A pool of lava with weight: a dark crust in slow plates that lifts and sinks, and the heat in the cracks between them.
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;
uniform float speed = 0.35;
varying vec3 at;
float hash(vec2 v) { vec3 q = fract(vec3(v.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
float fbm(vec2 p) { return noise(p) * 0.55 + noise(p * 2.1 + 7.3) * 0.30 + noise(p * 4.3 + 3.1) * 0.15; }
vec2 plates(vec2 p) { vec2 i = floor(p), f = fract(p); float one = 9.0, two = 9.0; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 g = vec2(float(x), float(y)); vec2 o = vec2(hash(i + g), hash(i + g + 37.0)); o = 0.5 + 0.42 * sin(TIME * 0.22 + 6.28 * o); float d = length(g + o - f); if (d < one) { two = one; one = d; } else if (d < two) two = d; } return vec2(one, two - one); }
float swell(vec2 p) { return fbm(p * 0.22 + vec2(TIME * speed * 0.30, -TIME * speed * 0.18)); }
void vertex() { at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; float h = swell(at.xz); VERTEX.y += (h - 0.5) * 0.45; at.y += (h - 0.5) * 0.45; }
void fragment() {
    vec2 p = at.xz + (vec2(fbm(at.xz * 0.35 + TIME * 0.05), fbm(at.xz * 0.35 + 9.0 - TIME * 0.04)) - 0.5) * 2.4;
    vec2 big = plates(p * 0.30), small = plates(p * 0.95 + 4.0); float crack = smoothstep(0.26, 0.0, big.y) + smoothstep(0.16, 0.0, small.y) * 0.45, heat = fbm(p * 0.18 - TIME * speed * 0.16);
    float open = clamp(crack * (0.55 + heat) + smoothstep(0.56, 0.86, heat) * 0.9, 0.0, 1.4), pulse = 0.88 + 0.12 * sin(TIME * 1.3 + heat * 9.0);
    vec3 crust = mix(vec3(0.055, 0.018, 0.012), vec3(0.20, 0.055, 0.022), fbm(p * 1.9)); crust *= 0.55 + 0.9 * swell(at.xz);
    vec3 glow = mix(vec3(0.75, 0.07, 0.0), vec3(1.0, 0.34, 0.03), smoothstep(0.1, 0.7, open)); glow = mix(glow, vec3(1.0, 0.80, 0.34), smoothstep(0.75, 1.3, open));
    ALBEDO = crust + glow * open * 1.45 * pulse;
}
