// The flash at the heart of a hit: a hot star, uneven rays and a long thin lens streak.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, depth_test_disabled, fog_disabled, shadows_disabled;
#include "res://shaders/vfx/fx_common.gdshaderinc"
uniform vec4 hot : source_color = vec4(1.0);
uniform vec4 mid : source_color = vec4(1.0, 0.7, 0.3, 1.0);
uniform vec4 cool : source_color = vec4(0.4, 0.1, 0.0, 1.0);
uniform float energy = 2.5;
uniform float progress = 0.0;
uniform float streak = 1.0;
uniform float rays = 1.0;
uniform float seed = 0.0;
void vertex() { vec3 c = MODEL_MATRIX[3].xyz; float s = length(MODEL_MATRIX[0].xyz); POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(c + (INV_VIEW_MATRIX[0].xyz * VERTEX.x + INV_VIEW_MATRIX[1].xyz * VERTEX.y) * s * 2.0, 1.0); }
void fragment() {
    vec2 c = UV * 2.0 - 1.0; float r = length(c), a = atan(c.y, c.x); float edge = smoothstep(1.0, 0.55, r); float p = progress; float life = smoothstep(0.0, 0.06, p) * pow(1.0 - p, 2.6);
    float n = fxn(vec2(a * 3.8 + seed * 20.0, seed * 7.0)) * fxn(vec2(a * 9.0 - seed * 11.0, 3.0)); float spokes = pow(n * 2.2, 3.0) * smoothstep(1.0, 0.0, r / (0.35 + 0.65 * smoothstep(0.0, 0.5, p))) * rays;
    float core = exp(-r * r * mix(26.0, 60.0, p)); float halo = exp(-r * 5.5) * 0.35; float lens = exp(-abs(c.y) * 60.0) * exp(-abs(c.x) * 2.6) * streak + exp(-abs(c.x) * 90.0) * exp(-abs(c.y) * 6.0) * 0.5 * streak;
    ALBEDO = (hot.rgb * (core * 1.15 + lens * 0.8) + mid.rgb * (halo + spokes * 1.1 + lens * 0.6) + cool.rgb * exp(-r * 3.0) * 0.3) * edge * life * energy;
}
