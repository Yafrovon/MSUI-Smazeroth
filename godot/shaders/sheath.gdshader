shader_type spatial;
// The light around a weapon. The weapon's own mesh again, a little fatter each time, brightest at its edge. After "Infuse" in the Spell Workshop of MSUIClient.
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, fog_disabled, shadows_disabled;
uniform sampler2D picture : hint_default_white;
uniform float cutoff = 0.0;
uniform vec3 grip = vec3(0.0);
uniform float reach = 1.0;
instance uniform vec4 shell = vec4(1.0, 1.0, 1.0, 0.0);
instance uniform float wide = 0.02;
// How far along the weapon the light has come, from the hand to the tip. Above 1 it is everywhere.
instance uniform float crest = 2.0;
varying float along;
void vertex() { vec3 s = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz)); along = length((VERTEX - grip) * s) / max(reach, 0.01); VERTEX += NORMAL * wide / max(s, vec3(0.001)); }
void fragment() {
    if (cutoff > 0.0 && texture(picture, UV).a < cutoff) discard;
    float edge = 1.0 - abs(dot(normalize(NORMAL), VIEW)); float here = 1.0 - smoothstep(crest - 0.12, crest + 0.10, along); float front = exp(-pow((along - crest) * 7.0, 2.0)) * step(crest, 1.3);
    ALBEDO = shell.rgb * (0.52 + 1.35 * edge * edge) + mix(shell.rgb, vec3(1.0), 0.7) * front * 1.6; ALPHA = shell.a * max(here, front);
}
