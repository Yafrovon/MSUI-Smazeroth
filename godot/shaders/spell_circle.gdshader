// A spell circle drawn with exact lines at any size: rings, a star that belongs to the school of magic, and runes
// built from strokes. It writes itself on, turns, and burns away.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, fog_disabled, shadows_disabled;
uniform vec4 hot : source_color = vec4(1.0);
uniform vec4 mid : source_color = vec4(1.0, 0.6, 0.2, 1.0);
uniform vec4 cool : source_color = vec4(0.5, 0.1, 0.0, 1.0);
uniform float energy = 2.0;
uniform float progress = 0.0;
uniform float write = 0.3;     // share of its life spent writing itself on
uniform float burn = 0.3;      // share spent burning away
uniform float spin = 0.4;
uniform float seed = 0.0;
uniform int style = 0;         // 0 holy, 1 fire, 2 frost, 3 arcane, 4 nature, 5 war, 6 target
const float PI2 = 6.2831853;
float h1(float n) { return fract(sin(n * 127.1 + seed * 31.7) * 43758.5453); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); float a = i.x + i.y * 57.0; return mix(mix(h1(a), h1(a + 1.0), f.x), mix(h1(a + 57.0), h1(a + 58.0), f.x), f.y); }
float seg(vec2 p, vec2 a, vec2 b) { vec2 q = p - a, d = b - a; return length(q - d * clamp(dot(q, d) / dot(d, d), 0.0, 1.0)); }
vec2 turn(vec2 p, float a) { float c = cos(a), s = sin(a); return vec2(c * p.x - s * p.y, s * p.x + c * p.y); }
// A line of light: a sharp core with a soft skirt.
float line(float d, float w) { float aa = fwidth(d) * 0.9; return smoothstep(w + aa, w - aa * 0.5, abs(d)) + 0.13 * exp(-abs(d) * 42.0) + 0.012 * exp(-abs(d) * 9.0); }
float poly(vec2 p, float n, float r) { float a = atan(p.x, p.y), w = PI2 / n; return cos(floor(0.5 + a / w) * w - a) * length(p) - r * cos(PI2 / n * 0.5); }
// One rune in a unit cell: up to five strokes between nine points.
float rune(vec2 p, float id) {
    float d = 9.0;
    for (int i = 0; i < 5; i++) {
        float k = id * 9.1 + float(i) * 3.7; if (i > 2 && h1(k + 5.0) < 0.45) continue;
        vec2 a = vec2(floor(h1(k) * 3.0) - 1.0, floor(h1(k + 1.0) * 3.0) - 1.0), b = vec2(floor(h1(k + 2.0) * 3.0) - 1.0, floor(h1(k + 3.0) * 3.0) - 1.0);
        if (a == b) b.y = -b.y + (a.y == 0.0 ? 1.0 : 0.0); d = min(d, seg(p, a * vec2(0.26, 0.38), b * vec2(0.26, 0.38)));
    }
    return d;
}
float runes(vec2 c, float r0, float r1, float n, float shift) {
    float r = length(c); float a = atan(c.y, c.x) / PI2 + shift; float cell = floor(a * n); vec2 q = vec2(fract(a * n) - 0.5, (r - (r0 + r1) * 0.5) / (r1 - r0));
    if (abs(q.y) > 0.6) return 0.0; float tall = (r1 - r0); float wide = r * PI2 / n; q.x *= wide / tall; float d = rune(q, mod(cell, n)) * tall; return line(d, tall * 0.035);
}
void fragment() {
    vec2 c = UV * 2.0 - 1.0; float r = length(c); if (r > 1.0) discard; float a = atan(c.y, c.x); float t = TIME * spin; float v = 0.0; float w = 0.0045;
    vec2 u = turn(c, t), l = turn(c, -t * 0.7);
    if (style == 6) { // a sight closing on its mark
        float shut = mix(1.35, 1.0, smoothstep(0.0, write, progress)); float R = r * shut; v += line(R - 0.78, w * 1.6) * step(0.0, sin(atan(u.y, u.x) * 4.0) + 0.55); v += line(R - 0.62, w) * step(0.2, sin(atan(l.y, l.x) * 12.0));
        float x = min(abs(c.x), abs(c.y)); v += line(x, w) * smoothstep(0.30, 0.34, R) * smoothstep(0.98, 0.9, R); v += line(poly(turn(c, PI2 / 8.0) * shut, 4.0, 0.36), w); v += runes(u, 0.80, 0.92, 28.0, 0.0) * 0.8;
    } else {
        v += line(r - 0.955, w * 1.7) + line(r - 0.90, w * 0.8); v += runes(u, 0.76, 0.89, style == 2 ? 24.0 : 30.0, 0.0); v += line(r - 0.745, w);
        if (style == 0) { v += line(poly(l, 4.0, 0.74), w) + line(poly(turn(l, PI2 / 8.0), 4.0, 0.74), w); v += line(r - 0.40, w * 1.3) + line(r - 0.36, w * 0.7); float k = abs(sin(atan(l.y, l.x) * 4.0)); v += line((r - mix(0.12, 0.34, pow(1.0 - k, 6.0))), w); v += pow(max(0.0, cos(a * 8.0 + t)), 40.0) * smoothstep(1.0, 0.2, r) * 0.35; }
        else if (style == 1) { v += line(poly(l, 3.0, 0.74), w * 1.2) + line(poly(turn(l, PI2 / 6.0), 3.0, 0.74), w * 1.2); float f = r - 0.42 - 0.07 * abs(fract(atan(u.y, u.x) / PI2 * 12.0 - r * 1.5) - 0.5) * 2.0; v += line(f, w * 1.2) + line(r - 0.33, w); v += runes(l, 0.18, 0.31, 9.0, 0.0); }
        else if (style == 2) { for (int i = 0; i < 6; i++) { vec2 q = turn(l, float(i) * PI2 / 6.0); v += line(seg(q, vec2(0.0), vec2(0.70, 0.0)), w); q.y = abs(q.y); for (int j = 0; j < 3; j++) { float at = 0.26 + float(j) * 0.15; v += line(seg(q, vec2(at, 0.0), vec2(at + 0.10, 0.11 - float(j) * 0.02)), w * 0.9); } } v += line(poly(l, 6.0, 0.24), w); }
        else if (style == 3) { v += line(poly(l, 5.0, 0.74), w); vec2 q = l; for (int i = 0; i < 5; i++) { vec2 g = turn(vec2(0.0, 0.74), float(i) * PI2 / 5.0), e = turn(vec2(0.0, 0.74), float(i + 2) * PI2 / 5.0); v += line(seg(q, g, e), w); v += line(length(q - g) - 0.055, w); } v += line(r - 0.25, w) + runes(u, 0.12, 0.23, 7.0, 0.0); }
        else if (style == 4) { float k = atan(l.y, l.x); v += line(r - 0.40 - 0.30 * abs(sin(k * 3.0)), w * 1.2) + line(r - 0.24 - 0.14 * abs(cos(k * 3.0)), w); v += line(r - 0.16, w); }
        else { v += line(poly(l, 8.0, 0.72), w * 1.4); for (int i = 0; i < 8; i++) { vec2 q = turn(l, float(i) * PI2 / 8.0); q.y = abs(q.y); v += line(seg(q, vec2(0.30, 0.0), vec2(0.62, 0.05)), w); } v += line(r - 0.28, w * 1.8); }
    }
    // Written on by a bright point running round, burnt off through noise.
    float seen = clamp(progress / max(0.001, write), 0.0, 1.0); float where = fract(a / PI2 + 0.25 + r * 0.35); float on = smoothstep(seen * 1.12, seen * 1.12 - 0.05, where); float tip = exp(-abs(where - seen * 1.1) * 30.0) * step(seen, 0.999);
    float gone = smoothstep(1.0 - burn, 1.0, progress); float ash = vn(c * 9.0 + 3.0) * 0.6 + vn(c * 23.0) * 0.4; float stay = smoothstep(gone * 1.15 - 0.12, gone * 1.15 + 0.02, ash); float ember = exp(-abs(ash - gone * 1.15) * 16.0) * step(0.001, gone);
    float beat = 0.86 + 0.14 * vn(vec2(a * 5.0, TIME * 5.0)); float x = v * on * stay * beat; float wash = (0.012 + 0.03 * vn(c * 5.0 + TIME * 0.6)) * smoothstep(1.0, 0.55, r) * on * (1.0 - gone);
    vec3 col = mix(mid.rgb, hot.rgb, clamp(x * 0.55 - 0.15, 0.0, 1.0)) * x + mid.rgb * wash + cool.rgb * wash * 1.5 + hot.rgb * tip * v * 1.1 + mid.rgb * ember * v * 0.9;
    ALBEDO = col * energy;
}
