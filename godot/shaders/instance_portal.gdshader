shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, fog_disabled;
void fragment(){vec2 p=(UV-.5)*2.0;float r=length(p);if(r>1.0)discard;float a=atan(p.y,p.x);float spin=.5+.5*sin(a*5.0-r*22.0+TIME*2.0);float mist=.5+.5*sin(p.x*17.0+p.y*11.0-TIME)*sin(p.y*23.0-p.x*7.0+TIME*.7);float rim=exp(-pow((r-.88)*17.0,2.0));float body=(1.0-smoothstep(.72,1.0,r))*(.10+spin*.16+mist*.10);ALBEDO=mix(vec3(.08,.12,.75),vec3(.2,.65,1.0),rim*.8+spin*.2);ALPHA=clamp(rim*.8+body,0.0,.85);}
