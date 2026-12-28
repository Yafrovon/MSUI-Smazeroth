// Water that runs over the floor and sinks in: it lies on whatever the picture shows there, wet and dark, with lace of foam and a white edge.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, depth_test_disabled, cull_disabled, fog_disabled, shadows_disabled;
#include "res://shaders/fx_light.gdshaderinc"
global uniform vec3 wow_ambient;
global uniform vec3 wow_diffuse;
uniform sampler2D depth_map : hint_depth_texture, repeat_disable, filter_nearest;
uniform float age = 0.0;
uniform float front = 0.0;   // how far it has come and from where, in yards ahead
uniform float back = -4.0;
uniform float wide = 13.0;
uniform float gone = 0.0;
uniform float rush = 1.0;    // how fast the foam on it still runs
varying mat4 to_local;
void vertex() { to_local = inverse(MODEL_MATRIX); }
void fragment() {
    float z = texture(depth_map, SCREEN_UV).r; vec4 e = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); vec3 wpos = (INV_VIEW_MATRIX * vec4(e.xyz / e.w, 1.0)).xyz, p = (to_local * vec4(wpos, 1.0)).xyz + vec3(0.0, 0.0, 8.0); vec3 flat_ = cross(dFdy(wpos), dFdx(wpos)); float up = length(flat_) < 1e-9 ? 0.0 : abs(normalize(flat_).y); if (abs(p.y) > 1.1 || up < 0.75) discard;
    float s = p.x / (wide * 0.5), ragged = (fx_noise3(vec3(p.x * 0.7, 2.0, age * 0.5)) - 0.5) * 2.6 + (fx_noise3(vec3(p.x * 2.4, 7.0, age)) - 0.5) * 0.9, lead = front + ragged - s * s * 2.2 - p.z, tail = p.z - back - ragged * 0.6, across = (1.0 - abs(s)) * wide * 0.5 + (fx_noise3(vec3(p.z * 0.8, 5.0, age * 0.4)) - 0.5) * 2.2, inside = min(min(lead, tail), across); if (inside < 0.0) discard;
    vec2 q = vec2(p.x, p.z - age * 3.2 * rush); float a = abs(fx_noise3(vec3(q * 0.75, age * 0.35)) - 0.5) * 2.0, b = abs(fx_noise3(vec3(q * 1.9 + 5.0, age * 0.5)) - 0.5) * 2.0, fine = fx_noise3(vec3(q * 7.0, age)); float lace = 1.0 - smoothstep(0.02, 0.26, min(a, b * 1.1)), rim = smoothstep(0.9, 0.05, inside) * (0.55 + 0.6 * fine);
    float foam = clamp(lace * (0.35 + 0.55 * fine) * (1.0 - gone * 0.6) + rim, 0.0, 1.0); vec3 lit = wow_ambient * 0.8 + wow_diffuse * 0.55; vec3 wet = vec3(0.02, 0.13, 0.17) * (0.7 + lit) + vec3(0.30, 0.42, 0.48) * pow(fx_noise3(vec3(q * 2.6, age * 1.4)), 5.0) * 1.4, white = vec3(0.90, 0.97, 1.0) * min(lit + 0.12, vec3(1.1)) * (0.75 + 0.3 * fine);
    float left = smoothstep(gone * 1.15 - 0.15, gone * 1.15 + 0.02, fx_noise3(vec3(p.xz * 1.3, 30.0))); ALBEDO = mix(wet, white, foam); ALPHA = clamp(mix(0.62, 0.95, foam) * smoothstep(0.0, 0.25, inside) * left, 0.0, 1.0);
}
