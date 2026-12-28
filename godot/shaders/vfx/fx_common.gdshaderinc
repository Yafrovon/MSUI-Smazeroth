// Shared procedural helpers for the spell VFX library (scripts/Vfx). No textures:
// every pattern is analytic so effects stay crisp at any scale and cost nothing to stream.
// Integer hash. The usual fract-and-multiply version magnifies rounding error until two cells disagree about
// the corner they share, which shows up as straight cuts through flames, smoke and frost.
float fxh(vec2 p) {
    uvec2 v = uvec2(ivec2(floor(p * 8.0 + 0.5)));
    v = v * 1664525u + 1013904223u; v.x += v.y * 1664525u; v.y += v.x * 1664525u;
    v ^= v >> 16u; v.x += v.y * 1664525u; v.x ^= v.x >> 16u;
    return float(v.x & 16777215u) / 16777216.0;
}
float fxn(vec2 p) {
    vec2 i = floor(p); vec2 f = fract(p); f = f * f * (3.0 - 2.0 * f);
    return mix(mix(fxh(i), fxh(i + vec2(1, 0)), f.x), mix(fxh(i + vec2(0, 1)), fxh(i + vec2(1, 1)), f.x), f.y);
}
float fbm(vec2 p) { float a = 0.5, s = 0.0; for (int i = 0; i < 4; i++) { s += a * fxn(p); p = p * 2.03 + 17.1; a *= 0.5; } return s; }
// Cellular distance (cracks, frost facets).
float cells(vec2 p) {
    vec2 i = floor(p); vec2 f = fract(p); float d1 = 8.0, d2 = 8.0;
    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
        vec2 g = vec2(float(x), float(y)); vec2 o = vec2(fxh(i + g), fxh(i + g + 7.7));
        float d = length(g + o - f); if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
    }
    return d2 - d1;
}
// Smoke and mist shapes: each puff is a stretched lobe at its own angle, pushed around by slow noise, so a
// cloud of them never shows the round sprite underneath.
vec2 vapour_turn(vec2 c, float rnd) { float w = rnd * 6.2831853; return vec2(cos(w) * c.x + sin(w) * c.y, cos(w) * c.y - sin(w) * c.x) * vec2(0.85, 1.5); }
vec2 vapour_drift(vec2 c, float rnd, float t) { vec2 q = c * 1.1 + rnd * 7.3; return (vec2(fbm(q + t * 0.2), fbm(q + 8.1 - t * 0.16)) - 0.47) * 1.1; }
// Upright sprites near the floor would sink into it and end in a straight line. Moving them a little toward
// the camera keeps the whole shape without changing where it appears on screen.
vec3 off_floor(vec3 view_pos, float size) { return view_pos * (1.0 - min(0.5, 0.5 * size / max(0.1, length(view_pos)))); }

// Seam distance (x) and how closely the seam follows the outward direction (y). Keeping only the
// outward splits stops a fracture from closing into a tiled net.
vec2 fissures(vec2 p, vec2 outward) {
    vec2 i = floor(p); vec2 f = fract(p); float d1 = 8.0, d2 = 8.0; vec2 a = vec2(0.0), b = vec2(0.0);
    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
        vec2 g = vec2(float(x), float(y)); vec2 q = g + vec2(fxh(i + g), fxh(i + g + 7.7)) - f;
        float d = length(q); if (d < d1) { d2 = d1; b = a; d1 = d; a = q; } else if (d < d2) { d2 = d; b = q; }
    }
    return vec2(d2 - d1, 1.0 - abs(dot(normalize(b - a + vec2(0.00001)), outward)));
}
vec3 ramp3(vec3 c_hot, vec3 c_mid, vec3 c_cool, float t) { return t > 0.5 ? mix(c_mid, c_hot, (t - 0.5) * 2.0) : mix(c_cool, c_mid, t * 2.0); }
