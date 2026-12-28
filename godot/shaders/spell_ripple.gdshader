// A pressure wave: it bends the picture behind it instead of drawing anything.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, depth_test_disabled, fog_disabled, shadows_disabled;
uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_linear;
uniform float progress = 0.0;
uniform float strength = 0.05;
uniform vec4 tint : source_color = vec4(1.0);
void vertex() { vec3 c = MODEL_MATRIX[3].xyz; float s = length(MODEL_MATRIX[0].xyz); POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(c + (INV_VIEW_MATRIX[0].xyz * VERTEX.x + INV_VIEW_MATRIX[1].xyz * VERTEX.y) * s * 2.0, 1.0); }
void fragment() {
    vec2 c = UV * 2.0 - 1.0; float r = length(c); float p = 1.0 - pow(1.0 - progress, 2.2); float w = mix(0.10, 0.20, p); float d = (r - p * 0.86) / w; float ring = exp(-d * d * 2.5) * (1.0 - smoothstep(0.92, 1.0, r)); float fade = 1.0 - smoothstep(0.35, 1.0, progress); float bend = -d * exp(-d * d * 2.0) * 1.8 * (1.0 - smoothstep(0.85, 1.0, r));
    vec2 off = c / max(r, 0.001) * bend * strength * fade; off.x *= VIEWPORT_SIZE.y / VIEWPORT_SIZE.x; off.y = -off.y;
    // The colours part a little at the crest.
    vec3 col = vec3(texture(screen, SCREEN_UV - off * 1.12).r, texture(screen, SCREEN_UV - off).g, texture(screen, SCREEN_UV - off * 0.88).b);
    ALBEDO = col + tint.rgb * pow(ring, 4.0) * fade * 0.012; ALPHA = clamp(ring * 3.0, 0.0, 1.0) * smoothstep(0.0, 0.08, fade);
}
