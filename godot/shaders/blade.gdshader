shader_type spatial;
// The light a blade leaves behind. u runs from the oldest to the newest place, v from the hand to the tip.
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, fog_disabled, shadows_disabled;
uniform vec4 colour : source_color = vec4(0.8, 0.88, 1.0, 1.0);
void fragment() { float edge = smoothstep(0.25, 0.95, UV.y); float tip = smoothstep(0.86, 0.97, UV.y); float age = UV.x * UV.x; ALBEDO = mix(colour.rgb, vec3(1.0), tip * 0.6) * (edge * 0.42 + tip * 0.8) * age * COLOR.a; }
