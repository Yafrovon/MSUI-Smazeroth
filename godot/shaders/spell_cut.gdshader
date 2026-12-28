// Blade cuts and claw marks: thin, white hot in the middle, torn at the ends. Always faces the camera.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, depth_test_disabled, fog_disabled, shadows_disabled;
#include "res://shaders/vfx/fx_common.gdshaderinc"
uniform vec4 hot : source_color = vec4(1.0);
uniform vec4 mid : source_color = vec4(1.0, 0.8, 0.5, 1.0);
uniform vec4 cool : source_color = vec4(0.4, 0.2, 0.1, 1.0);
uniform float energy = 3.0;
uniform float progress = 0.0;
uniform float angle = 0.6;
uniform float bow = 0.18;
uniform int count = 1;
uniform float gap = 0.26;
uniform float width = 0.07;
uniform float seed = 0.0;
void vertex() { vec3 c = MODEL_MATRIX[3].xyz; float s = length(MODEL_MATRIX[0].xyz); POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(c + (INV_VIEW_MATRIX[0].xyz * VERTEX.x + INV_VIEW_MATRIX[1].xyz * VERTEX.y) * s * 2.0, 1.0); }
void fragment() {
    vec2 c = (UV * 2.0 - 1.0) * vec2(1.0, -1.0); float s = sin(angle), k = cos(angle); c = vec2(k * c.x + s * c.y, -s * c.x + k * c.y); vec3 sum = vec3(0.0);
    for (int i = 0; i < count; i++) {
        float o = float(i) - float(count - 1) * 0.5; float late = float(i) * 0.05; float p = clamp((progress - late) / (1.0 - late), 0.0, 1.0); float reach = 1.0 - abs(o) * 0.16;
        float x = c.x / reach; float y = c.y - o * gap - bow * (1.0 - x * x); if (abs(x) > 1.0) continue;
        float head = smoothstep(0.0, 0.20, p) * 2.3 - 1.15; float tail = smoothstep(0.22, 1.0, p); float open_ = smoothstep(head, head - 0.12, x) * smoothstep(-1.0 + tail * 0.9, -0.72 + tail * 0.9, x) ;
        float shape = pow(max(0.0, 1.0 - x * x), 0.8); float rough = fbm(vec2(x * 7.0 + seed * 9.0 + o * 5.0, y * 34.0)); float half_ = width * 0.42 * shape * mix(1.0, 0.2, tail) * (0.6 + 0.8 * rough); float d = abs(y);
        // One side is the clean edge of the blade, on the other the light tears away.
        float core = smoothstep(half_, half_ * 0.3, d); float torn = (y < 0.0 ? exp(-d / (width * 1.15)) * smoothstep(0.28, 0.72, rough) * 0.75 : exp(-d / (width * 0.22)) * 0.4) * shape; float tip = exp(-abs(x - head) * 12.0) * exp(-d * 26.0) * (1.0 - tail); float fade = 1.0 - smoothstep(0.55, 1.0, p);
        sum += (hot.rgb * core * 1.25 + mid.rgb * torn + cool.rgb * torn * 0.6) * open_ * fade + hot.rgb * tip * step(0.001, p) * (1.0 - smoothstep(0.2, 0.3, p));
    }
    ALBEDO = sum * energy;
}
