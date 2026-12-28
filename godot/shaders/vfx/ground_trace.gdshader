shader_type spatial;
render_mode unshaded, blend_mix, cull_disabled, depth_draw_never, shadows_disabled;
#include "res://shaders/vfx/fx_common.gdshaderinc"

uniform vec4 tint:source_color;
uniform float fade=1.0;
uniform bool filled=false;
uniform bool warning=false;
uniform vec2 cone_direction=vec2(0.0);

void fragment(){
    vec2 p=UV*2.-1.;
    float r=length(p);
    if(r>1.)discard;
    float edge=1.-r;
    if(length(cone_direction)>.5){
        float side=dot(p,normalize(cone_direction))-.65*r;
        if(side<0.)discard;
        edge=min(edge,side);
    }
    vec2 axis=p/max(.01,r);
    float plume=fbm(axis*3.+p*2.-axis*TIME*.72);
    float flecks=fxn(p*31.+axis*fade*4.);
    float strands=smoothstep(.45,.77,plume*.73+flecks*.27);
    float progress=1.-fade;
    float d=r-(.14+.79*sqrt(progress))*(.84+.27*plume);
    float shock=exp(-190.*d*d)*(.15+.75*strands);
    float fire=filled?smoothstep(.26,.70,plume)*(.13+.48*strands):0.;
    float soft=1.-smoothstep(.64,1.,r);
    float signal=warning?(1.-smoothstep(.005,.045,edge))*(.57+.28*plume):0.;
    float energy=warning?1.-smoothstep(.96,1.,progress):smoothstep(0.,.07,progress)*smoothstep(0.,.6,fade);
    ALBEDO=mix(tint.rgb*.65,tint.rgb*1.8+vec3(.20,.13,.08),clamp(shock+strands+signal,0.,1.));
    ALPHA=energy*min(.84,signal+(fire*soft+shock)*tint.a*.69);
}
