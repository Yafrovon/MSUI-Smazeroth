// The painted scene behind a sprite fight. Spells light its ground as if it lay flat under the fighters.
shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled, shadows_disabled;
#include "res://shaders/fx_light.gdshaderinc"
uniform sampler2D picture : source_color, filter_linear, repeat_disable;
uniform float dim = 1.0;
uniform vec2 pixels = vec2(560.0, 270.0);
uniform vec2 shown = vec2(560.0, 270.0);   // size of the area this covers, in pixels: more than the picture is filled by mirroring it
uniform float horizon = 96.0;      // pixel row where the ground ends
uniform float base_row = 150.0;    // pixel row of the world's zero line
uniform float per_yard = 40.0;
uniform float slope = 0.375;       // sine of the camera pitch
// How dark the scene is while a spell plays, as the same share of what the eye sees on every renderer.
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
float shade_of(float k) { return pow(k, 0.95); }
#else
float shade_of(float k) { return k * k; }
#endif
void fragment() {
    vec2 whole = vec2(UV.x * shown.x - (shown.x - pixels.x) * 0.5, UV.y * shown.y); vec2 p = pixels - abs(pixels - abs(whole)); vec2 seam = floor(p + 0.5); vec2 q = seam + clamp((p - seam) / max(fwidth(p), vec2(0.0001)), -0.5, 0.5); vec3 c = texture(picture, q / pixels).rgb; vec2 g = floor(whole);
    float x = (g.x - pixels.x * 0.5) / per_yard; float row = max(g.y, horizon); vec3 at = vec3(x, max(0.0, horizon - g.y) / per_yard, (row - base_row) / (per_yard * slope)); vec3 n = g.y > horizon ? vec3(0.0, 1.0, 0.0) : vec3(0.0, 0.4, 0.9);
    ALBEDO = c * (vec3(shade_of(dim)) + fx_lighting(at, normalize(n)) * 0.72);
}
