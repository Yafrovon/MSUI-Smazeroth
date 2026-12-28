shader_type canvas_item;
// Flat pixel water with slow bright ripples, drawn under the ground pictures.
varying vec2 at;
float h(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5); }
void vertex() { at = VERTEX; }
void fragment() {
    vec2 p = floor(at);
    float t = floor(TIME * 5.0) / 5.0;
    float a = sin(p.x * .11 + sin(p.y * .07 + t * .6) * 2.2 + t * .5) + sin(p.y * .21 - t * .9 + sin(p.x * .05) * 3.0);
    vec3 c = mix(vec3(.16, .34, .60), vec3(.21, .43, .70), step(.1, a));
    vec2 q = floor(p / vec2(14.0, 6.0)); float r = h(q); float life = fract(r * 7.0 + t * .22);
    vec2 f = p - q * vec2(14.0, 6.0);
    float len = 7.0 * sin(life * 3.14159);
    if (r > .62 && f.y == 2.0 && abs(f.x - 6.0) < len * .5) c = vec3(.58, .77, .90);
    COLOR = vec4(c, 1.0);
}
