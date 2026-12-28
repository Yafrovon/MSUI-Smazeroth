// A breaking wave with a body: a back that swells up, a lip that folds over, a hollow face behind it. The mesh is a plain sheet of UV; what it is comes from three outlines, the swell, the curl and the collapse.
shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled, shadows_disabled, depth_draw_always;
#include "res://shaders/fx_light.gdshaderinc"
global uniform vec3 wow_ambient;
global uniform vec3 wow_diffuse;
global uniform vec3 wow_sun;
uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_linear;
uniform int kind = 0;        // 0 the wave, 1 the roll of foam at its foot
uniform float age = 0.0;
uniform float wide = 13.0;
uniform float high = 4.6;
uniform float rise = 1.0;
uniform float curl = 0.5;
uniform float crash = 0.0;
uniform float gone = 0.0;
uniform vec3 glow = vec3(0.2, 0.8, 0.9);
const vec2 A[12] = { vec2(-2.4, -0.12), vec2(-1.8, 0.13), vec2(-1.15, 0.43), vec2(-0.55, 0.78), vec2(-0.1, 0.97), vec2(0.14, 0.98), vec2(0.25, 0.90), vec2(0.25, 0.77), vec2(0.22, 0.58), vec2(0.28, 0.36), vec2(0.46, 0.13), vec2(0.90, -0.12) };
const vec2 B[12] = { vec2(-2.2, -0.12), vec2(-1.6, 0.16), vec2(-0.95, 0.52), vec2(-0.35, 0.86), vec2(0.2, 1.04), vec2(0.80, 0.94), vec2(1.16, 0.52), vec2(0.88, 0.74), vec2(0.42, 0.76), vec2(0.04, 0.46), vec2(0.13, 0.13), vec2(0.66, -0.12) };
const vec2 C[12] = { vec2(-2.7, -0.12), vec2(-1.9, 0.08), vec2(-1.2, 0.20), vec2(-0.5, 0.33), vec2(0.1, 0.41), vec2(0.7, 0.40), vec2(1.25, 0.29), vec2(1.6, 0.16), vec2(1.8, 0.05), vec2(1.95, -0.02), vec2(2.05, -0.07), vec2(2.2, -0.12) };
varying vec3 wpos;
varying vec3 wnormal;
varying float puff;          // how far a lump of foam stands out
varying vec4 lie;            // yards across, along the outline 0 to 1, height 0 to 1, how much of it has collapsed
vec2 key(int i, float c, float k) { i = clamp(i, 0, 11); return mix(mix(A[i], B[i], c), C[i], k); }
vec2 outline(float v, float c, float k) {
    float x = clamp(v, 0.0, 1.0) * 11.0; int i = min(int(floor(x)), 10); float f = x - float(i); vec2 a = key(i - 1, c, k), b = key(i, c, k), d = key(i + 1, c, k), e = key(i + 2, c, k);
    return 0.5 * (2.0 * b + (d - a) * f + (2.0 * a - 5.0 * b + 4.0 * d - e) * f * f + (3.0 * b - a - 3.0 * d + e) * f * f * f);
}
float fallen(float s) { return smoothstep(0.0, 1.0, clamp(crash * 1.7 - 0.7 * fx_noise3(vec3(s * 2.6, 3.0, 1.0)), 0.0, 1.0)); }
// Balls of foam that tumble over each other. The pattern closes around the roll.
float lumps(float x, float a) { vec2 o = vec2(cos(a - age * 5.0), sin(a - age * 5.0)); float big = 1.0 - abs(fx_noise3(vec3(x * 1.1, o * 1.5 + 4.0)) * 2.0 - 1.0), mid = 1.0 - abs(fx_noise3(vec3(x * 2.7 + 9.0, o * 2.6 + age * 0.8)) * 2.0 - 1.0), small = 1.0 - abs(fx_noise3(vec3(x * 6.0, o * 5.0 + 20.0)) * 2.0 - 1.0); return big * 0.45 + mid * 0.38 + small * 0.22 - 0.48; }
vec3 place(vec2 uv) {
    float s = uv.x * 2.0 - 1.0, x = s * wide * 0.5, side = abs(s), slow = fx_noise3(vec3(x * 0.34, age * 0.7, 3.0)) - 0.5, k = fallen(s);
    float c = clamp(curl * (1.12 - 0.75 * side * side) + slow * 0.75 * curl, 0.0, 1.0), edge = pow(max(1.0 - pow(side, 2.8), 0.0), 0.62), h = high * rise * edge * (1.0 + slow * 0.26);
    float lag = -side * side * high * 0.62 + slow * 0.6;
    if (kind == 1) {
        vec2 foot = mix(outline(0.90, c, k), outline(0.62, c, k), k); float r = high * (0.17 + 0.10 * k) * edge * (0.35 + 0.65 * rise) * (0.55 + 0.6 * curl) * (0.75 + 0.7 * fx_noise3(vec3(x * 0.8, age * 1.7, 9.0))), a = uv.y * 6.2832;
        r *= 1.0 + lumps(x, a) * 1.25;
        return vec3(x, r * 0.55 - 0.1 + sin(a) * r, foot.x * high * (0.55 + 0.45 * edge) + lag + 0.25 * r - cos(a) * r * 1.25);
    }
    vec2 p = outline(uv.y, c, k); return vec3(x, p.y * h - (1.0 - rise) * 0.3, p.x * high * (0.55 + 0.45 * edge) + lag);
}
void vertex() {
    vec2 e = vec2(1.0 / 110.0, 1.0 / 84.0); float su = UV.x > 0.5 ? -1.0 : 1.0, sv = UV.y > 0.5 ? -1.0 : 1.0; vec3 p = place(UV), du = (place(UV + vec2(e.x * su, 0.0)) - p) * su, dv = (place(UV + vec2(0.0, e.y * sv)) - p) * sv; vec3 n = cross(dv, du); if (kind == 1) n = -n; n = length(n) < 1e-7 ? vec3(0.0, 1.0, 0.0) : normalize(n);
    puff = kind == 1 ? lumps((UV.x * 2.0 - 1.0) * wide * 0.5, UV.y * 6.2832) + 0.48 : 0.0; float s = UV.x * 2.0 - 1.0, k = fallen(s), way = UV.y < 0.52 ? -1.0 : 1.0;
    if (kind == 0) { float body = smoothstep(0.0, 0.12, UV.y) * smoothstep(1.0, 0.9, UV.y); float ridge = fx_noise3(vec3(p.x * 1.1, UV.y * 7.0 + way * age * 2.2, 2.0)) - 0.5, lump = fx_noise3(vec3(p.x * 2.6, UV.y * 20.0 + way * age * 5.0, 12.0)) - 0.5, lip = smoothstep(0.13, 0.0, abs(UV.y - 0.53)); p += n * body * (ridge * 0.42 + lump * (0.10 + 0.55 * lip * curl + 0.75 * k)) * min(1.0, rise * 1.2); }
    VERTEX = p; wpos = (MODEL_MATRIX * vec4(p, 1.0)).xyz; wnormal = normalize(mat3(MODEL_MATRIX) * n); NORMAL = n; lie = vec4(p.x, UV.y, clamp(p.y / max(high, 0.1), 0.0, 1.2), k);
}
// Foam as one paints it: walls between bubbles, that grow together the more of it there is.
vec2 hash2(vec2 p) { p = fract(p * vec2(0.1031, 0.1030) + 0.37); p += dot(p, p.yx + 33.33); return fract(vec2((p.x + p.y) * p.x, (p.x + p.y) * p.y) * 7.13); }
float walls(vec2 p, float t) { vec2 c = floor(p), f = fract(p); float a = 8.0, b = 8.0; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { vec2 g = vec2(float(i), float(j)), o = hash2(c + g); o = 0.5 + 0.42 * sin(t + 6.2832 * o); vec2 r = g + o - f; float d = dot(r, r); if (d < a) { b = a; a = d; } else if (d < b) b = d; } return sqrt(b) - sqrt(a); }
void fragment() {
    vec3 view = normalize(CAMERA_POSITION_WORLD - wpos), n = normalize(wnormal + vec3(0.0, 1e-6, 0.0)); float v = lie.y, k = lie.w, way = v < 0.52 ? -1.0 : 1.0, run = v * high * 3.6 + way * age * 7.5; vec2 q = vec2(lie.x, run);
    // Water is drawn up the face and over the lip, in long threads.
    float thread = fx_noise3(vec3(q.x * 2.6, q.y * 0.45, 1.0)), fine = fx_noise3(vec3(q.x * 7.0, q.y * 1.3, 6.0)), grain = fx_noise3(vec3(q.x * 15.0, q.y * 5.0, 11.0));
    vec3 bent = vec3(fx_noise3(vec3(q.x * 3.1, q.y * 0.7, 20.0)) - 0.5, fx_noise3(vec3(q.x * 2.2, q.y * 0.9, 27.0)) - 0.5, fx_noise3(vec3(q.x * 8.0, q.y * 1.9, 34.0)) - 0.5); vec3 m = normalize(n + bent * vec3(1.0, 0.7, 0.55)); if (dot(m, view) < 0.0) m = normalize(m - view * dot(m, view) * 1.05);
    float lip = smoothstep(0.24, 0.0, abs(v - 0.53)), thin = clamp(lip * 0.85 + lie.z * 0.35, 0.0, 1.0) * (1.0 - k * 0.7);
    vec3 light = min(wow_diffuse * max(dot(m, wow_sun), 0.0) + wow_ambient * mix(0.5, 1.0, m.y * 0.5 + 0.5) + min(fx_lighting(wpos, m) * 0.6, vec3(0.9)), vec3(1.5)); float bright = dot(light, vec3(0.33));
    vec3 deep = mix(vec3(0.003, 0.040, 0.070), vec3(0.012, 0.150, 0.200), smoothstep(0.0, 0.8, lie.z)); vec3 water = mix(deep, vec3(0.04, 0.42, 0.45), thin * thin * (0.35 + 0.9 * thread)); water *= (0.50 + 1.0 * bright) * (0.62 + 0.75 * thread); water += vec3(0.20, 0.55, 0.58) * pow(fx_noise3(vec3(q.x * 4.2, q.y * 0.30, 60.0)), 6.0) * 1.6 * (0.3 + bright);
    float through = pow(clamp(dot(-view, wow_sun) * 0.5 + 0.5, 0.0, 1.0), 2.0); water += vec3(0.08, 0.55, 0.50) * thin * thin * (0.18 + 0.75 * through) + glow * thin * 0.10 * (0.4 + fine);
    float fres = pow(1.0 - clamp(dot(m, view), 0.0, 1.0), 3.5); vec3 sky = mix(vec3(0.42, 0.56, 0.66), wow_ambient + wow_diffuse * 0.35, 0.45); vec3 back = texture(screen, clamp(SCREEN_UV + (VIEW_MATRIX * vec4(bent, 0.0)).xy * 0.10, vec2(0.002), vec2(0.998))).rgb;
    water = mix(water, min(back, vec3(1.6)) * vec3(0.30, 0.74, 0.80), clamp(0.10 + 0.34 * thin, 0.0, 0.45) * (1.0 - fres)); water = mix(water, sky, fres * 0.62); float gleam = pow(max(dot(m, normalize(wow_sun + view)), 0.0), 70.0); water += (wow_diffuse + vec3(0.2)) * gleam * 0.9;
    // Foam: thick on the lip and at the foot, drawn out to lace on the face and the back, most of it once the wave has fallen.
    float much = smoothstep(0.10, 0.0, abs(v - 0.53)) * (0.40 + 0.62 * curl) + smoothstep(0.78, 0.98, v) * 0.55 + smoothstep(0.26, 0.50, v) * (1.0 - step(0.53, v)) * 0.24 + k * 0.44 + (1.0 - rise) * 0.35 + 0.05;
    vec2 warp = vec2(thread - 0.5, fine - 0.5) * 0.7; float big = walls(vec2(q.x * 0.80, q.y * mix(0.24, 0.55, k)) + warp, age * 1.6), small = walls(vec2(q.x * 2.3, q.y * mix(0.80, 1.7, k)) + warp * 1.4, age * 2.3);
    much *= 0.72 + 0.56 * fx_noise3(vec3(q.x * 0.6, q.y * 0.22, 50.0)); float cover = max(smoothstep(much * 1.15, much * 1.15 - 0.20, big), smoothstep(much * 1.05 - 0.10, much * 1.05 - 0.34, small) * 0.92); cover *= smoothstep(0.03, 0.16, much);
    float hold = clamp(0.14 + 0.62 * bright + (0.35 - small) * 0.42 * (0.5 + k) + (fine - 0.5) * 0.35 + (grain - 0.5) * 0.30, 0.0, 1.1);
    if (kind == 1) { cover = 1.0; float open_ = smoothstep(0.10, 0.62, puff); hold = open_ * (0.50 + 0.55 * bright) + 0.12 + (grain - 0.5) * 0.18; float rim = dot(n, view); if (rim < 0.42 && fx_noise3(vec3(wpos.xz * 5.5, wpos.y * 5.5 - age * 6.0)) > 0.30 + rim * 1.5) discard; if (puff < 0.16 + 0.12 * grain) discard; }
    // Its shadows are full of water, not grey.
    vec3 white = mix(vec3(0.16, 0.50, 0.58), vec3(0.97, 1.0, 1.0), smoothstep(0.10, 0.92, hold)) * (0.62 + 0.24 * min(light, vec3(1.2)));
    ALBEDO = mix(water, white, cover); if (gone > 0.0 && fx_noise3(vec3(lie.x * 2.4, run * 0.7, 40.0)) * 0.75 + grain * 0.25 < gone * 1.02) discard; if (rise < 0.02) discard;
}
