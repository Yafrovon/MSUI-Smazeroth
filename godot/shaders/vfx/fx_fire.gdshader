// Fire particle: one sprite burns, tears apart and (with soot) leaves smoke. INSTANCE_CUSTOM.x varies the
// shape per particle and .y is its age.
shader_type spatial;
render_mode unshaded, blend_premul_alpha, cull_disabled, depth_draw_never, fog_disabled, shadows_disabled;
#include "res://shaders/vfx/fx_fire.gdshaderinc"
uniform vec3 stream = vec3(0.0); // world direction the flame is blown toward; zero = straight up
varying float rnd;
varying float age;
void vertex() {
    rnd = INSTANCE_CUSTOM.x; age = clamp(INSTANCE_CUSTOM.y, 0.0, 1.0);
    MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0], INV_VIEW_MATRIX[1], INV_VIEW_MATRIX[2], MODEL_MATRIX[3]);
    float size = length(MODEL_MATRIX[0].xyz); float tall = 1.3;
    vec2 up = vec2(0.0, 1.0);
    vec2 blown = (VIEW_MATRIX * vec4(stream, 0.0)).xy;
    if (length(blown) > 0.2) { up = normalize(blown); tall = 1.7; }
    MODELVIEW_MATRIX = MODELVIEW_MATRIX * mat4(vec4(up.y * size, -up.x * size, 0, 0), vec4(up * size * tall, 0, 0), vec4(0, 0, size, 0), vec4(0, 0, 0, 1));
    MODELVIEW_MATRIX[3].xyz = off_floor(MODELVIEW_MATRIX[3].xyz, size);
}
void fragment() {
    vec3 f = fire_puff(UV, rnd, age, TIME + rnd * 3.0);
    ALPHA = fire_cover(f);
    ALBEDO = fire_light(f) + vec3(0.045, 0.036, 0.032) * f.z * soot;
}
