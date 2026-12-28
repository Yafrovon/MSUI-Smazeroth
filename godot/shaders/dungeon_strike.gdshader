shader_type spatial;
render_mode unshaded, blend_mix, cull_disabled, depth_draw_never;

// Distances are world yards, including the rectangular ends of a lance.
uniform vec2 aim;
uniform float extent;
uniform float reach;
uniform float width;
uniform float gap;
uniform int shape;
uniform float progress;
uniform vec4 ember : source_color;
uniform bool impact;
float hash21(vec2 p) {
    p=fract(p*vec2(123.34,456.21));
    p+=dot(p,p+45.32);
    return fract(p.x*p.y);
}
float smoke(vec2 p) {
    vec2 i=floor(p),u=fract(p);
    u=u*u*(3.0-2.0*u);
    return mix(mix(hash21(i),hash21(i+vec2(1,0)),u.x),
        mix(hash21(i+vec2(0,1)),hash21(i+vec2(1,1)),u.x),u.y);
}
void fragment(){
    vec2 p=(UV-.5)*2.0*extent;
    vec2 axis=normalize(aim);
    float x=dot(axis,p);
    float y=dot(vec2(-axis.y,axis.x),p);
    float len=length(p);
    float d=len-reach;
    float flow=len;
    if(shape==0){
        d=max(max(-x,x-reach),abs(y)-width);
        flow=x;
    }else if(shape==1||shape==6||shape==7){
        d=max(max(-x,d),(abs(y)-width*x-.55)/sqrt(1.0+width*width));
        flow=x;
    }else if(shape==3){
        d=max(d,min(abs(x),abs(y))-width);
    }else if(shape==4){
        d=max(d,width-len);
    }else if(shape==9){
        d=max(max(-x,x-reach),min(abs(y),abs(abs(y)-gap))-width);
        flow=x;
    }else if(shape==10){
        float dy=min(abs(y),abs(abs(y)-gap));
        flow=length(vec2(x,dy));
        d=flow-width;
    }else if(shape==11){
        d=max(d,min(abs(y),abs(abs(y)*.5-abs(x)*.8660254))-width);
    }else if(shape==12){
        d=max(d,min(min(abs(x),abs(y)),abs(abs(y)-gap))-width);
    }
    if(d>.22)discard;
    float r=smoke(vec2(flow*1.2-progress*4.0,y*2.2));
    float grain=smoke(p*4.0+vec2(progress,-2.*progress));
    float front=1.0-smoothstep(.0,.55,abs(flow-progress*reach));
    float rim=1.0-smoothstep(.02,.18,abs(d));
    float in_area=1.0-smoothstep(-.1,.02,d);
    float filaments=pow(clamp(r*.67+grain*.48,0.,1.),4.);
    vec3 molten=mix(ember.rgb*.40,ember.rgb*2.1,filaments);
    if(impact){
        float heat=1.-progress;
        float fracture=smoothstep(.62,.88,grain*.42+r*.70);
        ALBEDO=molten*(.8+2.*heat)+vec3(1.,.76,.4)*fracture*heat;
        ALPHA=in_area*heat*(.06+.54*fracture+.11*front);
    }else{
        float charge=progress*progress;
        ALBEDO=mix(molten,vec3(1.,.77,.36),.55*rim+.35*front);
        ALPHA=clamp(in_area*(.105+.16*charge+.33*filaments+.13*front)+rim*.72,0.,.88);
    }
}
