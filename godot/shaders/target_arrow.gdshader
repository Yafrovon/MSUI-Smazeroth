shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, depth_test_disabled, cull_disabled, shadows_disabled, fog_disabled;
// The arrow over a chosen target: a soft-edged chevron with a light running down it. The dark rim keeps it readable on bright ground.
uniform vec3 tone : source_color = vec3(1.0, 0.3, 0.1);
uniform vec3 pale : source_color = vec3(1.0, 0.9, 0.7);
uniform float power = 0.0;
void vertex() {
    mat4 m = VIEW_MATRIX * MODEL_MATRIX; float s = length(MODEL_MATRIX[0].xyz);
    MODELVIEW_MATRIX = mat4(vec4(s, 0.0, 0.0, 0.0), vec4(0.0, s, 0.0, 0.0), vec4(0.0, 0.0, s, 0.0), m[3]);
}
float box(vec2 p, vec2 a, vec2 b, float w) { vec2 d = b - a; float k = clamp(dot(p - a, d) / dot(d, d), 0.0, 1.0); return length(p - a - d * k) - w; }
void fragment() {
    vec2 p = vec2((UV.x - 0.5) * 2.0, (0.5 - UV.y) * 2.0); p.x = abs(p.x);
    float big = box(p, vec2(0.0, -0.52), vec2(0.50, 0.04), 0.115 * (1.0 - 0.45 * p.x)), small = box(p, vec2(0.0, 0.02), vec2(0.34, 0.40), 0.075 * (1.0 - 0.5 * p.x));
    float d = min(big, small), px = max(fwidth(d), 0.004), ink = smoothstep(px, -px, d), rim = smoothstep(0.075 + px, 0.075 - px, d), glow = exp(-max(d, 0.0) * 9.0);
    float run = exp(-pow((p.y + 0.62 - 1.5 * fract(-TIME * 0.7)) * 3.2, 2.0)), body = 0.75 + 0.45 * smoothstep(-0.7, 0.5, p.y);
    vec3 c = mix(tone, pale, clamp(0.30 + 0.75 * run, 0.0, 1.0)) * body * ink + tone * glow * 0.35;
    ALBEDO = c * power; ALPHA = clamp(max(rim * 0.8, glow * 0.25), 0.0, 0.95) * power;
}
