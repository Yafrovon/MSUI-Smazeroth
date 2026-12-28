// A pixel fighter standing in a lit scene: crisp at any size, lit by spells, hidden by nothing but what is in front.
shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled, shadows_disabled;
#include "res://shaders/fx_light.gdshaderinc"
uniform sampler2D sheet : source_color, filter_linear, repeat_disable;
uniform vec4 cell = vec4(0.0, 0.0, 1.0, 1.0);   // origin and size in pixels
uniform float dim = 1.0;
uniform vec4 flash : source_color = vec4(1.0, 1.0, 1.0, 0.0);
uniform vec4 tint : source_color = vec4(1.0, 1.0, 1.0, 0.0);
uniform float gone = 0.0;
varying vec3 world;
void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
// How dark the scene is while a spell plays, as the same share of what the eye sees on every renderer.
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
float shade_of(float k) { return pow(k, 0.95); }
#else
float shade_of(float k) { return k * k; }
#endif
void fragment() {
    vec2 size = vec2(textureSize(sheet, 0)); vec2 p = cell.xy + UV * cell.zw; vec2 seam = floor(p + 0.5); p = seam + clamp((p - seam) / max(fwidth(p), vec2(0.0001)), -0.5, 0.5);
    vec4 c = texture(sheet, clamp(p, cell.xy + 0.01, cell.xy + cell.zw - 0.01) / size); vec2 grid = floor(cell.xy + UV * cell.zw); float ash = fract(sin(dot(grid, vec2(12.9898, 78.233))) * 43758.5453); if (c.a < 0.5 || ash < gone) discard;
    vec3 near = fx_lighting(world, normalize(INV_VIEW_MATRIX[2].xyz + vec3(0.0, 0.3, 0.0)));
    vec3 lit = c.rgb * (vec3(shade_of(dim)) + near * 0.95); lit = mix(lit, dot(c.rgb, vec3(0.4, 0.5, 0.2)) * tint.rgb * (dim + 0.35) * 2.0, tint.a); ALBEDO = mix(lit, flash.rgb, flash.a) + smoothstep(0.12, 0.0, ash - gone) * step(0.001, gone) * vec3(1.0, 0.7, 0.3);
}
