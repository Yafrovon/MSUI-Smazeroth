shader_type spatial;
render_mode unshaded, fog_disabled, depth_draw_never, depth_test_disabled, cull_disabled, blend_mix;
uniform sampler2D scene_texture:hint_screen_texture,filter_linear_mipmap,repeat_disable;
uniform sampler2D depth_texture:hint_depth_texture,filter_nearest,repeat_disable;
uniform float bands=18.0; uniform float band_strength=.3; uniform float detail=1.0;
uniform float ink=.1; uniform float ink_threshold=.19; uniform float silhouette=.22;
uniform float depth_fade=.35; uniform float calm_start=60.0; uniform float calm_end=240.0;
uniform float saturation=1.07; uniform float lift=1.01; uniform float contrast=.18;
uniform float warmth=.08; uniform float grain=0.0; uniform float dither=.04; uniform float canvas_height=1440.0;
const vec3 LUMA=vec3(.2126,.7152,.0722);
float luminance(vec3 c){return dot(c,LUMA);}
float noise(vec2 p){return fract(sin(dot(p,vec2(12.9898,78.233)))*43758.5453);}
float view_depth(vec2 uv,mat4 inv){float d=texture(depth_texture,uv).r;
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
vec3 ndc=vec3(uv,d)*2.0-1.0;
#else
vec3 ndc=vec3(uv*2.0-1.0,d);
#endif
vec4 v=inv*vec4(ndc,1.0);return -v.z/v.w;}
void vertex(){POSITION=vec4(VERTEX.xy,1.0,1.0);}
void fragment(){
    vec2 pixel=1.0/VIEWPORT_SIZE;vec2 uv=SCREEN_UV;if(canvas_height>0.0&&canvas_height<VIEWPORT_SIZE.y){vec2 resolution=vec2(canvas_height*VIEWPORT_SIZE.x/VIEWPORT_SIZE.y,canvas_height);uv=(floor(uv*resolution)+.5)/resolution;pixel=1.0/resolution;}
    vec3 source=textureLod(scene_texture,uv,0.0).rgb;vec3 low=textureLod(scene_texture,uv,2.4).rgb;vec3 residual=source-low;
    float z=view_depth(uv,INV_PROJECTION_MATRIX);float calm=1.0-depth_fade*smoothstep(calm_start,max(calm_end,calm_start+1.0),z);
    float lo=luminance(low);float curved=lo*lo*(3.0-2.0*lo);lo=mix(lo,curved,contrast);
    float intervals=max(1.0,round(bands)-1.0);float energy=length(residual);float jitter=(noise(floor(uv/pixel))-.5)*dither/intervals*calm*(1.0-smoothstep(.02,.12,energy));
    float quantized=floor(clamp(lo+jitter,0.0,1.0)*intervals+.5)/intervals;float value=mix(lo,quantized,band_strength);
    float gain=min(detail,1.0)+max(detail-1.0,0.0)*(1.0-smoothstep(.06,.22,energy));vec3 color=low+vec3(value-luminance(low))+residual*gain;
    float lum=luminance(color);color=mix(vec3(lum),color,saturation);color=mix(color,color*mix(vec3(.86,.94,1.14),vec3(1.08,1.02,.90),smoothstep(.15,.75,lum)),warmth);
    vec2 dx=vec2(pixel.x,0),dy=vec2(0,pixel.y);float gx=luminance(textureLod(scene_texture,uv+dx,1.0).rgb)-luminance(textureLod(scene_texture,uv-dx,1.0).rgb);float gy=luminance(textureLod(scene_texture,uv+dy,1.0).rgb)-luminance(textureLod(scene_texture,uv-dy,1.0).rgb);
    float line=smoothstep(ink_threshold,ink_threshold+.14,length(vec2(gx,gy)))*ink;
    float zx=view_depth(uv+dx,INV_PROJECTION_MATRIX);float zy=view_depth(uv+dy,INV_PROJECTION_MATRIX);float edge=max(abs(zx-z),abs(zy-z))/max(1.0,z);line=max(line,smoothstep(.004,.025,edge)*silhouette);
    color*=1.0-clamp(line*calm,0.0,.85);color=pow(max(color,vec3(0.0)),vec3(1.0/lift));color+=(noise(floor(uv/pixel)+vec2(41.0))-.5)*grain*.055*calm;
    ALBEDO=clamp(color,vec3(0.0),vec3(1.0));ALPHA=1.0;
}
