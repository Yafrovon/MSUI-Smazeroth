shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, fog_disabled;
uniform vec4 tint : source_color = vec4(1.0, 0.48, 0.08, 1.0);
uniform bool ground = false;
uniform float age = 0.0;
uniform float focus = 0.0;
void fragment() {
    float onset = smoothstep(0.25, 0.42, age);
    float flare = exp(-max(0.0,age-0.25) * 5.0) * 0.65;
    float pulse = 0.94 + 0.06 * sin(age * 2.1);
    vec2 p = UV * 2.0 - 1.0;
    float alpha;
    float core;
    if (ground) {
        float r = length(p);
        core = exp(-r*r*22.0);
        alpha = (core * 0.9 + exp(-r*r*5.0)*0.4) * (1.0-smoothstep(0.65,1.0,r));
    } else {
        float h = 1.0-UV.y;
        float width = mix(0.38, 0.09, smoothstep(0.0,0.22,h));
        core = exp(-pow(p.x/width,2.0));
        float halo = exp(-p.x*p.x*12.0) * 0.3;
        float wisps = 0.9+0.1*sin(h*34.0-age*3.0+p.x*8.0);
        alpha = (core*0.9+halo*wisps) * (1.0-smoothstep(0.52,1.0,h)) * smoothstep(0.0,0.012,h);
    }
    ALBEDO = mix(tint.rgb,vec3(1.0,0.96,0.82),core*0.55);
    ALPHA = alpha * onset * (pulse+flare+focus*0.15) * tint.a;
}
