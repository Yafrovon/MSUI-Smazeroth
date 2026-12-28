// The surfaces, particles and trails of the client's own spell effects. Wow.cs fills in the blend mode and what it is used for.
shader_type spatial;
render_mode blend_mix, unshaded, fog_disabled, shadows_disabled;
#define BLEND 4
#define PARTICLE 0
#define SOFT 0
uniform sampler2D picture : filter_linear_mipmap, repeat_enable;
uniform vec4 tone = vec4(1.0);
uniform float energy = 1.0;
uniform vec3 dye = vec3(-1.0);                   // the colour a spell has here instead of its own; below nought it keeps its own
uniform vec4 slide = vec4(0.0, 0.0, 1.0, 1.0);   // moves and stretches the picture
uniform float spin = 0.0;
uniform vec2 grid = vec2(1.0);
uniform vec2 wrap = vec2(1.0);                   // whether the picture repeats to the side and up
#if SOFT == 1
uniform sampler2D depths : hint_depth_texture, filter_nearest;
uniform float softness = 0.28;                   // yards over which it fades where it meets something solid
#endif
varying vec4 shade;
// The client adds light on colours as they are shown. Where the engine works with real light the tails of a glow would vanish, so they are lifted.
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
vec3 lit(vec3 c) { return c; }
#else
vec3 lit(vec3 c) { return pow(c, vec3(BLEND == 3 || BLEND == 4 ? 1.75 : 2.2)); }
#endif
void vertex() {
#if PARTICLE == 1
    float n = INSTANCE_CUSTOM.x; UV = (clamp(UV, 0.004, 0.996) + vec2(mod(n, grid.x), floor(n / grid.x + 0.001))) / grid; shade = COLOR;
#else
    vec2 p = (UV - 0.5) * slide.zw; float c = cos(spin), s = sin(spin); UV = mat2(vec2(c, s), vec2(-s, c)) * p + 0.5 + slide.xy; shade = tone * COLOR;
#endif
}
void fragment() {
    vec4 c = texture(picture, mix(clamp(UV, 0.5 / vec2(textureSize(picture, 0)), 1.0 - 0.5 / vec2(textureSize(picture, 0))), UV, wrap)); float a = shade.a; vec3 rgb = lit(clamp(c.rgb * shade.rgb, 0.0, 1.0));
    if (dye.x >= 0.0) { float strong = max(rgb.r, max(rgb.g, rgb.b)); rgb = mix(dye * strong, vec3(strong), strong * strong * 0.45); }
#if BLEND == 0
    ALBEDO = rgb; if (a < 0.02) discard;
#elif BLEND == 1
    ALBEDO = rgb; if (c.a * a < 0.5) discard;
#elif BLEND == 5
    ALBEDO = mix(vec3(1.0), rgb, a);
#elif BLEND == 6
    ALBEDO = mix(vec3(1.0), rgb * 2.0, a);
#else
#if BLEND != 3
    a *= c.a;
#endif
#if SOFT == 1
    float d = texture(depths, SCREEN_UV).r; vec4 q = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, d, 1.0); a *= clamp((VERTEX.z - q.z / q.w) / softness, 0.0, 1.0);
#endif
    ALBEDO = rgb * energy; ALPHA = min(a, 1.0);
#endif
}
