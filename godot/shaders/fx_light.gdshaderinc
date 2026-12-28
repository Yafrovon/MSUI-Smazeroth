// Transient spell lighting for the unshaded vanilla world/character shaders.
// FxLights (scripts/Vfx/FxLights.cs) writes up to eight point lights per frame:
// fx_lN = (world position xyz, radius), fx_cN = (linear rgb, intensity). Godot's own
// lights cannot reach these unshaded materials, so impacts light the ground here.
global uniform vec4 fx_l0; global uniform vec4 fx_c0;
global uniform vec4 fx_l1; global uniform vec4 fx_c1;
global uniform vec4 fx_l2; global uniform vec4 fx_c2;
global uniform vec4 fx_l3; global uniform vec4 fx_c3;
global uniform vec4 fx_l4; global uniform vec4 fx_c4;
global uniform vec4 fx_l5; global uniform vec4 fx_c5;
global uniform vec4 fx_l6; global uniform vec4 fx_c6;
global uniform vec4 fx_l7; global uniform vec4 fx_c7;

vec3 fx_point(vec4 l, vec4 c, vec3 p, vec3 n) {
    if (c.a <= 0.0 || l.w <= 0.0) return vec3(0.0);
    vec3 d = l.xyz - p;
    float dist = length(d);
    float att = clamp(1.0 - dist / l.w, 0.0, 1.0);
    att *= att;
    float facing = max(dot(n, d / max(dist, 0.001)), 0.0) * 0.75 + 0.25;
    return c.rgb * c.a * att * facing;
}
vec3 fx_lighting(vec3 p, vec3 n) {
    return fx_point(fx_l0, fx_c0, p, n) + fx_point(fx_l1, fx_c1, p, n) + fx_point(fx_l2, fx_c2, p, n) + fx_point(fx_l3, fx_c3, p, n)
         + fx_point(fx_l4, fx_c4, p, n) + fx_point(fx_l5, fx_c5, p, n) + fx_point(fx_l6, fx_c6, p, n) + fx_point(fx_l7, fx_c7, p, n);
}
float fx_hash3(vec3 p) { p = fract(p * 0.3183099 + 0.1); p *= 17.0; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float fx_noise3(vec3 x) {
    vec3 i = floor(x); vec3 f = fract(x); f = f * f * (3.0 - 2.0 * f);
    return mix(mix(mix(fx_hash3(i), fx_hash3(i + vec3(1,0,0)), f.x), mix(fx_hash3(i + vec3(0,1,0)), fx_hash3(i + vec3(1,1,0)), f.x), f.y),
               mix(mix(fx_hash3(i + vec3(0,0,1)), fx_hash3(i + vec3(1,0,1)), f.x), mix(fx_hash3(i + vec3(0,1,1)), fx_hash3(i + vec3(1,1,1)), f.x), f.y), f.z);
}
