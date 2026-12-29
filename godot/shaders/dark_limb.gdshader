// A limb with a body: a tentacle, a finger, a forearm, a taut string. The mesh is a plain tube; where it runs, how thick it is and which side is its belly comes as thirteen places along it.
shader_type spatial;
render_mode unshaded, cull_back, fog_disabled, shadows_disabled, depth_draw_opaque;
#include "res://shaders/fx_light.gdshaderinc"
global uniform vec3 wow_ambient;
global uniform vec3 wow_diffuse;
global uniform vec3 wow_sun;
const int N = 13;
uniform vec3 pts[13];
uniform vec3 belly[13];
uniform vec2 size[13];
uniform int kind = 0;       // 0 tentacle with suckers, 1 hand of shadow, 2 string of light
uniform vec3 hot = vec3(1.0);
uniform vec3 mid = vec3(0.6, 0.2, 1.0);
uniform vec3 cool = vec3(0.2, 0.0, 0.5);
uniform float energy = 1.0;
uniform float nail = 0.0;   // a finger ends in a claw
uniform float age = 0.0;
uniform float gone = 0.0;   // 0 whole, 1 dissolved
uniform float fray = 9.0;   // from here on it comes apart towards its end
uniform float ground = -999.0;
uniform vec3 hide = vec3(-1.0); // a skin of another colour: bark, scales. Such a limb has no suckers
uniform float long_ = 3.0;  // yards from one end to the other
varying vec3 wpos;
varying vec3 wnormal;
varying vec2 lie;           // around it from the belly, -1 to 1; along it, 0 to 1
varying float wide;
int clampi(int i) { return clamp(i, 0, N - 1); }
vec3 place(float t) {
    float x = clamp(t, 0.0, 1.0) * float(N - 1); int i = min(int(floor(x)), N - 2); float f = x - float(i);
    vec3 a = pts[clampi(i - 1)], b = pts[i], c = pts[i + 1], d = pts[clampi(i + 2)];
    return 0.5 * (2.0 * b + (c - a) * f + (2.0 * a - 5.0 * b + 4.0 * c - d) * f * f + (3.0 * b - a - 3.0 * c + d) * f * f * f);
}
void vertex() {
    float t = VERTEX.y, x = clamp(t, 0.0, 1.0) * float(N - 1); int i = min(int(floor(x)), N - 2); float f = x - float(i);
    vec3 c = place(t), way = place(t + 0.012) - place(t - 0.012); way = length(way) < 1e-5 ? vec3(0.0, 1.0, 0.0) : normalize(way);
    vec3 b = mix(belly[i], belly[i + 1], f); b -= way * dot(way, b); if (length(b) < 1e-4) b = cross(way, vec3(0.31, 0.2, 0.93)); b = normalize(b); vec3 side = cross(b, way);
    vec2 s = mix(size[i], size[i + 1], f); if (kind == 0) s *= 1.0 + 0.05 * sin(t * long_ * 26.0);
    vec3 off = b * VERTEX.x * s.y + side * VERTEX.z * s.x;
    vec3 n = b * VERTEX.x * s.x + side * VERTEX.z * s.y; if (length(n) < 1e-6) n = way;
    VERTEX = c + off; wpos = VERTEX; wnormal = normalize(n); NORMAL = wnormal; lie = vec2(UV.x, t); wide = max(s.x, s.y);
}
void fragment() {
    vec3 n = normalize(wnormal + vec3(0.0, 1e-6, 0.0)), view = normalize(CAMERA_POSITION_WORLD - wpos); float t = lie.y, round_ = abs(lie.x), along = t * long_;
    if (kind == 2) { float x = clamp(dot(n, view), 0.0, 1.0); ALBEDO = mix(mid * 0.7, hot, x * x * 0.75) * energy * (0.8 + 0.5 * pow(0.5 + 0.5 * cos((along * 0.45 - age * 2.4) * 6.2832), 8.0)); if (gone > 0.0 && fx_noise3(wpos * 14.0) < gone) discard; }
    else {
        float grain = fx_noise3(vec3(lie.x * 6.0, along * 9.0, 1.7)), fine = fx_noise3(vec3(lie.x * 22.0, along * 24.0, 5.1));
        // Folds and pores tilt the surface a little, so that the light breaks on it.
        vec3 bent = vec3(fx_noise3(vec3(along * 13.0, lie.x * 9.0, 2.0)), fx_noise3(vec3(along * 13.0, lie.x * 9.0, 8.0)), fx_noise3(vec3(along * 13.0, lie.x * 9.0, 14.0))) - 0.5; n = normalize(n + bent * 0.42);
        vec3 light = wow_diffuse * max(dot(n, wow_sun), 0.0) + wow_ambient * mix(0.45, 1.0, n.y * 0.5 + 0.5) + min(fx_lighting(wpos, n) * 0.55, vec3(0.8)); light = min(light, vec3(1.5));
        float blot = smoothstep(0.42, 0.62, fx_noise3(vec3(lie.x * 3.0, along * 3.2, 21.0))); vec3 skin = mix(vec3(0.050, 0.014, 0.080), vec3(0.135, 0.045, 0.20), grain) * (0.55 + 0.9 * fine); skin = mix(skin, vec3(0.16, 0.03, 0.15) * (0.6 + 0.8 * fine), blot * 0.7); float shine = 0.0; vec3 lit = vec3(0.0);
        if (kind == 0 && hide.r >= 0.0) {
            // Bark or scales: long furrows, or rows that lie over each other, and a pale belly.
            float under = smoothstep(0.50, 0.25, round_), furrow = fx_noise3(vec3(lie.x * 15.0, along * 1.6, 3.0)); vec2 q = vec2(lie.x * 9.0, along / max(wide, .04) * 1.3); q.x += mod(floor(q.y), 2.0) * .5; float plate = length(fract(q) - vec2(.5, .15)); skin = hide * mix(.35 + 1.3 * furrow, .45 + .95 * smoothstep(.75, .25, plate), step(hide.r, hide.g)) * (.7 + .6 * fine); skin = mix(skin, hide * 1.7 + .06, under * .6 * step(hide.r, hide.g)); lit += mix(mid, hot, .3) * smoothstep(.72, .92, furrow) * .5;
        } else if (kind == 0) {
            float under = smoothstep(0.52, 0.30, round_); skin = mix(skin, mix(vec3(0.20, 0.07, 0.20), vec3(0.32, 0.13, 0.28), fine), under);
            // Two rows of suckers, each a raised ring with light in its throat.
            float step_ = max(wide * 0.95, 0.05), a = along / step_ + (lie.x > 0.0 ? 0.5 : 0.0); vec2 q = vec2((round_ - 0.17) * 3.1416 * wide, (fract(a) - 0.5) * step_) / (step_ * 0.42); float r = length(q);
            float ring = smoothstep(0.28, 0.0, abs(r - 0.74)), throat = smoothstep(0.55, 0.25, r); skin = mix(skin, vec3(0.60, 0.34, 0.52), ring * 0.85); skin *= 1.0 - throat * 0.6; lit += mix(mid, hot, 0.35) * throat * 1.15; shine += ring * 0.4;
            // A vein on its back through which something runs towards the tip.
            float vein = smoothstep(0.10, 0.0, abs(round_ - 0.80 - 0.05 * (grain - 0.5))); lit += mid * vein * (0.25 + 1.5 * pow(0.5 + 0.5 * cos((along * 0.42 - age * 1.7) * 6.2832), 5.0));
        } else {
            float seam = pow(clamp(1.0 - abs(fx_noise3(vec3(lie.x * 5.5, along * 1.1, 3.3)) - 0.5) * 17.0, 0.0, 1.0), 2.0) * smoothstep(0.40, 0.62, fx_noise3(vec3(lie.x * 2.0, along * 1.3, 7.7))); lit += mix(mid, hot, seam * 0.5) * seam * (0.95 + 0.45 * sin(age * 5.0 + along * 2.0));
            float bone = smoothstep(0.62, 0.95, round_); skin = mix(skin, vec3(0.21, 0.11, 0.30), bone * 0.6); float sinew = fx_noise3(vec3(lie.x * 13.0, along * 0.9, 31.0)); skin *= 0.45 + 1.1 * smoothstep(0.25, 0.75, sinew); float horn = nail * smoothstep(0.77, 0.81, t); skin = mix(skin, vec3(0.42, 0.38, 0.46) * (0.6 + 0.6 * sinew), horn); lit *= 1.0 - horn; shine += horn * 0.6;
        }
        float wet = pow(max(dot(reflect(-wow_sun, n), view), 0.0), 22.0) + 0.6 * pow(max(dot(reflect(vec3(0.0, -1.0, 0.0), n), view), 0.0), 14.0); float rim = pow(1.0 - clamp(dot(n, view), 0.0, 1.0), 3.0);
        vec3 col = skin * light * 1.75 + vec3(0.72, 0.62, 0.90) * wet * (0.34 + shine) + mid * rim * 0.62 * energy + lit * energy;
        col *= mix(0.30, 1.0, smoothstep(ground, ground + 0.55, wpos.y)); ALBEDO = col;
        float lost = max(gone, fray < 1.0 ? smoothstep(fray, 0.95, t) * 0.80 : 0.0);
        if (lost > 0.0) { float g = fx_noise3(wpos * 5.0) * 0.7 + fx_noise3(wpos * 13.0) * 0.3; if (g < lost) discard; ALBEDO += mix(mid, hot, 0.4) * smoothstep(0.10, 0.0, g - lost) * (gone > 0.0 ? 2.2 : 0.9); }
    }
}
