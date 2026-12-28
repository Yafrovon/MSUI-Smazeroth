shader_type spatial;
render_mode unshaded, fog_disabled, blend_mix, cull_disabled, depth_draw_never;
global uniform vec3 wow_ambient;
global uniform vec3 wow_diffuse;
global uniform vec3 wow_sun;
global uniform vec3 wow_fog;
global uniform float wow_fog_start;
global uniform float wow_fog_end;
uniform sampler2D animation_atlas : source_color, filter_linear, repeat_disable;
uniform int frames=30;
uniform int kind=0;
varying float water_depth;
varying vec3 world_position;
varying vec3 wave_normal;
void vertex(){
    water_depth=UV2.x;float phase=UV.x*5.0+UV.y*3.0;float shallow=clamp(water_depth,0.0,1.0);
    VERTEX.y+=(sin(phase+TIME*1.3)*0.07+cos(UV.y*8.0-TIME)*0.045)*shallow;
    wave_normal=normalize(vec3(-cos(phase+TIME*1.3)*0.10,1.0,-sin(UV.y*8.0-TIME)*0.10));
    world_position=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz;
}
void fragment(){
    float frame=mod(floor(TIME*15.0),float(frames));vec2 cell=vec2(mod(frame,6.0),floor(frame/6.0));
    vec2 moving=fract(UV+vec2(TIME*.008,-TIME*.004));vec3 tex=texture(animation_atlas,(cell+moving*.98+.01)/vec2(6.0,5.0)).rgb;
    vec3 shallow=kind==2?vec3(.95,.20,.015):kind==3?vec3(.22,.48,.06):vec3(.16,.43,.46);
    vec3 deep=kind==2?vec3(.38,.025,.003):kind==3?vec3(.06,.18,.015):kind==1?vec3(.035,.13,.24):vec3(.025,.21,.25);
    float d=1.0-exp(-water_depth*.32);vec3 base=mix(shallow,deep,d)*(0.65+tex*.8);
    vec3 normal=normalize(wave_normal);vec3 eye=normalize(CAMERA_POSITION_WORLD-world_position);
    vec3 light=wow_ambient+wow_diffuse*max(dot(normal,wow_sun),0.0);
    vec3 color=base*clamp(light,vec3(.65),vec3(1.4));
    if(kind<2){
        float fresnel=.06+.24*pow(1.0-abs(dot(normal,eye)),3.0);
        float glint=pow(max(dot(normal,normalize(wow_sun+eye)),0.0),96.0)*.4;
        color=mix(color,wow_fog,fresnel)+wow_diffuse*glint;
    }
    if(kind==2)color+=tex*vec3(1.4,.25,.015);
    float fog=clamp((distance(world_position,CAMERA_POSITION_WORLD)-wow_fog_start)/max(1.0,wow_fog_end-wow_fog_start),0.0,1.0);
    ALBEDO=mix(color,wow_fog,fog);
    float edge=smoothstep(0.02,.65,water_depth);ALPHA=edge*(kind>=2?.96:mix(.42,.92,d));
}
