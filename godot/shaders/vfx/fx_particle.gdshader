// Billboard particle sprite for the spell VFX library. Colour and alpha come from the
// particle COLOR ramp; energy pushes the core into HDR so Forward+ blooms it.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, fog_disabled, shadows_disabled;
#include "res://shaders/vfx/fx_common.gdshaderinc"
uniform int shape = 0;     // 0 soft dot, 1 spark streak, 2 flame puff, 3 shard/diamond, 4 bright mote in a wide faint halo, 5 glint
uniform float energy = 2.5;
uniform bool align_velocity = false;
varying float rnd;
varying float age;

void vertex() {
    rnd = INSTANCE_CUSTOM.x; age = clamp(INSTANCE_CUSTOM.y, 0.0, 1.0);
    if (!align_velocity) {
        MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0], INV_VIEW_MATRIX[1], INV_VIEW_MATRIX[2], MODEL_MATRIX[3]);
        MODELVIEW_MATRIX = MODELVIEW_MATRIX * mat4(vec4(length(MODEL_MATRIX[0].xyz), 0, 0, 0), vec4(0, length(MODEL_MATRIX[1].xyz), 0, 0), vec4(0, 0, length(MODEL_MATRIX[2].xyz), 0), vec4(0, 0, 0, 1));
        if (shape == 2) MODELVIEW_MATRIX[3].xyz = off_floor(MODELVIEW_MATRIX[3].xyz, length(MODEL_MATRIX[0].xyz));
    }
}

void fragment() {
    vec2 c = UV * 2.0 - 1.0;
    float a;
    if (shape == 1) { a = pow(clamp(1.0 - abs(c.x), 0.0, 1.0), 3.0) * pow(clamp(1.0 - abs(c.y), 0.0, 1.0), 1.2); }
    else if (shape == 2) { // drifting vapour: torn wisps that thin out, never a round ball
        vec2 drift = vapour_drift(c, rnd, TIME); vec2 e = vapour_turn(c, rnd) + drift;
        float body = clamp(1.0 - length(e), 0.0, 1.0) * (1.0 - smoothstep(0.55, 1.0, length(c)));
        a = pow(body, 1.35) * smoothstep(0.1 + 0.26 * age, 0.85, fbm(e * vec2(1.5, 2.1) + rnd * 13.0)) * 2.0;
    }
    else if (shape == 3) { a = smoothstep(1.0, 0.7, abs(c.x) + abs(c.y)) + smoothstep(0.5, 0.0, abs(c.x) + abs(c.y)) * 1.5; }
    else if (shape == 4) { float r = clamp(1.0 - length(c), 0.0, 1.0); a = pow(r, 7.0) * 1.8 + r * r * 0.2; }
    else if (shape == 5) { // glint: a hot point with four hair-thin flares, twinkling on its own beat
        float turn = (rnd - 0.5) * 0.9; vec2 q = mat2(vec2(cos(turn), sin(turn)), vec2(-sin(turn), cos(turn))) * c; float r = length(c);
        float flare = (0.012 / (abs(q.x) + 0.02) + 0.012 / (abs(q.y) + 0.02)) * pow(clamp(1.0 - r, 0.0, 1.0), 2.5);
        a = (flare * 1.5 + pow(clamp(1.0 - r * 2.2, 0.0, 1.0), 2.0) * 1.6) * (0.55 + 0.45 * sin(TIME * (9.0 + rnd * 9.0) + rnd * 40.0));
    }
    else if (shape == 7) { // a feather that turns while it sinks
        float turn = rnd * 6.28 + sin(TIME * 1.6 + rnd * 30.0) * 0.7; vec2 q = mat2(vec2(cos(turn), sin(turn)), vec2(-sin(turn), cos(turn))) * c; float flip = 0.35 + 0.65 * abs(cos(TIME * 1.1 + rnd * 17.0)); q.x /= flip; q.x -= q.y * q.y * 0.22; float k = clamp(q.y * 0.5 + 0.5, 0.0, 1.0), w = 0.30 * pow(max(0.0, sin(3.14159 * pow(k, 1.5))), 0.7); float barbs = 0.65 + 0.35 * sin((q.y * 1.0 - abs(q.x) * 1.6) * 46.0);
        a = smoothstep(w, w * 0.75, abs(q.x)) * barbs * step(abs(q.y), 0.96) * 0.55 + smoothstep(0.035, 0.012, abs(q.x)) * step(abs(q.y), 0.98) * 0.8;
    }
    else { float r = length(c); a = pow(clamp(1.0 - r, 0.0, 1.0), 2.0); }
    ALBEDO = COLOR.rgb * a * COLOR.a * energy;
}
