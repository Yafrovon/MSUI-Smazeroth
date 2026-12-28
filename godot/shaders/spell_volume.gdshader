// A ball of fire, mist or gas with real depth: a ray is walked through turbulent noise for every pixel.
// The dense heart glows, thin edges are dark and see-through, and what has burnt out hangs on as smoke.
// It stops at whatever stands in the scene, so fighters stand in the fire and not in front of a picture of it.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, depth_test_disabled, fog_disabled, shadows_disabled, blend_premul_alpha;
uniform sampler3D clouds : repeat_enable, filter_linear;
uniform sampler2D depths : hint_depth_texture, repeat_disable, filter_nearest;
uniform vec4 hot : source_color = vec4(1.0, 0.93, 0.65, 1.0);
uniform vec4 mid : source_color = vec4(1.0, 0.42, 0.07, 1.0);
uniform vec4 cool : source_color = vec4(0.5, 0.05, 0.01, 1.0);
uniform vec4 smoke : source_color = vec4(0.10, 0.085, 0.08, 1.0);
uniform float energy = 3.0;
uniform float heat = 1.0;      // 1 burning, 0 only smoke is left
uniform float size = 1.0;      // radius of the body inside the unit ball, 0..1
uniform float tear = 1.0;      // how ragged the surface is
uniform float worn = 0.0;      // eaten away, 0..1
uniform float thick = 1.0;
uniform float rise = 0.6;      // speed the noise climbs, in radii a second
uniform float grain = 1.5;     // how fine the turbulence is
uniform float cover = 1.0;     // how much of the background the body hides
uniform vec3 stream = vec3(0.0); // world direction and strength of the tail
uniform float seed = 0.0;
uniform int steps = 40;
varying vec3 world;
varying flat vec3 centre;
varying flat float unit;
const float CELLS = 32.0;
// The Compatibility renderer hands colours over as display colours. The fire is mixed in linear light on every renderer.
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
vec3 lin(vec3 c) { return pow(c, vec3(2.2)); }
#else
vec3 lin(vec3 c) { return c; }
#endif

void vertex() {
    centre = MODEL_MATRIX[3].xyz; unit = length(MODEL_MATRIX[0].xyz);
    world = centre + (INV_VIEW_MATRIX[0].xyz * VERTEX.x + INV_VIEW_MATRIX[1].xyz * VERTEX.y) * unit * 2.0;
    POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(world, 1.0);
}
// Noise in cells, eased so that no grid shows.
vec4 cloud(vec3 p) { vec3 i = floor(p), f = p - i; f = f * f * (3.0 - 2.0 * f); return textureLod(clouds, (i + f + 0.5) / CELLS, 0.0); }
// Rounded billows, sharp creases between them: what makes fire and smoke look like fire and smoke.
float billow(float v) { return 1.0 - abs(v * 2.0 - 1.0); }
float turbulence(vec3 p) { float a = cloud(p).r; float b = billow(cloud(p * 2.1 + 7.3).g); float c = billow(cloud(p * 4.3 + 3.1).b); float d = cloud(p * 9.1 + 1.7).a; return a * 0.46 + b * 0.27 + c * 0.17 + d * 0.10; }
void fragment() {
    bool flat_view = PROJECTION_MATRIX[3][3] > 0.5;
    vec3 dir = flat_view ? -INV_VIEW_MATRIX[2].xyz : normalize(world - CAMERA_POSITION_WORLD);
    vec3 p = (world - centre) / unit; p -= dir * dot(p, dir);
    float miss = dot(p, p); if (miss > 1.0) discard;
    float raw = textureLod(depths, SCREEN_UV, 0.0).r;
    #if CURRENT_RENDERER == RENDERER_COMPATIBILITY
    vec4 there = INV_PROJECTION_MATRIX * vec4(vec3(SCREEN_UV, raw) * 2.0 - 1.0, 1.0);
    #else
    vec4 there = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, raw, 1.0);
    #endif
    vec3 wall = (INV_VIEW_MATRIX * vec4(there.xyz / there.w, 1.0)).xyz; float stop = dot((wall - centre) / unit - p, dir);
    // March only where the body can be, so that every step counts.
    float pull = length(stream); float room = pull > 0.001 ? 1.0 : min(1.0, size * (1.0 + 1.2 * tear)); if (miss > room * room) discard;
    float reach = sqrt(room * room - miss); float stride = reach * 2.0 / float(steps);
    vec2 grid = FRAGCOORD.xy + 5.588238 * mod(floor(TIME * 60.0), 64.0); float jitter = VIEWPORT_SIZE.y < 600.0 ? 0.5 : 0.2 + 0.6 * fract(52.9829189 * fract(dot(grid, vec2(0.06711056, 0.00583715))));
    vec3 hot_ = lin(hot.rgb), mid_ = lin(mid.rgb), cool_ = lin(cool.rgb), smoke_ = lin(smoke.rgb);
    float along_ray = -reach + stride * jitter; vec3 glow = vec3(0.0); float left = 1.0;
    vec3 tail = pull > 0.001 ? stream / pull : vec3(0.0, 1.0, 0.0);
    vec3 flow = tail * (pull > 0.001 ? 2.2 + pull * 1.6 : rise) * TIME;
    for (int i = 0; i < steps; i++) {
        if (along_ray > stop) break;
        vec3 at = p + dir * along_ray; vec3 q = at; float ahead = 0.0;
        // The head stays round; behind it the body is drawn out and narrows.
        if (pull > 0.001) { q += tail * 0.40 * min(1.2, pull); ahead = smoothstep(0.35, -0.15, dot(q, tail)); float along = dot(q, tail); vec3 side = q - tail * along; float s = max(0.0, along); q = side * (1.0 + s * 1.1) + tail * (along > 0.0 ? along / (1.0 + pull * 1.7) : along); }
        float body = 1.0 - length(q) / max(size, 0.02);
        if (body > -1.2 * tear) {
            vec3 w = (q / max(size, 0.25) - flow) * grain * 1.7 + seed * 23.0;
            vec3 bend = cloud(w * 0.6 + 11.0).gba - 0.5;
            float n = turbulence(w + bend * 1.5);
            float d = clamp((body + (n - 0.52) * mix(2.5, 1.25, ahead) * tear - worn * 1.35) * 2.6, 0.0, 1.0) * smoothstep(1.0, 0.80, length(at)) * smoothstep(0.0, 0.10, stop - along_ray);
            if (d > 0.004) {
                float hold = d * stride * 9.0 * thick;
                // Hot inside, cooler where the noise is thin, and dark creases between the billows.
                float t = clamp(body * 0.62 + (pull > 0.001 ? 0.16 : 0.27) + (n - 0.52) * 2.3 - (1.0 - heat) * 1.2, 0.0, 1.0);
                vec3 fire = t > 0.62 ? mix(mid_, hot_, (t - 0.62) / 0.38) : mix(cool_, mid_, t / 0.62);
                fire *= smoothstep(0.03, 0.42, t) * energy * (0.16 + 0.95 * t * t * t);
                float shade = 0.12 + 1.9 * smoothstep(0.25, 0.85, n + at.y * 0.30);
                glow += left * (fire + smoke_ * shade * (1.0 - smoothstep(0.05, 0.42, t)) * cover * 1.5) * hold;
                left *= exp(-hold * mix(0.8, 1.5, 1.0 - t) * cover);
                if (left < 0.02) break;
            }
        }
        along_ray += stride;
    }
    // Keep the hue where many bright layers add up.
    float top = max(glow.r, max(glow.g, glow.b)); glow *= top > 1.0 ? (1.0 + log(top) * 0.55) / top : 1.0;
    #if CURRENT_RENDERER == RENDERER_COMPATIBILITY
    // Brighter than white is not possible here: what is too bright keeps its hue instead of fading to cream.
    float full = max(1.0 - left, 0.02); vec3 seen = max(glow / full, vec3(0.0)); float over = max(1.0, max(seen.r, max(seen.g, seen.b))); glow = pow(seen / over, vec3(1.0 / 2.2)) * min(pow(over, 0.3), 1.12) * full;
    #endif
    ALBEDO = glow; ALPHA = clamp(1.0 - left, 0.0, 1.0);
}
