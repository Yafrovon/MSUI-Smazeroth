shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, shadows_disabled, cull_back;
uniform vec4 core : source_color;
uniform vec4 charge : source_color;
uniform vec4 shade : source_color;
uniform float phase;
uniform float strength;
uniform float thickness;
uniform vec3 grip;
uniform float reach;
uniform sampler2D mask_tex : hint_default_white;
uniform float cutout;
varying float distance_along;
varying vec3 local;

void vertex(){
    // A grip can be in the middle (bow) or near one end (blade).
    vec3 scale=vec3(length(MODEL_MATRIX[0].xyz),length(MODEL_MATRIX[1].xyz),length(MODEL_MATRIX[2].xyz));
    local=(VERTEX-grip)*scale/max(.001,reach);
    distance_along=length(local);
    VERTEX+=NORMAL*thickness/max(scale,vec3(.001));
}

void fragment(){
    if(cutout>0. && texture(mask_tex,UV).a<cutout) discard;
    float edge=pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),1.65);
    float crest=clamp(phase*2.6,0.,1.32);
    float spread=1.-smoothstep(crest-.2,crest+.12,distance_along);
    float wave=exp(-pow(abs(distance_along-crest)*8.,2.));
    float striation=sin(dot(local,vec3(43.,65.,19.))+phase*18.);
    float veins=pow(.5+.5*sin(distance_along*52.-phase*26.+striation*.9),8.);
    float tip=smoothstep(.5,.95,distance_along);
    vec3 metal=mix(shade.rgb,charge.rgb,.33+.5*tip);
    vec3 glow=metal*(.09+edge*.62)+charge.rgb*(.10+veins*.29)+core.rgb*(edge*.29+wave*.64);
    ALBEDO=glow;
    ALPHA=strength*spread;
}
