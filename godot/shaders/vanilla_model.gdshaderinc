global uniform float wow_stream_time;
global uniform float wow_dungeon_light;
global uniform float wow_room_soft; // how far the light painted into a building is held back where it would burn out
#include "res://shaders/interior_cut.gdshaderinc"
#include "res://shaders/fx_light.gdshaderinc"
// Per-actor combat feedback (scripts/Vfx/ActorFeedback.cs): hit flash, status tint, death dissolve.
// Only character materials define FX_ACTOR, and every live actor owns its materials. Keep these
// ordinary uniforms: the Compatibility renderer has room for 256 meshes with instance uniforms,
// and any mesh past that draws with another actor's flash and tint.
#ifdef FX_ACTOR
uniform vec4 fx_state = vec4(0.0);   // x flash, y dissolve, z see-through
uniform vec4 fx_tint = vec4(0.0);    // rgb tint, a amount
uniform vec4 fx_edge = vec4(1.0, 0.45, 0.1, 1.0);
uniform float fx_boss_cut = 0.0;
#endif
uniform float stream_start = -1.0;
global uniform vec3 wow_ambient;
global uniform vec3 wow_diffuse;
global uniform vec3 wow_sun;
global uniform vec3 wow_fog;
global uniform float wow_fog_start;
global uniform float wow_fog_end;
uniform sampler2D albedo_texture : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec4 tint = vec4(1.0);
uniform bool use_vertex_color = false;
uniform bool unlit = false;
uniform int wmo_batch=0;
uniform int fog_policy = 0;
uniform bool unfogged=false;
uniform bool modulate2x = false;
uniform float cutoff = 0.5;
uniform float cut_height = 1000000.0;
uniform bool cut_limited = false;
uniform bool world_object = false;
uniform bool section_bridge = false;
uniform bool outdoor_prop = false;
uniform bool architecture_enabled = false;
uniform bool room_sections = false;
uniform bool room_managed = false;
uniform sampler2D architecture_state : filter_nearest, repeat_disable;
uniform mat4 cut_to_local;
uniform vec3 cut_min;
uniform vec3 cut_max;
varying vec3 world_normal;
varying vec3 world_position;
void vertex() {
    if(architecture_enabled && wow_cut_style==12) VERTEX.y+=texture(architecture_state,UV2).r*35.0;
    world_normal = normalize(MODEL_NORMAL_MATRIX * NORMAL);
    world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}
vec3 linear_from_gamma(vec3 v) { return mix(v / 12.92, pow((v + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), v)); }
void fragment() {
    if(wow_room_focus > -90000.0 && wow_cut_feet.w>0.5 && !wow_room_local && outdoor_prop && !wow_cut_bypass) discard;
    if(room_sections && wow_cut_style==6 && !wow_cut_bypass && texelFetch(architecture_state,ivec2(UV2),0).r>0.5) discard;
    if (stream_start >= 0.0) {
        float appear = clamp((wow_stream_time-stream_start)/0.4,0.0,1.0);
        float noise = fract(sin(dot(FRAGCOORD.xy,vec2(12.9898,78.233)))*43758.5453);
        if(noise>appear) discard;
    }
    vec3 cut_point=(cut_to_local*vec4(world_position,1.0)).xyz;
    bool inside_cut=!cut_limited||(cut_point.x>=cut_min.x&&cut_point.x<=cut_max.x&&cut_point.z>=cut_min.z&&cut_point.z<=cut_max.z);
    if(wow_cut_style==0 && !wow_cut_bypass && cut_height < 999999.0 && inside_cut && cut_roof(world_position, world_normal)) discard;
    if(wow_cut_style==0 && !wow_cut_bypass && world_object && cut_in_occupied_volume(world_position) && cut_roof(world_position,world_normal)) discard;
    // Some outdoor cliffs and trunks have incomplete collision meshes.
    // Clear only fragments on the view to the torso. Keep bridges intact.
    if((outdoor_prop || (world_object && !section_bridge)) && wow_cut_style==6 && !wow_cut_bypass && wow_cut_feet.w==0.0 && world_position.y>wow_cut_feet.y+0.7) {
        vec3 target=wow_cut_feet.xyz+vec3(0.0,1.25,0.0);
        vec3 sight=target-wow_cut_camera;
        float t=dot(world_position-wow_cut_camera,sight)/max(dot(sight,sight),0.0001);
        if(t>0.0 && t<1.0 && cut_outdoor_sight(distance(world_position,wow_cut_camera+sight*t),1.0-t,FRAGCOORD.xy)) discard;
    }
    if(wow_cut_style<7 && !wow_cut_bypass && world_object && !section_bridge && !(room_managed && wow_cut_style==6) && cut_sight(world_position,world_normal)) discard;
    if(architecture_enabled && ((wow_cut_style>=8 && wow_cut_style<=10)||wow_cut_style==14||wow_cut_style==15) && texture(architecture_state,UV2).r>0.5) discard;
    if(architecture_enabled && wow_cut_style==16) {
        float removed=texture(architecture_state,UV2).r;
        float grain=fract(sin(dot(floor(world_position*12.0),vec3(12.9898,78.233,37.719)))*43758.5453);
        if(removed>0.999 || (removed>0.001 && grain<removed))discard;
    }
    vec4 texel = texture(albedo_texture, UV) * tint;
    if (use_vertex_color && wmo_batch==0) texel *= COLOR;
    vec3 n = normalize(world_normal);
    vec3 light = wow_diffuse * max(dot(n, wow_sun), 0.0) + wow_ambient * mix(0.62, 1.0, n.y * 0.5 + 0.5);
    if(wmo_batch>0){light=wow_ambient+wow_diffuse*max(dot(n,wow_sun),0.0);vec3 baked=COLOR.rgb*2.0;float peak=max(baked.r,max(baked.g,baked.b));if(wow_room_soft>0.0&&peak>0.5){float soft=0.5+0.42*(1.0-exp(-(peak-0.5)*1.5));vec3 held=baked*(soft/peak);held=mix(held,vec3(dot(held,vec3(0.3,0.59,0.11))),0.22*smoothstep(0.5,1.6,peak));baked=mix(baked,held,wow_room_soft);}if(wmo_batch==1)light=mix(baked,light,COLOR.a);else if(wmo_batch==2)light=mix(baked,light+baked,COLOR.a);}
    vec3 lit = texel.rgb * (unlit ? vec3(1.0) : light);
    if (!unlit) lit += texel.rgb * fx_lighting(world_position, n);
#ifdef FX_ACTOR
    // Only carve the short sight line to the hero. A wing can cover the
    // camera while the rest of the boss remains opaque and targetable.
    if (fx_boss_cut > 0.5) {
        vec3 eye = normalize(CAMERA_POSITION_WORLD-world_position);
        float grazing = pow(1.0-clamp(abs(dot(n,eye)),0.0,1.0),3.0);
        lit += vec3(.21,.15,.11) * grazing + texel.rgb * .18;
    }
    if (fx_boss_cut > 0.5 && wow_cut_feet.w >= 0.0) {
        vec3 focus = wow_cut_feet.xyz + vec3(0.,.95,0.);
        vec3 ray = normalize(CAMERA_POSITION_WORLD - focus);
        vec3 offset = world_position - focus;
        float depth = dot(ray,offset);
        float radius = length(offset-ray*depth);
        if (depth > 0.05 && radius < 1.65) {
            float grain = fract(52.982 * fract(dot(floor(FRAGCOORD.xy),vec2(.06711,.00584))));
            if (grain > smoothstep(.76,1.65,radius)) discard;
        }
    }
    // Something huge between the camera and the hero: a fine grid of holes, so that one sees through it.
    if (fx_state.z > 0.0 && fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715)))) < fx_state.z) discard;
    if (fx_state.y > 0.0) {
        float grain = fx_noise3(world_position * 3.5) * 0.75 + fx_noise3(world_position * 11.0) * 0.25;
        if (grain < fx_state.y) discard;
        if (grain < fx_state.y + 0.06) lit += fx_edge.rgb * 3.5;
    }
    lit = mix(lit, lit * 0.6 + fx_tint.rgb, fx_tint.a);
    lit += vec3(fx_state.x);
    if(fx_boss_cut>.5 && fx_state.y<=0.){
        // Repeated additive fire layers also accumulate rim and hit light.
        // Compress their combined contribution while preserving the hue.
        float peak=max(lit.r,max(lit.g,lit.b));
        float over=max(peak-.64,0.);
        lit*=(min(peak,.64)+over/(1.+over*3.2))/max(peak,.001);
        if(fog_policy==1)lit*=.32;
    }
#endif
    float distance_to_camera = length(world_position - CAMERA_POSITION_WORLD);
    float fog = clamp((distance_to_camera-wow_fog_start)/max(1.0,wow_fog_end-wow_fog_start),0.0,1.0);
    // Blend-neutral fog keeps the black border of lamp/glow quads invisible.
    vec3 fog_target=fog_policy==1?vec3(0.0):fog_policy==2?vec3(1.0):fog_policy==3?vec3(.5):wow_fog;
    lit = mix(lit, fog_target, unfogged?0.0:fog);
    if(modulate2x)lit*=2.0;
#ifndef FX_ACTOR
    // Baked white stone, especially around titan machinery, can blow out
    // the floor before postprocessing. Roll highlights off together so
    // the original hue survives and there is headroom for cast light.
    if((wow_dungeon_light>.5 || room_sections || (wow_room_focus > -90000.0 && wow_cut_feet.w>0.5 && world_object)) && !modulate2x && fog_policy!=2){
        float peak=max(lit.r,max(lit.g,lit.b));
        float over=max(peak-.42,0.);
        float mapped=min(peak,.42)+over/(1.+over*2.85);
        lit*=mapped/max(peak,.001);
        if(fog_policy==1)lit*=.6;
    }
#endif
    lit = mix(lit, fog_policy==1?vec3(0.0):room_dark,room_shadow(world_position));
    ALBEDO = OUTPUT_IS_SRGB ? lit : linear_from_gamma(lit);
    if(architecture_enabled && (wow_cut_style==7||wow_cut_style==14)) {
        float id=floor(UV2.x*256.0)+floor(UV2.y*256.0)*256.0;
        ALBEDO=vec3(0.2)+0.8*fract(sin(vec3(id+1.0,id+7.0,id+31.0))*vec3(43758.5,22578.1,19642.3));
    }
    if(wow_cut_debug) ALBEDO=world_object&&cut_in_occupied_volume(world_position)?(cut_roof(world_position,world_normal)?vec3(1,0,1):vec3(0,1,0)):vec3(0);
