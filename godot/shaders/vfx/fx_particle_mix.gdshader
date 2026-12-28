// Alpha-blended particle sprite: smoke, dust, dense flame bodies and debris clouds.
// Additive light alone sums to white; blended bodies keep fire orange and give
// explosions depth against the ground (the D3/PoE look: bright core, dark smoky edge).
shader_type spatial;
render_mode unshaded, blend_mix, cull_disabled, depth_draw_never, fog_disabled, shadows_disabled;
#include "res://shaders/vfx/fx_common.gdshaderinc"
uniform int shape = 2;     // 0 soft dot, 2 billow, 3 chunk
uniform float energy = 1.0;
uniform float softness = 1.0;
varying float rnd;
varying float age;
void vertex() {
    rnd = INSTANCE_CUSTOM.x; age = clamp(INSTANCE_CUSTOM.y, 0.0, 1.0);
    MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0], INV_VIEW_MATRIX[1], INV_VIEW_MATRIX[2], MODEL_MATRIX[3]);
    MODELVIEW_MATRIX = MODELVIEW_MATRIX * mat4(vec4(length(MODEL_MATRIX[0].xyz), 0, 0, 0), vec4(0, length(MODEL_MATRIX[1].xyz), 0, 0), vec4(0, 0, length(MODEL_MATRIX[2].xyz), 0), vec4(0, 0, 0, 1));
    if (shape != 3) MODELVIEW_MATRIX[3].xyz = off_floor(MODELVIEW_MATRIX[3].xyz, length(MODEL_MATRIX[0].xyz));
}
void fragment() {
    vec2 c = UV * 2.0 - 1.0;
    vec2 e = vapour_turn(c, rnd) * vec2(1.0, 0.85) + vapour_drift(c, rnd, TIME * 0.6);
    vec2 at = e * 2.2 + rnd * 17.0;
    float n = fbm(at);
    float a;
    if (shape == 3) a = step(length(c) + n * 0.4, 0.75);
    else if (shape == 0) a = pow(clamp(1.0 - length(c), 0.0, 1.0), 1.5);
    else { // billow: curls at the rim, then breaks into holes as it ages
        float body = clamp(1.0 - length(e), 0.0, 1.0) * (1.0 - smoothstep(0.6, 1.0, length(c)));
        a = smoothstep(0.0, 0.4 + 0.35 * softness, body * smoothstep(0.1 + 0.3 * age, 0.72, n) * 1.35);
    }
    // Lit from above: compare the density a step toward the light, so the puff has lobes and hollows.
    float relief = shape == 2 ? (n - fbm(at + vec2(-0.25, -0.5))) * 1.5 : 0.0;
    float shade = clamp(mix(0.62, 1.12, clamp(0.5 - c.y * 0.5, 0.0, 1.0)) + relief, 0.35, 1.5);
    ALBEDO = COLOR.rgb * shade * energy;
    ALPHA = clamp(a * COLOR.a, 0.0, 1.0);
}
