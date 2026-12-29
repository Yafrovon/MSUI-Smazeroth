// Dangerous floor in a boss fight, found through the depth of the picture, so it lies on stairs and slopes. The same rule draws it that strikes, see Patch in the rules.
// First a warning: a sharp red border, the danger creeping up inside it. Then what the boss is made of breaks out and stays: fire, shadow, acid, broken earth, light or frost.
shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, depth_test_disabled, cull_front, fog_disabled, shadows_disabled;
uniform sampler2D depth_map : hint_depth_texture, repeat_disable, filter_nearest;
uniform int figure = 0; // disc, ring, lane, fan, spokes, wave, tiles, haven
uniform int matter = 0; // fire, shadow, acid, earth, light, frost
uniform vec3 size = vec3(1.0);
uniform vec2 off = vec2(0.0);
uniform float reach = 4.0;
uniform float wide = 2.0;
uniform float inner = 0.0;
uniform float turn = 0.0;
uniform float gap = 0.0;
uniform float gap_at = 0.0;
uniform int arms = 3;
uniform int odd = 0;
uniform vec2 holes[4];
uniform int hole_count = 0;
uniform float hole = 2.8;
uniform float front = 0.0;
uniform float full = 0.0;  // how much of the warning is over
uniform float live = 0.0;  // how strongly it burns
uniform float hit = 0.0;   // the moment of the strike, fades
uniform float age = 0.0;
uniform float seed = 0.0;
uniform vec3 tell = vec3(1.0, 0.13, 0.05); // the colour of the warning: red, but not where the floor is red by itself
uniform vec3 hot = vec3(1.0, 0.85, 0.45);
uniform vec3 mid = vec3(1.0, 0.35, 0.05);
uniform vec3 cool = vec3(0.5, 0.05, 0.0);
const float TAU_ = 6.2831853;
float hash(vec2 v) { vec3 q = fract(vec3(v.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
float fbm(vec2 p) { return noise(p) * 0.55 + noise(p * 2.1 + 7.3) * 0.30 + noise(p * 4.3 + 3.1) * 0.15; }
float ridge(vec2 p) { return clamp(1.0 - abs(noise(p) * 2.0 - 1.0), 0.0, 1.0); }
vec3 cells(vec2 p) { vec2 i = floor(p), f = fract(p); float one = 9.0, two = 9.0, id = 0.0; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 g = vec2(float(x), float(y)); vec2 o = vec2(hash(i + g), hash(i + g + 37.0)); float d = length(g + o - f); if (d < one) { two = one; one = d; id = hash(i + g + 11.0); } else if (d < two) two = d; } return vec3(one, two - one, id); }
float rnd(float a) { return a - floor(a / TAU_ + 0.5) * TAU_; }
float depth_of(vec2 p, out float along) {
    float r = length(p), a = atan(p.x, p.y) - turn; along = r / reach;
    if (figure == 1) { along = (r - inner) / max(reach - inner, 0.1); return max(r - reach, inner - r); }
    if (figure == 2) { float x = p.x * cos(turn) - p.y * sin(turn), z = p.x * sin(turn) + p.y * cos(turn); along = z / reach; return max(abs(x) - wide * 0.5, max(-z, z - reach)); }
    if (figure == 3) return max(r - reach, (abs(rnd(a)) - wide * 0.5) * r);
    if (figure == 4) { float k = TAU_ / float(arms), b = a; b -= floor(b / k + 0.5) * k; along = (r - inner) / max(reach - inner, 0.1); return max(max(r - reach, inner - r), cos(b) > 0.0 ? abs(sin(b)) * r - wide * 0.5 : r); }
    if (figure == 5) { along = 0.5; float d = abs(r - front) - wide * 0.5; return gap > 0.0 ? max(d, (gap * 0.5 - abs(rnd(a - gap_at))) * r) : d; }
    if (figure == 6) { vec2 q = p / wide, f = fract(q) - 0.5; float box = (max(abs(f.x), abs(f.y)) - 0.5) * wide; along = 1.0 - 2.0 * max(abs(f.x), abs(f.y)); return max(r - reach, (((int(floor(q.x)) + int(floor(q.y))) & 1) == odd) ? box : -box); }
    if (figure == 7) { float d = r - reach; for (int i = 0; i < hole_count; i++) d = max(d, hole - length(p - holes[i])); along = 1.0 - clamp(-d / 6.0, 0.0, 1.0); return d; }
    return r - reach;
}
void fragment() {
    float z = texture(depth_map, SCREEN_UV).r; vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); vec3 seen = (INV_VIEW_MATRIX * vec4(v.xyz / v.w, 1.0)).xyz; vec3 l = (inverse(MODEL_MATRIX) * vec4(seen, 1.0)).xyz * 2.0; if (any(greaterThan(abs(l), vec3(1.0)))) discard;
    vec3 n = normalize(cross(dFdy(seen), dFdx(seen)) + vec3(0.0, 1e-9, 0.0)); float level = smoothstep(0.3, 0.6, abs(n.y)) * smoothstep(1.0, 0.55, abs(l.y)); vec2 p = l.xz * size.xz - off, w = seen.xz; float along, d = depth_of(p, along); vec3 add = vec3(0.0); float cover = 0.0; float into = clamp(-d, 0.0, 50.0), r = length(p), a = atan(p.x, p.y);
    // ── the warning ──
    float warn = (1.0 - live) * smoothstep(0.0, 0.06, full) * step(live, 0.999); if (warn > 0.0) {
        vec3 red = tell; float inside = smoothstep(0.03, -0.03, d), pulse = 0.82 + 0.18 * sin(age * mix(6.0, 22.0, full)); 
        float rim = smoothstep(0.17, 0.05, abs(d + 0.07)), halo = exp(-into * 1.5) * inside, outer = exp(-max(d, 0.0) * 5.0) * (1.0 - inside) * 0.35;
        float creep = figure == 6 || figure == 7 ? step(0.0, full) * full : step(along, full), edge = figure == 6 || figure == 7 ? 0.0 : exp(-pow((along - full) * reach * 1.6, 2.0)); float streak = pow(ridge(w * 1.3 + vec2(age * 0.5, -age * 0.35) + seed), 5.0) * 0.55 + fbm(w * 0.8 - age * 0.25) * 0.25; float hatch = smoothstep(0.55, 0.75, abs(fract((w.x + w.y) * 0.42 - age * 0.25) - 0.5) * 2.0) * 0.16;
        float body = inside * (0.10 + 0.16 * full + creep * (0.17 + streak * (0.55 + 0.6 * full) + hatch)) ; add += (mix(red, mid, 0.18) * body + red * (rim * 1.25 + halo * 0.30 + outer) * pulse + mix(red, hot, 0.35) * edge * inside * 0.55) * warn; cover += (inside * (0.34 + 0.22 * full * creep) + rim * 0.45) * warn;
        // Where a wave will run and where its hole will be is told before it runs.
        if (figure == 5) { float far = smoothstep(reach, reach - 1.0, r) * smoothstep(inner - 0.4, inner + 0.4, r); float ring = pow(0.5 + 0.5 * cos((r - age * 7.0) * 1.7), 6.0) * 0.30 * far; float hold = 1.0; if (gap > 0.0) { float g = abs(rnd(a - turn - gap_at)); hold = step(gap * 0.5, g); float side = smoothstep(0.14, 0.04, abs(g - gap * 0.5) * r); add += vec3(0.55, 1.0, 0.75) * side * far * 0.9 * warn; add += vec3(0.25, 0.8, 0.5) * (1.0 - hold) * far * 0.10 * warn; } add += red * ring * hold * warn; }
        // The dry places are marked in a colour of their own.
        if (figure == 7) for (int i = 0; i < hole_count; i++) { float h = length(p - holes[i]); add += vec3(0.45, 1.0, 0.70) * (smoothstep(0.20, 0.06, abs(h - hole + 0.12)) * 1.1 + smoothstep(hole, 0.0, h) * 0.16 + pow(0.5 + 0.5 * cos((h + age * 3.0) * 3.2), 8.0) * step(h, hole) * 0.25) * warn; }
    }
    // ── what breaks out ──
    if (live > 0.0) {
        float rag = (fbm(w * 1.7 + seed) - 0.5) * 0.55, e = d + rag * smoothstep(0.0, 1.2, wide), on = smoothstep(0.06, -0.10, e), lip = exp(-pow((e + 0.12) * 4.2, 2.0)), deep = smoothstep(0.0, 1.6, -e); vec3 m = vec3(0.0); float c = 0.0;
        if (matter == 0) { vec3 k = cells(w * 0.85 + vec2(fbm(w * 0.6), fbm(w * 0.6 + 9.0)) * 0.9); float crack = smoothstep(0.16, 0.0, k.y), flow = fbm(w * 1.5 + vec2(age * 0.35, -age * 0.5)), lava = smoothstep(0.42, 0.72, flow); m = vec3(0.05, 0.018, 0.01) + mix(cool, mid, lava) * (0.18 + 0.50 * lava) + mix(mid, hot, crack * 0.35) * crack * (0.42 + 0.22 * sin(age * 3.0 + k.z * 20.0)) + hot * pow(lava, 4.0) * 0.16; c = 0.90; m += mix(mid, hot, 0.35) * lip * 0.75; }
        else if (matter == 1) { float s = a + r * 0.35 - age * 0.9; vec2 q = vec2(cos(s), sin(s)) * r; float t = pow(ridge(q * 0.9 + seed), 4.0), u = pow(ridge(q * 2.1 - age * 0.3), 6.0); m = vec3(0.02, 0.004, 0.035) + cool * (0.25 + 0.5 * fbm(q * 0.8)) + mid * (t * 0.50 + u * 0.28) + hot * t * u * 0.7 + mix(mid, hot, 0.25) * lip * 0.85; c = 0.90; }
        else if (matter == 2) { vec3 b = cells(w * 1.5 + vec2(0.0, age * 0.12)); float swell = 0.5 + 0.5 * sin(age * (2.0 + b.z * 3.0) + b.z * 30.0), ring = smoothstep(0.07, 0.0, abs(b.x - 0.32 * swell)), film = fbm(w * 1.1 + vec2(age * 0.22, age * 0.16)), shine = pow(ridge(w * 0.9 + vec2(age * 0.3, 0.0)), 8.0); m = mix(cool * 0.45, mid * 0.62, film) + mid * ring * 0.45 + hot * (shine * 0.26 + ring * swell * 0.18) + mix(mid, hot, 0.35) * lip * 0.65; c = 0.84; }
        else if (matter == 3) { vec3 k = cells(w * 0.62 + vec2(fbm(w * 0.5), fbm(w * 0.5 + 4.0)) * 1.1); float crack = smoothstep(0.10, 0.0, k.y), heat = 0.45 + 0.55 * hit; m = vec3(0.10, 0.062, 0.045) * (0.6 + 0.7 * k.z) + mix(mid, hot, crack * heat) * crack * (0.40 + 0.6 * heat) + mid * lip * 0.65; c = 0.72; }
        else if (matter == 4) { float beams = pow(0.5 + 0.5 * cos(a * 24.0 + age * 0.8), 6.0), weave = pow(ridge(w * 1.4 + age * 0.3), 6.0); m = mid * (0.30 + 0.35 * beams + 0.6 * weave) + hot * (weave * 0.4 + lip * 1.0); c = 0.35; }
        else { vec3 k = cells(w * 0.7 + vec2(noise(w), noise(w + 5.0)) * 0.8); float crack = smoothstep(0.07, 0.0, k.y); m = mix(vec3(0.03, 0.12, 0.34), vec3(0.18, 0.44, 0.74), k.z) + vec3(0.6, 0.85, 1.0) * crack * 0.5 + hot * lip * 0.6; c = 0.80; }
        float flash = hit * hit; add += (m * on * (matter == 4 ? 1.0 : c) + mix(mid, hot, 0.2) * on * flash * 0.30 + mid * exp(-max(e, 0.0) * 2.6) * (1.0 - on) * 0.26) * live; cover = max(cover, on * c * live);
    }
    ALBEDO = add * level; ALPHA = clamp(cover * level, 0.0, 1.0);
}
