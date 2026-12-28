// Flame shapes shared by fire particles and standing tongues. Fire is drawn by erosion: noise tears the
// silhouette, the hot core cools toward the rim, and the body blocks some of what is behind it so stacked
// flames keep their colour instead of adding up to white. Late in life a sprite can finish as soot.
#include "res://shaders/vfx/fx_common.gdshaderinc"
uniform vec4 hot : source_color = vec4(1.0, 0.93, 0.65, 1.0);
uniform vec4 mid : source_color = vec4(1.0, 0.42, 0.07, 1.0);
uniform vec4 cool : source_color = vec4(0.5, 0.05, 0.01, 1.0);
uniform float energy = 1.5;
uniform float soot = 0.0;   // opacity of the smoke a sprite turns into

// Fire has filaments, not blobs: folding the noise puts thin bright ridges between darker gaps.
float licks(vec2 p) { float a = 0.55, s = 0.0; for (int i = 0; i < 3; i++) { s += a * (1.0 - abs(fxn(p) * 2.0 - 1.0)); p = p * vec2(2.1, 1.75) + 9.7; a *= 0.5; } return s; }
// x = flame density, y = heat, z = smoke coverage
vec3 fire_puff(vec2 uv, float rnd, float age, float t) {
    vec2 p = vec2(uv.x * 2.0 - 1.0, 1.0 - uv.y * 2.0);
    float lean = (fract(rnd * 17.3) - 0.5) * 0.7;
    p.x += lean * (p.y + 0.5) * 0.5;
    vec2 q = p * vec2(1.5, 1.0) + vec2(rnd * 7.31, rnd * 3.17 - t * 1.1);
    vec2 r = p + (vec2(fbm(q), fbm(q + 5.2)) - 0.47) * vec2(0.8, 0.55);
    float n = licks(r * vec2(2.1, 1.15) + vec2(rnd * 11.7, -t * 1.9));
    // Round root, drawn-out crown, and nothing left by the sprite border.
    float crown = smoothstep(-0.35, 0.9, p.y);
    float body = 1.0 - length(vec2(r.x * mix(1.25, 2.6, crown), (r.y + 0.22) * mix(1.5, 0.95, crown)));
    float burn = body * 0.95 + (n - 0.62) * 1.15 - smoothstep(0.62, 1.0, length(p)) * 1.2;
    float gone = mix(-0.12, 0.62, age * age);
    float density = clamp((burn - gone) * 1.15, 0.0, 1.0) * (1.0 - smoothstep(0.6, 1.0, age)) * smoothstep(0.0, 0.08, age);
    float heat = clamp(density * mix(0.95, 0.45, age) - crown * 0.15 + (n - 0.62) * 0.35, 0.0, 1.0);
    float smoke = smoothstep(0.0, 0.75, body + (n - 0.62) * 0.8 - smoothstep(0.6, 1.0, length(p))) * smoothstep(0.3, 0.62, age) * (1.0 - smoothstep(0.62, 1.0, age));
    return vec3(density, heat, smoke);
}
vec3 fire_tongue(vec2 uv, float rnd, float life, float t) {
    vec2 p = vec2(uv.x * 2.0 - 1.0, 1.0 - uv.y);
    float x = p.x + (fbm(vec2(rnd * 3.7, p.y * 1.5 - t * 1.4)) - 0.47) * 1.5 * p.y;
    float n = licks(vec2(x * 1.9 + rnd * 9.1, p.y * 1.7 - t * 2.3));
    float reach = mix(0.35, 1.0, smoothstep(0.0, 0.22, life));      // it climbs before it burns out
    float y = p.y / reach;
    float half_width = mix(0.6, 0.16, smoothstep(0.05, 1.0, y));
    float root = 1.0 - smoothstep(0.02, 0.2, p.y - abs(x) * 0.12);
    float burn = 0.86 - abs(x) / half_width * 0.62 + (n - 0.62) * 1.4 - y * 0.5 - root * 0.9 - smoothstep(0.7, 1.0, max(abs(p.x), p.y)) * 1.5;
    float gone = mix(0.0, 0.8, smoothstep(0.45, 1.0, life));
    float density = clamp((burn - gone) * 1.25, 0.0, 1.0);
    return vec3(density, clamp(density - y * 0.3, 0.0, 1.0), 0.0);
}
// Thin flame is dark red and see-through; only the dense heart turns yellow.
vec3 fire_light(vec3 f) { return ramp3(hot.rgb, mid.rgb, cool.rgb, smoothstep(0.0, 1.0, f.y)) * smoothstep(0.0, 0.55, f.x) * energy * mix(0.55, 1.35, f.y); }
float fire_cover(vec3 f) { return clamp(smoothstep(0.0, 0.7, f.x) * 0.62 + f.z * soot * (1.0 - f.x), 0.0, 0.9); }
