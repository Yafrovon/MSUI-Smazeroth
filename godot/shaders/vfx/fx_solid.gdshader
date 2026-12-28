// Opaque/alpha-blended spell geometry: ice spikes, rock shards, debris, smoke, scorch.
// Lit by the vanilla world globals so solids sit in the scene instead of glowing.
shader_type spatial;
render_mode unshaded, cull_back, fog_disabled, shadows_disabled, depth_draw_opaque;
#include "res://shaders/vfx/fx_common.gdshaderinc"
#include "res://shaders/fx_light.gdshaderinc"
global uniform vec3 wow_ambient;
global uniform vec3 wow_diffuse;
global uniform vec3 wow_sun;
uniform int kind = 0;          // 0 rock, 1 ice, 2 scorch decal (blend), 3 smoke puff (blend), 4 metal/holy
uniform vec4 base : source_color = vec4(0.35, 0.3, 0.27, 1.0);
uniform vec4 glow : source_color = vec4(1.0, 0.45, 0.1, 1.0);
uniform float glow_energy = 0.0;
uniform float progress = 0.0;
uniform float alpha = 1.0;
uniform float seed = 0.0;
varying vec3 wpos;
varying vec3 wnormal;
varying vec3 lpos;
void vertex() { lpos = VERTEX * vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz)); wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wnormal = normalize(MODEL_NORMAL_MATRIX * NORMAL); }
void fragment() {
    vec3 n = normalize(wnormal);
    vec3 view = normalize(CAMERA_POSITION_WORLD - wpos);
    if (kind < 2) { // stone and ice break into flat faces
        n = normalize(cross(dFdx(wpos), dFdy(wpos)) + vec3(0.0, 1e-9, 0.0)); if (dot(n, view) < 0.0) n = -n;
    }
    vec3 light = wow_diffuse * max(dot(n, wow_sun), 0.0) + wow_ambient * mix(0.62, 1.0, n.y * 0.5 + 0.5);
    light += fx_lighting(wpos, n);
    // The surface pattern belongs to the object, so it does not swim while a stone tumbles.
    vec2 q = vec2(lpos.x + lpos.z * 0.8, lpos.y + lpos.z * 0.45);
    float grain = fbm(q * 1.6 + seed);
    // These bodies are only some thirty pixels across in play: tell their faces apart by direction, not by texture.
    float plane = mix(0.42, 1.2, smoothstep(0.1, 0.95, dot(n, wow_sun) * 0.5 + 0.5)) * (1.0 + 0.32 * dot(n, normalize(cross(vec3(0.0, 1.0, 0.0), view) + vec3(0.0001))));
    vec3 col = base.rgb * mix(0.7, 1.15, grain) * light;
    float f = pow(1.0 - abs(dot(n, view)), 3.0);
    if (kind == 1) { // ice: dark clear heart, bright planes, a few trapped fractures and a hard glint
        float crack = pow(clamp(1.0 - abs(fbm(q * 2.0 + seed * 3.0) - 0.47) * 8.0, 0.0, 1.0), 2.0);
        float glint = pow(max(dot(reflect(-wow_sun, n), view), 0.0), 18.0);
        col = base.rgb * mix(light, vec3(1.0), 0.45) * plane * mix(0.75, 1.1, grain) * vec3(0.62, 0.86, 1.0) + glow.rgb * glow_energy * (f * 0.4 + crack * 0.1) + vec3(glint * 0.7);
    } else { // stone: coarse and fine grain, pale worn tops, and heat only in the seams of charged rock
        float fine = fbm(q * 4.5 + seed * 7.0);
        float seam = pow(clamp(1.0 - abs(grain - 0.5) * 24.0, 0.0, 1.0), 2.0) * min(1.0, glow_energy);
        col = base.rgb * light * plane * mix(0.62, 1.4, fine) * 1.55;
        col = mix(col, base.rgb * light * 1.7, smoothstep(0.5, 0.95, n.y) * 0.5);
        col = col * (1.0 - seam * 0.5) + glow.rgb * glow_energy * seam * 0.7;
    }
    ALBEDO = col;
    float fade = 1.0 - smoothstep(0.75, 1.0, progress);
    if (kind >= 2) {
        vec2 c = UV * 2.0 - 1.0; float r = length(c);
        float blot = smoothstep(1.0, 0.35, r + fbm(c * 3.0 + seed) * 0.5);
        ALPHA = blot * alpha * fade * (kind == 3 ? 0.55 : 0.8);
        ALBEDO = kind == 2 ? base.rgb * 0.35 + glow.rgb * glow_energy * smoothstep(0.75, 1.0, blot) * (1.0 - progress) : base.rgb * light;
    } else if (fade < 0.999) {
        if (fxh(FRAGCOORD.xy + seed) > fade) discard;
    }
}
