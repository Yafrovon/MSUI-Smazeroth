// What a great spell does to the ground, found through the depth of the picture like the other marks.
// kind 0: a blast that runs outward with rays and threads behind it. 1: a circle of signs. 2: frozen ground. 3: burnt ground that still glows. Inside a fan along +z when `arc` is small.
shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, depth_test_disabled, cull_front, fog_disabled, shadows_disabled;
uniform sampler2D depth_map : hint_depth_texture, repeat_disable, filter_nearest;
uniform int kind = 0;
uniform vec3 hot = vec3(1.0);
uniform vec3 mid = vec3(1.0, 0.3, 0.9);
uniform vec3 cool = vec3(0.4, 0.05, 0.8);
uniform float energy = 1.8;
uniform float progress = 0.0;
uniform float arc = 9.0;
uniform float seed = 0.0;
uniform vec3 size = vec3(1.0);
float hash(vec2 v) { vec3 q = fract(vec3(v.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
float around(float turn, float many, float r, float s) { float k = (turn / 6.28318 + 0.5) * many; float i = floor(k), f = fract(k); f = f * f * (3.0 - 2.0 * f); return mix(noise(vec2(mod(i, many) * 7.7 + s, r)), noise(vec2(mod(i + 1.0, many) * 7.7 + s, r)), f); }
vec3 cells(vec2 p) { vec2 i = floor(p), f = fract(p); float one = 9.0, two = 9.0, id = 0.0; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 g = vec2(float(x), float(y)); vec2 o = vec2(hash(i + g), hash(i + g + 37.0)); float d = length(g + o - f); if (d < one) { two = one; one = d; id = hash(i + g + 11.0); } else if (d < two) two = d; } return vec3(one, two - one, id); }
float line(float d, float w) { return smoothstep(w, w * 0.35, abs(d)); }
void fragment() {
    float d = texture(depth_map, SCREEN_UV).r; vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, d, 1.0); vec3 seen = (INV_VIEW_MATRIX * vec4(v.xyz / v.w, 1.0)).xyz; vec3 p = (inverse(MODEL_MATRIX) * vec4(seen, 1.0)).xyz * 2.0; if (any(greaterThan(abs(p), vec3(1.0)))) discard;
    vec3 n = normalize(cross(dFdy(seen), dFdx(seen)) + vec3(0.0, 1e-9, 0.0)); float level = smoothstep(0.3, 0.6, abs(n.y)), r = length(p.xz), turn = atan(p.x, p.z), fan = smoothstep(arc + 0.10, arc - 0.06, abs(turn) + (noise(vec2(r * 9.0, seed)) - 0.5) * 0.16 * step(arc, 3.2)); vec3 add = vec3(0.0); float cover = 0.0; vec2 q = p.xz * size.xz;
    if (kind == 0) {
        float front = 1.0 - pow(1.0 - progress, 2.8), wide = mix(0.05, 0.13, progress), rag = (around(turn, 24.0, 3.0, seed) - 0.5) * 0.10; float ring = exp(-pow((r - front * 0.93 + rag) / wide, 2.0)), back = smoothstep(front, front - 0.05, r + rag);
        float rays = pow(around(turn, 56.0, r * 2.0 - progress * 5.0, seed + 3.0), 3.0) * 2.2, thread = pow(1.0 - abs(around(turn, 18.0, r * 5.0 - progress * 7.0, seed + 9.0) * 2.0 - 1.0), 9.0); float inside = back * (rays * smoothstep(0.05, 0.6, r) * 0.34 + thread * 0.50 + 0.05), heart = exp(-r * r * 60.0) * pow(1.0 - progress, 2.0);
        float fade = pow(1.0 - progress, 1.6), edge = smoothstep(1.0, 0.90, r); add = (hot * (pow(ring, 5.0) * 0.45 + heart * 0.5 + thread * back * 0.10) + mid * (ring * 0.62 + inside) + cool * back * 0.26) * fade * edge;
    }
    else if (kind == 1) {
        float open = smoothstep(0.0, 0.22, progress), fade = 1.0 - smoothstep(0.55, 1.0, progress), spin = progress * 1.1 + seed; mat2 m = mat2(vec2(cos(spin), sin(spin)), vec2(-sin(spin), cos(spin))); vec2 g = m * p.xz; float t = atan(g.x, g.y), w = 0.055 / size.x; r /= max(open, 0.05);
        float l = line(r - 0.96, w * 1.5) + line(r - 0.88, w) + line(r - 0.60, w) * 0.8 + line(r - 0.30, w); for (int i = 0; i < 2; i++) { float a = t + float(i) * 0.5236, k = mod(a, 1.5708) - 0.7854; l += line(r * cos(k) - 0.622, w) * step(r, 0.885); }
        float k = (t / 6.28318 + 0.5) * 26.0, id = floor(k); vec2 c = vec2(fract(k) * 2.0 - 1.0, (r - 0.74) / 0.075); float in_ = step(abs(c.y), 1.0) * step(abs(c.x), 0.62); float a1 = hash(vec2(id, seed)), a2 = hash(vec2(id, seed + 5.0)), sign_ = max(line(c.x - (a1 - 0.5) * 0.7, 0.20), max(line(c.y - (a2 - 0.5), 0.16) * step(0.3, a1), line(c.x * (a1 > 0.5 ? 1.0 : -1.0) + c.y * 0.6 - 0.1, 0.18) * step(0.45, a2))) * in_; l += sign_ * 0.9 + line(r - 0.665, w * 0.7) * 0.6 + line(r - 0.815, w * 0.7) * 0.6;
        add = (mix(mid, hot, clamp(l - 0.6, 0.0, 1.0) * 0.35) * min(l, 1.2) * 0.62 + mid * 0.07 * smoothstep(1.0, 0.2, r) + mid * exp(-pow((r - 0.92) * 12.0, 2.0)) * 0.25) * step(r, 1.02) * fade * smoothstep(0.0, 0.1, progress);
    }
    else if (kind == 2) {
        float grown = 1.0 - pow(1.0 - clamp(progress / 0.16, 0.0, 1.0), 2.0), melt = smoothstep(0.55, 1.0, progress); vec2 warp = vec2(noise(q * 0.9 + seed), noise(q * 0.9 + seed + 40.0)) * 1.5 + vec2(noise(q * 3.1), noise(q * 3.1 + 9.0)) * 0.35; vec3 big = cells(q * 0.62 + warp + seed), small = cells(q * 2.1 + warp * 1.6 + seed); float rough = noise(q * 1.6 + seed) * 0.6 + noise(q * 5.0 + seed) * 0.4, border = 1.0 - 0.34 * rough - 0.10 * hash(vec2(big.z, 3.0)), on = smoothstep(border * grown, border * grown - 0.10, r) * step(melt * 1.15, 0.12 + big.z * 0.45 + rough * 0.65);
        float crack = smoothstep(0.055, 0.0, big.y) + 0.45 * smoothstep(0.07, 0.0, small.y) * smoothstep(0.35, 0.7, rough), deep = smoothstep(0.0, 0.42, big.y), rime = smoothstep(0.45, 0.80, rough + 0.35 * smoothstep(border - 0.30, border, r)); cover = on * (0.56 + 0.30 * deep) * (0.80 + 0.20 * big.z);
        vec3 ice = mix(vec3(0.16, 0.40, 0.70), vec3(0.02, 0.10, 0.30), deep * (0.55 + 0.45 * small.z)) + vec3(0.55, 0.80, 1.0) * crack * 0.45 + vec3(0.55, 0.72, 0.88) * rime * 0.55; add = ice * cover + mid * crack * on * 0.22 * energy * pow(1.0 - progress, 2.0) + hot * exp(-pow((r - border * grown) * 16.0, 2.0)) * (1.0 - smoothstep(0.05, 0.3, progress)) * 0.35;
    }
    else {
        float grown = 1.0 - pow(1.0 - clamp(progress / 0.14, 0.0, 1.0), 2.0), heat = pow(1.0 - progress, 1.7); float a = noise(q * 1.5 + seed) * 0.6 + noise(q * 4.1 - seed) * 0.4, crack = pow(1.0 - abs(noise(q * 1.9 + seed * 3.0) * 2.0 - 1.0), 10.0) + 0.6 * pow(1.0 - abs(noise(q * 4.7 + seed) * 2.0 - 1.0), 9.0), on = smoothstep(grown, grown - 0.16, r + (a - 0.5) * 0.30);
        cover = on * (0.34 + 0.40 * a) * smoothstep(1.0, 0.65, progress); add = vec3(0.02, 0.012, 0.01) * cover + (mid * vec3(1.0, 0.72, 0.6) * (crack * 1.1 + smoothstep(0.66 - 0.25 * heat, 0.95, a) * 0.55) + hot * pow(crack, 3.0) * heat * 0.25) * on * heat * energy * 0.42;
    }
    // Whoever stands in it keeps his own colours.
    level *= fan * smoothstep(0.75, 0.40, abs(p.y * size.y)); ALBEDO = clamp(add * level * (kind == 2 || kind == 3 ? 1.0 : energy), vec3(0.0), vec3(60.0)); ALPHA = clamp(cover * level, 0.0, 1.0);
}
