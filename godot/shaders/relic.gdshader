// A weapon, shield or creature of the game as a body of light. Its own texture gives it its outline and its engraving; the colour comes from the spell.
shader_type spatial;
render_mode unshaded, blend_premul_alpha, cull_disabled, depth_draw_always, fog_disabled, shadows_disabled;
global uniform vec3 wow_sun;
global uniform vec3 wow_ambient;
global uniform vec3 wow_diffuse;
#include "res://shaders/fx_light.gdshaderinc"
uniform float flesh = 0.0;     // 1: a beast in its own hide, with only a seam of light around it
uniform sampler2D skin : source_color, hint_default_white, filter_linear_mipmap, repeat_enable;
uniform bool glows = false;   // a card of light in the model: black is nothing
uniform vec3 body = vec3(0.6, 0.8, 1.0);
uniform vec3 edge = vec3(0.3, 0.6, 1.0);
uniform float energy = 1.5;
uniform float solid = 0.55;
uniform float progress = 0.5;
uniform float seed = 0.0;
varying vec3 wpos; varying vec3 wnormal; varying vec3 lpos;
float hash(vec2 v) { vec3 q = fract(vec3(v.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
float fbm(vec2 p) { return noise(p) * 0.55 + noise(p * 2.1 + 5.2) * 0.29 + noise(p * 4.3 + 1.7) * 0.16; }
void vertex() { wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wnormal = normalize(MODEL_NORMAL_MATRIX * NORMAL); lpos = VERTEX * vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz)); }
void fragment() {
    vec4 s = texture(skin, UV); float lum = dot(s.rgb, vec3(0.30, 0.59, 0.11)); float there = glows ? smoothstep(0.03, 0.35, lum) : s.a; if (!glows && s.a < 0.42) discard;
    vec3 n = normalize(wnormal); float f = pow(1.0 - abs(dot(n, normalize(CAMERA_POSITION_WORLD - wpos))), 1.7), lit = 0.62 + 0.38 * dot(n, wow_sun);
    vec2 q = vec2(lpos.x + lpos.z * 0.7, lpos.y + lpos.z * 0.35) * 1.9 + seed; float flow = fbm(q + vec2(TIME * 0.12, -TIME * 0.7)), vein = pow(clamp(1.0 - abs(flow - 0.47) * 8.0, 0.0, 1.0), 2.0), detail = smoothstep(0.05, 0.75, lum);
    float gone = smoothstep(0.68, 1.0, progress), pattern = fbm(q * 2.2 + 9.0) * 1.15, life = smoothstep(gone - 0.13, gone + 0.03, pattern) * smoothstep(0.0, 0.06, progress) * (1.0 - smoothstep(0.94, 1.0, progress)), burn = life * (1.0 - life) * 4.0 * step(0.001, gone);
    float cover = (solid + 0.30 * f) * life * there; ALPHA = glows ? cover * 0.3 : cover;
    ALBEDO = (body * mix(0.18, 1.0, detail) * lit * 0.85) * cover + edge * energy * life * there * (f * 0.60 + vein * 0.22 + pow(detail, 3.0) * 0.38 + 0.04) + mix(edge, vec3(1.0), 0.4) * burn * energy * 0.5;
    if (flesh > 0.0) { vec3 light = wow_diffuse * max(dot(n, wow_sun), 0.0) + wow_ambient * mix(0.6, 1.0, n.y * 0.5 + 0.5) + min(fx_lighting(wpos, n) * 0.5, vec3(0.8)); float whole = life * there; vec3 own = s.rgb * (glows ? vec3(0.45) : light * 1.65) + (glows ? 0.0 : 1.0) * edge * energy * (f * f * 0.55 + vein * 0.05) + mix(edge, vec3(1.0), 0.4) * burn * energy * 0.6; ALBEDO = mix(ALBEDO, own * whole, flesh); ALPHA = mix(ALPHA, glows ? whole * 0.2 : whole, flesh); }
}
