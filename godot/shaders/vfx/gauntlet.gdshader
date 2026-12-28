shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, shadows_disabled, cull_disabled;
uniform vec4 core : source_color;
uniform vec4 charge : source_color;
uniform vec4 shade : source_color;
uniform float phase;
uniform float strength;

void fragment(){
    // The recessed channels are cut into separate tapered armor plates.
    float lip=1.-smoothstep(.012,.076,1.-UV.y);
    float dart=abs(UV.x-.5)+abs(UV.y-.5)*.62;
    float enamel=1.-smoothstep(.135,.18,dart);
    float trim=1.-smoothstep(.009,.039,abs(dart-.205));
    float inlay=(enamel+trim*.8)*(1.-COLOR.g);
    float facet=abs(dot(normalize(vec3(.48,.84,.25)),NORMAL));
    float fresnel=pow(1.-abs(dot(NORMAL,VIEW)),2.);
    float flash=exp(-pow(abs(COLOR.r-phase*3.5)*4.8,2.));
    float pulse=.65+.35*cos(phase*13.-COLOR.r*7.);
    vec3 steel=mix(shade.rgb*.42,charge.rgb,.035+.31*pow(facet,4.)+.16*COLOR.b);
    ALBEDO=steel+charge.rgb*(fresnel*.58+.14*pulse)+core.rgb*(lip*.82+inlay*.88+flash*.6);
    ALPHA=min(.90,strength*(.54+lip*.45+fresnel*.25+flash*.32+.51*inlay));
}
