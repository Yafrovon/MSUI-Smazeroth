// A sign of light that hangs in the air and always looks at the camera.
// kind 0: a burning cross, cut downward and then across. 1: a small sun. 2: an eye that opens, looks and shuts. 3: a halo with rays. 4: three claw marks. 5: scales of a snow crystal.
shader_type spatial;
render_mode unshaded, blend_premul_alpha, cull_disabled, depth_draw_never, fog_disabled, shadows_disabled;
uniform int kind = 0;
uniform vec3 hot = vec3(1.0);
uniform vec3 mid = vec3(1.0, 0.6, 0.2);
uniform vec3 cool = vec3(0.5, 0.1, 0.0);
uniform float energy = 1.2;
uniform float progress = 0.0;
uniform float seed = 0.0;
uniform float roll = 0.0;
float hash(vec2 v) { vec3 q = fract(vec3(v.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
float fbm(vec2 p) { return noise(p) * 0.55 + noise(p * 2.1 + 5.2) * 0.29 + noise(p * 4.3 + 1.7) * 0.16; }
mat2 spin(float a) { return mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a))); }
void vertex() {
    MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0], INV_VIEW_MATRIX[1], INV_VIEW_MATRIX[2], MODEL_MATRIX[3]);
    MODELVIEW_MATRIX = MODELVIEW_MATRIX * mat4(vec4(length(MODEL_MATRIX[0].xyz), 0, 0, 0), vec4(0, length(MODEL_MATRIX[1].xyz), 0, 0), vec4(0, 0, length(MODEL_MATRIX[2].xyz), 0), vec4(0, 0, 0, 1));
}
// A bar from a to b that is thick in the middle and pointed at both ends. x: how much, y: how near its heart.
vec2 bar(vec2 p, vec2 a, vec2 b, float wide, float drawn) { vec2 ab = b - a; float l = length(ab), k = clamp(dot(p - a, ab) / (l * l), 0.0, 1.0), d = length(p - a - ab * k); float w = wide * pow(max(0.0, sin(3.14159 * clamp(k * 0.94 + 0.03, 0.0, 1.0))), 0.55) * step(k, drawn); return vec2(smoothstep(w, w * 0.55, d) * step(0.001, w), smoothstep(w * 0.7, 0.0, d) * step(0.001, w)); }
void fragment() {
    vec2 p = spin(roll) * (UV * 2.0 - 1.0) * vec2(1.0, -1.0); float r = length(p), t = atan(p.y, p.x); vec3 add = vec3(0.0); float cover = 0.0;
    if (kind == 0) {
        float rag = (fbm(p * 7.0 + vec2(seed, -TIME * 1.6)) - 0.5) * 0.05; vec2 q = p + rag; float gone = smoothstep(0.45, 1.0, progress);
        vec2 down = bar(q, vec2(0.0, 0.94), vec2(0.0, -0.94), 0.105, smoothstep(0.0, 0.10, progress) * 1.02), side = bar(q, vec2(-0.60, 0.30), vec2(0.60, 0.30), 0.092, smoothstep(0.08, 0.17, progress) * 1.02); vec2 all = max(down, side);
        float d = min(abs(q.x) + max(0.0, abs(q.y) - 0.94), abs(q.y - 0.30) + max(0.0, abs(q.x) - 0.60)), eaten = smoothstep(gone - 0.10, gone + 0.05, fbm(p * 5.0 + seed) * 1.1);
        float lick = pow(max(0.0, 1.0 - d * 5.0), 2.0) * fbm(vec2(p.x * 6.0, p.y * 4.0 - TIME * 3.4) + seed) * smoothstep(0.02, 0.18, progress);
        add = (hot * all.y * 1.5 + mid * all.x * 0.9 + mid * lick * 0.9 + cool * pow(max(0.0, 1.0 - d * 2.6), 3.0) * 0.35 * smoothstep(0.0, 0.1, progress)) * eaten * (1.0 - gone * 0.6); cover = all.x * eaten * 0.35;
    }
    else if (kind == 1) {
        float grown = 1.0 - pow(1.0 - clamp(progress / 0.22, 0.0, 1.0), 3.0), burst = smoothstep(0.62, 1.0, progress), core = 0.36 * grown * (1.0 + burst * 0.9); vec2 q = p / max(core, 0.01); float d = length(q);
        float boil = fbm(q * 2.6 + vec2(TIME * 0.5, -TIME * 0.7) + seed), disc = smoothstep(1.0, 0.93, d), rim = pow(clamp(d, 0.0, 1.0), 3.0) * disc;
        float rays = pow(noise(vec2(t * 3.82 + seed + TIME * 0.35, 1.0)) * 0.6 + noise(vec2(t * 9.55 - TIME * 0.5, 7.0)) * 0.4, 2.2) * 2.6, crown = exp(-max(0.0, d - 1.0) * (1.6 - burst)) * step(1.0, d);
        float spikes = pow(abs(cos(t * 6.0 + TIME * 0.25)), 26.0) * exp(-max(0.0, d - 1.0) * 0.9) * step(1.0, d);
        add = (mix(mid, hot, smoothstep(0.25, 0.75, boil)) * disc * (0.75 + 0.5 * boil) + mid * rim * 0.6 + (mid * rays * crown + hot * spikes * 0.7 + cool * exp(-max(0.0, d - 1.0) * 1.1) * 0.35 * step(1.0, d)) * smoothstep(1.0, 0.6, r)) * (1.0 - burst); cover = disc * 0.8 * (1.0 - burst);
    }
    else if (kind == 2) {
        float open = smoothstep(0.0, 0.16, progress) * (1.0 - smoothstep(0.80, 0.95, progress)), glare = smoothstep(0.30, 0.42, progress) * (1.0 - smoothstep(0.55, 0.85, progress)); float lid = (0.50 * open + 0.012) * (1.0 - pow(abs(p.x) / 0.92, 1.8)); float in_ = smoothstep(0.0, 0.03, lid - abs(p.y)) * step(abs(p.x), 0.92), edge = exp(-abs(abs(p.y) - max(lid, 0.0)) * 20.0) * step(abs(p.x), 0.94);
        float iris = smoothstep(0.40, 0.375, r), fibre = 0.55 + 0.45 * noise(vec2(t * 11.0, r * 3.0 - TIME * 0.4 + seed)), wide = mix(0.075, 0.19, glare), slit = smoothstep(1.0, 0.72, length(p / vec2(wide * 0.55, 0.34)));
        float lash = pow(abs(cos(t * 8.0)), 30.0) * smoothstep(0.98, 0.5, r) * smoothstep(0.42, 0.6, r) * open; vec3 white = mix(cool * 0.35, mid * 0.35, smoothstep(0.9, 0.2, abs(p.x)));
        add = in_ * (white + iris * (mix(cool, mid, smoothstep(0.38, 0.12, r)) * fibre * 1.6 + hot * exp(-abs(r - 0.17) * 22.0) * 0.5 + hot * exp(-abs(r - 0.385) * 40.0) * 0.4)) * (1.0 - slit) + in_ * hot * exp(-abs(length(p / vec2(wide * 0.55, 0.34)) - 1.0) * 9.0) * (0.5 + glare * 1.6) + (mid * edge * 1.3 + hot * pow(edge, 4.0) * 0.6) + mid * lash * 0.7; cover = max(in_ * 0.92, edge * 0.5) * smoothstep(0.0, 0.08, progress) * (1.0 - smoothstep(0.93, 1.0, progress)); add *= smoothstep(0.0, 0.05, progress) * (1.0 - smoothstep(0.93, 1.0, progress));
    }
    else if (kind == 3) {
        float on = smoothstep(0.0, 0.18, progress) * (1.0 - smoothstep(0.6, 1.0, progress)), a = t + TIME * 0.35; float ring = exp(-abs(r - 0.52) * 46.0) + exp(-abs(r - 0.44) * 70.0) * 0.7, k = mod(a, 0.5236) - 0.2618, long_ = pow(max(0.0, 1.0 - abs(k) * r * 26.0 / (0.25 + 1.3 * (1.0 - r))), 1.5) * smoothstep(0.54, 0.58, r) * smoothstep(1.0, 0.72, r); float k2 = mod(a + 0.2618, 0.5236) - 0.2618, short_ = pow(max(0.0, 1.0 - abs(k2) * r * 30.0 / (0.2 + 1.2 * (0.82 - r))), 1.5) * smoothstep(0.54, 0.58, r) * smoothstep(0.82, 0.62, r);
        add = (hot * (pow(ring, 2.0) * 0.5 + long_ * 0.35) + mid * (ring * 0.8 + long_ * 0.8 + short_ * 0.7) + cool * exp(-abs(r - 0.5) * 7.0) * 0.25) * on; cover = min(1.0, ring + long_) * 0.25 * on;
    }
    else if (kind == 4) {
        float gone = smoothstep(0.35, 1.0, progress), eaten = smoothstep(gone - 0.10, gone + 0.05, fbm(p * 6.0 + seed) * 1.1); vec2 all = vec2(0.0); for (int i = -1; i <= 1; i++) { float x = float(i) * 0.36, bend = p.y * p.y * 0.14; all = max(all, bar(vec2(p.x + bend, p.y) + (fbm(p * 9.0 + seed) - 0.5) * 0.04, vec2(x + 0.30, 0.86 - abs(float(i)) * 0.12), vec2(x - 0.22, -0.86 + abs(float(i)) * 0.12), 0.095, smoothstep(0.03 * float(i + 1), 0.10 + 0.03 * float(i + 1), progress) * 1.02)); }
        add = (hot * all.y * 1.3 + mid * all.x * 1.0) * eaten * (1.0 - gone * 0.7); cover = all.x * eaten * 0.55;
    }
    else {
        float grown = smoothstep(0.0, 0.20, progress), on = 1.0 - smoothstep(0.55, 1.0, progress); float k = abs(mod(t, 1.0472) - 0.5236); vec2 q = vec2(cos(k), sin(k)) * r; float l = smoothstep(0.034, 0.012, q.y) * smoothstep(0.92 * grown, 0.88 * grown, q.x); for (int i = 0; i < 3; i++) { float at_ = (0.32 + 0.21 * float(i)); vec2 b = q - vec2(at_, 0.0); float along = dot(b, vec2(0.5, 0.866)), off = abs(dot(b, vec2(-0.866, 0.5))); l = max(l, smoothstep(0.028, 0.010, off) * step(0.0, along) * smoothstep(0.24 - 0.05 * float(i), 0.21 - 0.05 * float(i), along) * step(at_, 0.92 * grown)); }
        l = max(l, exp(-abs(r - 0.22) * 60.0) * grown); add = (hot * pow(l, 2.0) * 0.8 + mid * l * 0.8 + cool * exp(-r * 3.0) * 0.3 * grown) * on; cover = l * 0.35 * on;
    }
    ALBEDO = add * energy; ALPHA = clamp(cover, 0.0, 1.0);
}
