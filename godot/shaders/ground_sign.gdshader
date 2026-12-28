// Pictures that a spell lays on the ground, found through the depth of the picture.
// kind 0: the window of a cathedral, coloured glass lit from below. 1: a flower that opens. 2: water with rings and moving light. 3: tendrils that grow outward. 4: the painted circle of a tribe. 5: a whirl that draws inward.
shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, depth_test_disabled, cull_front, fog_disabled, shadows_disabled;
uniform sampler2D depth_map : hint_depth_texture, repeat_disable, filter_nearest;
uniform int kind = 0;
uniform vec3 hot = vec3(1.0);
uniform vec3 mid = vec3(1.0, 0.6, 0.2);
uniform vec3 cool = vec3(0.5, 0.1, 0.0);
uniform float energy = 1.0;
uniform float progress = 0.0;
uniform float age = 0.0;
uniform float seed = 0.0;
uniform vec3 size = vec3(1.0);
const float TAU_ = 6.28318;
float hash(vec2 v) { vec3 q = fract(vec3(v.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
float fbm(vec2 p) { return noise(p) * 0.55 + noise(p * 2.1 + 5.2) * 0.29 + noise(p * 4.3 + 1.7) * 0.16; }
vec3 glass(float i) { i = mod(i, 5.0); return i < 1.0 ? vec3(0.10, 0.28, 1.0) : i < 2.0 ? vec3(1.0, 0.07, 0.10) : i < 3.0 ? vec3(1.0, 0.62, 0.08) : i < 4.0 ? vec3(0.05, 0.80, 0.34) : vec3(0.62, 0.12, 0.95); }
// One pane: how far inside its edge a point lies, for `many` of them around at the distance `at`, each `tall` by `wide`.
vec2 pane(float t, float r, float many, float at, float tall, float wide, float turned) { float k = (t / TAU_ + turned) * many, id = floor(k); vec2 q = vec2((fract(k) - 0.5) * TAU_ / many * r / wide, (r - at) / tall); return vec2(1.0 - length(q), mod(id, many)); }
void fragment() {
    float d = texture(depth_map, SCREEN_UV).r; vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, d, 1.0); vec3 seen = (INV_VIEW_MATRIX * vec4(v.xyz / v.w, 1.0)).xyz; vec3 p = (inverse(MODEL_MATRIX) * vec4(seen, 1.0)).xyz * 2.0; if (any(greaterThan(abs(p), vec3(1.0)))) discard;
    vec3 n = normalize(cross(dFdy(seen), dFdx(seen)) + vec3(0.0, 1e-9, 0.0)); float level = smoothstep(0.3, 0.6, abs(n.y)), r = length(p.xz), t = atan(p.x, p.z), px = fwidth(r) * 1.5; vec3 add = vec3(0.0); float cover = 0.0; vec2 q = p.xz * size.xz;
    if (kind == 0) {
        float a = t + age * 0.10, open = smoothstep(0.0, 0.10, progress) * 1.06, on = smoothstep(open, open - 0.10, r) * (1.0 - smoothstep(0.88, 1.0, progress)); vec3 c = vec3(0.0); float in_ = 0.0;
        vec2 one = pane(a, r, 8.0, 0.315, 0.135, 0.098, 0.0), two = pane(a, r, 16.0, 0.615, 0.135, 0.088, 0.0), three = pane(a, r, 32.0, 0.865, 0.066, 0.066, 0.5), tiny = pane(a, r, 8.0, 0.435, 0.036, 0.036, 0.5625);
        if (r < 0.145) { in_ = smoothstep(0.145, 0.130, r); c = glass(2.0) * (0.8 + 0.7 * step(0.5, fract((a / TAU_) * 8.0)) ); }
        if (one.x > 0.0) { in_ = smoothstep(0.0, 0.10, one.x); c = mix(glass(mod(one.y, 2.0)), glass(2.0), smoothstep(0.45, 0.62, one.x)); }
        if (tiny.x > 0.0) { in_ = smoothstep(0.0, 0.2, tiny.x); c = glass(3.0); }
        if (two.x > 0.0) { in_ = smoothstep(0.0, 0.10, two.x); c = mix(glass(mod(two.y, 4.0) + 1.0), glass(mod(two.y, 4.0)), step(0.40, two.x)) ; in_ *= 1.0 - 0.75 * smoothstep(0.05, 0.02, abs(two.x - 0.40)); }
        if (three.x > 0.0) { in_ = smoothstep(0.0, 0.18, three.x); c = glass(mod(three.y, 2.0) * 2.0); }
        float light = 0.62 + 0.55 * fbm(q * 0.9 + vec2(age * 0.35, -age * 0.22)) + 0.18 * hash(floor(q * 2.6)); float rib = smoothstep(px + 0.007, 0.0, min(min(abs(r - 0.165), abs(r - 0.475)), min(abs(r - 0.765), abs(r - 0.955)))) * step(r, 0.99);
        float ringed = step(r, 0.975); cover = on * ringed * (0.78 - 0.30 * in_); add = (c * in_ * light * 1.25 + vec3(1.0, 0.72, 0.30) * (rib * 0.85 + 0.05 * (1.0 - in_))) * on * ringed + hot * exp(-abs(r - open) * 26.0) * (1.0 - smoothstep(0.08, 0.16, progress)) * 0.9;
    }
    else if (kind == 1) {
        float fade = 1.0 - smoothstep(0.55, 1.0, progress); float l = 0.0, heart = 0.0, shade = 0.0; for (int i = 0; i < 3; i++) { float f = float(i), late = clamp((progress - 0.05 * f) / 0.24, 0.0, 1.0), long_ = (0.98 - 0.27 * f) * (1.0 - pow(1.0 - late, 3.0)), many = 10.0 - 2.0 * f, k = (fract((t / TAU_ + 0.5 * f / many + 0.25 * f) * many) - 0.5) * TAU_ / many * r, x = r / max(long_, 0.01), w = 0.30 * long_ * pow(max(0.0, sin(3.14159 * pow(clamp(x, 0.0, 1.0), 0.72))), 0.8) * (1.2 - 0.16 * f); float inside = smoothstep(w, w - 0.02, abs(k)) * step(x, 1.0), edge = exp(-abs(abs(k) - w) * 60.0) * step(x, 1.02), vein = exp(-abs(k) * 55.0) * 0.5 * step(x, 0.93); if (inside > 0.3) { l *= 0.35; shade = 1.0; } l = max(l, edge + vein + inside * 0.20 * smoothstep(0.1, 1.0, x)); }
        add = (hot * pow(l, 1.6) * 0.75 + mid * l * 0.75 + hot * exp(-r * 9.0) * 0.8) * fade; cover = shade * 0.22 * fade;
    }
    else if (kind == 2) {
        float on = smoothstep(0.0, 0.12, progress) * (1.0 - smoothstep(0.65, 1.0, progress)), border = 0.90 + 0.10 * noise(vec2(t * 3.0, seed)); float in_ = smoothstep(border, border - 0.10, r); vec2 w = q * 0.8 + vec2(noise(q * 0.7 + age * 0.6), noise(q * 0.7 - age * 0.5 + 9.0)) * 1.2; float net = pow(1.0 - abs(noise(w * 1.5 + age * 0.5) * 2.0 - 1.0), 5.0) + pow(1.0 - abs(noise(w * 1.7 - age * 0.45 + 20.0) * 2.0 - 1.0), 5.0); float ring = 0.0; for (int i = 0; i < 3; i++) { float f = fract(progress * 2.6 + float(i) / 3.0); ring += exp(-abs(r - f * 0.95) * 34.0) * (1.0 - f); }
        add = (mid * net * 0.55 + hot * pow(net, 3.0) * 0.14 + hot * ring * 0.55 + mid * exp(-abs(r - border + 0.04) * 26.0) * 0.4) * in_ * on; cover = in_ * on * 0.42; add += cool * cover * 0.7;
    }
    else if (kind == 3) {
        float grown = 1.0 - pow(1.0 - clamp(progress / 0.30, 0.0, 1.0), 2.4), fade = 1.0 - smoothstep(0.70, 1.0, progress); float l = 0.0, dark = 0.0; for (int i = 0; i < 2; i++) { float many = i == 0 ? 9.0 : 14.0, id = floor((t / TAU_ + 0.5) * many + float(i) * 0.5), a = (fract((t / TAU_ + 0.5) * many + float(i) * 0.5) - 0.5) * TAU_ / many; float long_ = (0.72 + 0.28 * hash(vec2(id, seed + float(i)))) * grown, bend = (noise(vec2(r * 7.0, id * 3.7 + seed)) - 0.5) * 0.34 * smoothstep(0.0, 0.4, r) + sin(r * 16.0 + id + age * 1.5) * 0.025; float w = (i == 0 ? 0.040 : 0.024) * pow(max(0.0, 1.0 - r / max(long_, 0.01)), 0.7), k = abs(a * r + bend * r); dark = max(dark, smoothstep(w, w * 0.6, k)); l = max(l, exp(-abs(k - w) * 95.0) * step(r, long_)); }
        add = (mid * l * 0.85 + hot * pow(l, 4.0) * 0.45) * fade; cover = dark * 0.85 * fade; add += cool * dark * 0.10 * fade;
    }
    else if (kind == 4) {
        float on = smoothstep(0.0, 0.14, progress) * (1.0 - smoothstep(0.62, 1.0, progress)), a = t - age * 0.22; float saw = abs(fract(a / TAU_ * 24.0) - 0.5) * 2.0, saw2 = abs(fract(a / TAU_ * 12.0) - 0.5) * 2.0; float w = 0.016 + px; float l = smoothstep(w, w * 0.4, abs(r - 0.95)) + smoothstep(w, w * 0.4, abs(r - 0.72)); l += smoothstep(w * 1.2, w * 0.4, abs(r - 0.79 - saw * 0.09)); float tri = step(r, 0.68) * step(0.40, r) * smoothstep(0.02, 0.0, (r - 0.40) / 0.28 - saw2 * 0.98); l += tri * (0.35 + 0.65 * smoothstep(0.05, 0.0, abs((r - 0.40) / 0.28 - saw2 * 0.98))); l += smoothstep(w, w * 0.4, abs(r - 0.36)); vec2 g = vec2(cos(a), sin(a)) * r; float cross_ = min(abs(g.x), abs(g.y)); l += smoothstep(w * 1.4, w * 0.5, cross_) * step(r, 0.36) * step(0.10, r) + smoothstep(0.075, 0.06, r); float dots = length(vec2((fract(a / TAU_ * 48.0) - 0.5) * TAU_ / 48.0 * r, r - 0.915)); l += smoothstep(0.014 + px, 0.006, dots); float worn = 0.45 + 0.75 * fbm(q * 2.3 + seed);
        l = min(l, 1.3) * worn; add = (mid * l * 0.95 + hot * pow(l, 3.0) * 0.30) * on * step(r, 1.0); cover = min(1.0, l) * 0.35 * on;
    }
    else {
        float on = smoothstep(0.0, 0.10, progress) * (1.0 - smoothstep(0.70, 1.0, progress)), a = t * 3.0 + log(r + 0.05) * 7.0 + age * 7.0; float arms = 0.5 + 0.5 * sin(a), torn = fbm(vec2(t * 2.5 + age * 1.3 + log(r + 0.05) * 3.0, r * 5.0 + age * 1.8)); float body = smoothstep(1.0, 0.45, r + (torn - 0.5) * 0.35); add = (mid * pow(arms, 3.0) * torn * 1.5 + hot * pow(arms, 9.0) * torn * 0.7 + mid * exp(-abs(r - 0.20) * 22.0) * 0.8) * body * on * smoothstep(0.10, 0.22, r); cover = body * on * (0.45 + 0.50 * smoothstep(0.55, 0.0, r));
    }
    // Whoever stands in it keeps his own colours.
    level *= smoothstep(0.75, 0.40, abs(p.y * size.y)); ALBEDO = clamp(add * level * energy, vec3(0.0), vec3(60.0)); ALPHA = clamp(cover * level, 0.0, 1.0);
}
