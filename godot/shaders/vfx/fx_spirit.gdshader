// Conjured weapons and shields: a see-through body of light with glowing edges and slow veins, so they read as
// magic and never as an opaque toy. Depth is written, so the pieces of one weapon still hide each other.
shader_type spatial;
render_mode unshaded, blend_premul_alpha, cull_back, depth_draw_always, fog_disabled, shadows_disabled;
#include "res://shaders/vfx/fx_common.gdshaderinc"
global uniform vec3 wow_sun;
uniform vec4 base : source_color = vec4(0.5, 0.45, 0.35, 1.0);
uniform vec4 glow : source_color = vec4(1.0, 0.85, 0.5, 1.0);
uniform float glow_energy = 1.5;
uniform float progress = 0.5; // parts that are not driven stay fully formed
uniform float seed = 0.0;
varying vec3 wpos;
varying vec3 wnormal;
varying vec3 lpos;
void vertex() {
    wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wnormal = normalize(MODEL_NORMAL_MATRIX * NORMAL);
    lpos = VERTEX * vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz));
}
void fragment() {
    vec3 n = normalize(wnormal);
    float f = pow(1.0 - abs(dot(n, normalize(CAMERA_POSITION_WORLD - wpos))), 1.8);
    float lit = 0.5 + 0.5 * dot(n, wow_sun);
    vec2 q = vec2(lpos.x + lpos.z * 0.7, lpos.y + lpos.z * 0.35) * 2.4 + seed;
    float flow = fbm(q + vec2(TIME * 0.12, -TIME * 0.5));
    float vein = pow(clamp(1.0 - abs(flow - 0.47) * 9.0, 0.0, 1.0), 2.0);
    // It condenses out of the air and burns away in patches with a bright edge.
    float gone = smoothstep(0.7, 1.0, progress);
    float life = smoothstep(gone - 0.12, gone + 0.03, fbm(q * 2.3 + 9.0) * 1.15) * smoothstep(0.0, 0.07, progress) * (1.0 - smoothstep(0.93, 1.0, progress));
    float cover = (0.5 + 0.3 * f) * life;
    ALPHA = cover;
    ALBEDO = base.rgb * mix(0.3, 1.0, lit) * cover + glow.rgb * glow_energy * ((f * 0.62 + vein * 0.3 + 0.05) * life + life * (1.0 - life) * 1.6);
}
