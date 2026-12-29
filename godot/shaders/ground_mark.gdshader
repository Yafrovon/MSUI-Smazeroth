shader_type spatial;
// A mark on whatever ground lies under it, found through the depth of the picture. It follows stairs, slopes and broken floors.
// kind 4: a fan along +z that fills up. 5: cracks in broken ground that glow and cool down, inside a fan along +z.
// kind 6: a ring of light under the hero, for fights in which they are small in the picture.
// kind 0: shadow under somebody. 1: a round warning that fills up. 2: a lane along +z that fills up. 3: burning ground.
render_mode unshaded, blend_mix, depth_draw_never, depth_test_disabled, cull_front, fog_disabled, shadows_disabled;
uniform sampler2D depth_map : hint_depth_texture, repeat_disable, filter_nearest;
uniform int kind = 0;
uniform vec4 colour : source_color = vec4(0.0, 0.0, 0.0, 0.5);
uniform float full = 0.0;
uniform float power = 1.0;
uniform vec3 size = vec3(1.0);
uniform float arc = 0.5;
float hash(vec2 v) { vec3 q = fract(vec3(v.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
void fragment() {
    float d = texture(depth_map, SCREEN_UV).r; vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, d, 1.0); vec3 seen = (INV_VIEW_MATRIX * vec4(v.xyz / v.w, 1.0)).xyz; vec3 p = (inverse(MODEL_MATRIX) * vec4(seen, 1.0)).xyz * 2.0;
    if (any(greaterThan(abs(p), vec3(1.0)))) discard;
    vec3 n = normalize(cross(dFdy(seen), dFdx(seen)) + vec3(0.0, 1e-9, 0.0)); float level = kind == 0 ? 1.0 : smoothstep(0.35, 0.6, abs(n.y)); float r = length(p.xz); float a = 0.0; vec3 c = colour.rgb;
    if (kind == 0) a = smoothstep(1.0, 0.15, r) * (1.0 - smoothstep(0.2, 1.0, abs(p.y)));
    else if (kind == 1) { float rim = smoothstep(1.0, 0.985, r) * smoothstep(1.0 - 0.16 / size.x, 1.0 - 0.05 / size.x, r); float inner = step(r, full) * (0.26 + 0.22 * smoothstep(full - 0.12, full, r)); a = max(rim, step(r, 1.0) * max(inner, 0.10)); c = mix(c, vec3(1.0, 0.9, 0.75), rim * 0.35); }
    else if (kind == 2) { float along = p.z * 0.5 + 0.5; float side = smoothstep(1.0, 0.97, abs(p.x)) * smoothstep(0.86, 0.94, abs(p.x)); a = max(side * 0.9, step(along, full) * 0.30 + 0.10); float arrow = smoothstep(0.42, 0.5, abs(fract(along * size.z * 0.35 - abs(p.x) * 0.35) - 0.5)); a = max(a, arrow * 0.35 * step(along, full)); }
    else if (kind == 4) { float turn = abs(atan(p.x, p.z)); float inside = step(turn, arc) * step(r, 1.0); float rim = inside * max(smoothstep(0.975, 0.99, r), smoothstep(arc - 0.035 / max(r, 0.05), arc - 0.012 / max(r, 0.05), turn)); a = max(rim, inside * (0.12 + 0.30 * step(r, full))); }
    else if (kind == 5) {
        float turn = atan(p.x, p.z), inside = smoothstep(arc + 0.12, arc - 0.05, abs(turn)), grown = smoothstep(0.0, 0.16, full), heat = pow(1.0 - full, 3.2), seed = colour.a * 91.7; float line = 0.0, core = 0.0;
        for (int i = 0; i < 2; i++) { float many = (i == 0 ? 11.0 : 23.0) * (arc < 3.0 ? 2.0 : 1.0), k = turn / 6.28318 * many + float(i) * 3.7, id = floor(k), l = (0.62 + 0.38 * hash(vec2(id, seed + float(i) * 9.0))) * (i == 0 ? 1.0 : 0.72) * grown; float bend = (noise(vec2(id * 7.3 + seed, r * 7.0)) - 0.5) * 0.62 * smoothstep(0.05, 0.5, r) + (noise(vec2(id * 3.1, r * 21.0 + seed)) - 0.5) * 0.30; float far = abs(fract(k) - 0.5 + bend) * max(r, 0.02) * 6.28318 / many * size.x; float w = mix(i == 0 ? 0.15 : 0.07, 0.012, clamp(r / max(l, 0.01), 0.0, 1.0)); float on = step(r, l) * (i == 0 ? 1.0 : smoothstep(0.22, 0.34, r)); line = max(line, smoothstep(w * 2.8, w * 1.1, far) * on); core = max(core, smoothstep(w * 0.8, 0.0, far) * on); }
        float bruise = smoothstep(0.75, 0.0, r) * 0.42; a = max(line, bruise) * inside * smoothstep(1.0, 0.72, full); c = mix(vec3(0.035, 0.022, 0.018), mix(colour.rgb, vec3(1.0, 0.93, 0.8), core * core * 0.5) * 1.5, max(core, line * 0.18) * heat);
    }
    else if (kind == 6) { float line = smoothstep(0.80, 0.86, r) * smoothstep(0.96, 0.90, r), glow = smoothstep(1.0, 0.1, r) * 0.22; a = max(line, glow); c = mix(c, vec3(1.0), line * 0.35); }
    else { float f = noise(p.xz * size.xz * 1.1 + vec2(20.0, 20.0 + mod(TIME, 60.0) * 0.8)) * 0.6 + noise(p.xz * size.xz * 2.7 + vec2(90.0 - mod(TIME, 60.0) * 1.1, 40.0)) * 0.4; a = smoothstep(1.0, 0.75, r) * smoothstep(0.38, 0.78, f) * 0.55 + smoothstep(1.0, 0.6, r) * 0.10 + smoothstep(1.0, 0.98, r) * smoothstep(0.93, 0.97, r) * 0.4; c = mix(c, vec3(1.0, 0.85, 0.5), smoothstep(0.6, 0.85, f)); }
    ALBEDO = c * (kind == 0 ? 1.0 : 1.25); ALPHA = clamp(a * level * power * (kind == 5 ? 1.0 : colour.a), 0.0, 1.0);
}
