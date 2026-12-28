// The sweep of a heavy weapon: a hard bright rim where the edge passed, torn light trailing behind it.
// It covers a little of what is behind it, so it also reads on a sunny field.
shader_type spatial;
render_mode unshaded, blend_premul_alpha, cull_disabled, depth_draw_never, fog_disabled, shadows_disabled;
#include "res://shaders/vfx/fx_common.gdshaderinc"
uniform vec4 hot : source_color = vec4(1.0);
uniform vec4 mid : source_color = vec4(0.7, 0.8, 1.0, 1.0);
uniform vec4 cool : source_color = vec4(0.2, 0.2, 0.4, 1.0);
uniform float energy = 2.0;
uniform float progress = 0.0;
uniform float arc = 2.6;       // radians
uniform float deep = 0.46;     // how far the trail reaches inward
uniform float way = 1.0;
uniform float seed = 0.0;
void fragment() {
    vec2 c = UV * 2.0 - 1.0; float r = length(c); float u = atan(c.x, -c.y) * way / arc + 0.5; if (u < 0.0 || u > 1.0 || r > 1.0) discard;
    float head = smoothstep(0.0, 0.42, progress) * 1.12; float tail = smoothstep(0.38, 1.05, progress) * 1.12 - 0.10; float x = clamp((u - tail) / max(0.01, head - tail), 0.0, 1.0) * step(u, head);
    float ends = smoothstep(0.0, 0.10, u) * smoothstep(1.0, 0.94, u); float inner = 0.965 - deep * pow(x, 0.8); float y = clamp((r - inner) / (0.965 - inner), 0.0, 1.0); float over = smoothstep(0.985, 0.962, r) * step(inner, r);
    float torn = smoothstep(0.24, 0.72, fbm(vec2(r * 21.0 + seed * 9.0, u * 3.2 - TIME * 2.0))); float body = pow(y, 1.6) * pow(x, 0.7) * (0.30 + 1.3 * torn); float rim = smoothstep(0.80, 0.97, y) * pow(x, 0.7); float tip = exp(-abs(u - head) * 24.0) * y * (1.0 - smoothstep(0.42, 0.5, progress));
    float fade = 1.0 - smoothstep(0.62, 1.0, progress); vec3 col = cool.rgb * body * 0.9 + mid.rgb * body * 1.0 + hot.rgb * (rim * 1.1 + tip * 0.8);
    ALBEDO = col * energy * ends * over * fade; ALPHA = clamp((body * 0.5 + rim * 0.75) * ends * over * fade, 0.0, 0.8);
}
