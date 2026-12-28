// The ring of flame around a boss fight. It is faint where nobody is and blazes up where the hero comes near. It thins out between the camera and the hero, so it never hides the fight.
// UV.x runs along the ring in yards, UV.y from 0 on the ground to 1 at the top.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, fog_disabled, shadows_disabled;
uniform vec3 hot = vec3(1.0, 0.85, 0.45);
uniform vec3 mid = vec3(1.0, 0.35, 0.05);
uniform vec3 cool = vec3(0.5, 0.05, 0.0);
uniform vec3 hero = vec3(0.0);
uniform float risen = 0.0;  // how far it has come out of the ground
uniform float flare = 0.0;  // somebody touches it
uniform float age = 0.0;
uniform float high = 5.0;
varying vec3 at;
float hash(vec2 v) { vec3 q = fract(vec3(v.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
float fbm(vec2 p) { return noise(p) * 0.52 + noise(p * 2.07 + 7.3) * 0.28 + noise(p * 4.21 + 3.1) * 0.20; }
void vertex() { at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
    float y = clamp(UV.y, 0.0, 1.0) / max(risen, 0.02), x = UV.x; if (y > 1.0) discard; float up = y * high;
    float near = exp(-pow(length(at.xz - hero.xz) * 0.17, 2.0)), strong = 0.48 + 0.85 * near + flare * near * 1.2;
    vec2 q = vec2(x * 0.55, up * 0.62 - age * 1.7); float f = fbm(q + vec2(noise(q * 0.7 + age * 0.3) * 0.8, 0.0)) * 0.68 + fbm(q * 2.6 + 11.0) * 0.32, tall = 0.52 + 0.34 * noise(vec2(x * 0.22 + 3.0, age * 0.35)) + 0.22 * near;
    float body = smoothstep(0.0, 0.42, f - y / max(tall, 0.05) * 0.62) * (1.0 - smoothstep(0.7, 1.0, y)), foot = exp(-up * 2.6), core = smoothstep(0.48, 0.82, f) * exp(-up * 0.75), veil = pow(1.0 - y, 1.5) * 0.16;
    vec3 c = mix(cool, mid, smoothstep(0.05, 0.6, body * (1.25 - y))) * (body + veil) + hot * core * body * 0.65 + mix(mid, hot, 0.45) * foot * 0.55;
    float mine = length(at - CAMERA_POSITION_WORLD), his = length(hero - CAMERA_POSITION_WORLD), front = mix(0.06, 1.0, smoothstep(-2.0, 2.5, mine - his)) * smoothstep(1.5, 6.0, mine);
    ALBEDO = c * strong * front * smoothstep(0.0, 0.15, risen);
}
