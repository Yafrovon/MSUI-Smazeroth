// A hole in the ground that has depth: every look into it is followed down to its wall or to its floor.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, depth_test_disabled, cull_disabled, fog_disabled, shadows_disabled;
#include "res://shaders/fx_light.gdshaderinc"
global uniform vec3 wow_ambient;
global uniform vec3 wow_diffuse;
uniform sampler2D depth_map : hint_depth_texture, repeat_disable, filter_nearest;
uniform vec3 hot = vec3(1.0);
uniform vec3 mid = vec3(0.6, 0.2, 1.0);
uniform vec3 stone = vec3(0.34, 0.25, 0.19);
uniform vec3 up_ = vec3(0.0, 1.0, 0.0);
uniform float age = 0.0;
uniform float open_ = 1.0;
uniform float radius = 1.5;
uniform float depth = 2.6;
varying vec3 mid_at;
void vertex() { mid_at = MODEL_MATRIX[3].xyz; }
float edge(vec2 d) { return radius * open_ * (0.80 + 0.30 * fx_noise3(vec3(d * 2.3, 4.0)) + 0.12 * fx_noise3(vec3(d * 7.0, 9.0))); }
void fragment() {
    // It lies on whatever the picture shows there, however uneven, and never on somebody who stands in it.
    float z = texture(depth_map, SCREEN_UV).r; vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); vec3 wpos = (INV_VIEW_MATRIX * vec4(v.xyz / v.w, 1.0)).xyz; float off = dot(wpos - mid_at, up_); if (abs(off) > 0.16) discard;
    vec2 p = wpos.xz - mid_at.xz; float r = length(p); vec2 d0 = r < 1e-4 ? vec2(1.0, 0.0) : p / r; float e = edge(d0), inside = e - r;
    vec3 look = normalize(wpos - CAMERA_POSITION_WORLD); vec2 g = look.xz; float a = dot(g, g) + 1e-6, b = dot(p, g), c = r * r - e * e, far = (-b + sqrt(max(b * b - a * c, 0.0))) / a, fell = max(-look.y, 0.02) * far * 4.5; // the camera of a fight looks almost along the floor: deeper than true, or nobody would see that it is a hole
    vec3 col; if (fell < depth) { vec2 w = p + g * far; float x = atan(w.y, w.x + 1e-5); float layer = fx_noise3(vec3(x * 5.0, fell * 5.0, 1.0)); col = stone * (0.35 + 0.9 * layer) * (wow_ambient + wow_diffuse * 0.4) * exp(-fell * 2.6) + mid * smoothstep(0.35, 1.0, fell / depth) * 0.8; }
    else { vec2 w = p + g * depth / max(-look.y, 0.02); float s = fx_noise3(vec3(w * 1.7 + vec2(sin(age * 0.9), cos(age * 0.8)) * 0.8, age * 0.9)); col = mix(mid * 0.8, hot * 0.85, smoothstep(0.55, 0.95, s)); }
    float lip = smoothstep(0.16, 0.0, abs(inside)); col = mix(col, stone * 0.12, smoothstep(0.30, 0.0, inside) * 0.8) + mid * lip * 0.25; ALBEDO = col; ALPHA = smoothstep(-0.10, 0.03, inside) * smoothstep(0.16, 0.10, abs(off));
}
