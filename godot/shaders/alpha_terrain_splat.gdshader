// Vanilla ADT terrain splat: up to four tilesets blended by the chunk's MCAL
// alpha maps, darkened by the artists' baked MCSH shadow mask.
//
// UV  = chunk-local 0..1 (tiles the tileset eight times per 33-yard chunk,
//       exactly as the real client does).
// UV2 = this chunk's cell in the region alpha atlas (R/G/B = layers 1..3,
//       A = shadow).
shader_type spatial;
render_mode unshaded, fog_disabled, cull_back, depth_draw_opaque;
#include "res://shaders/interior_cut.gdshaderinc"
#include "res://shaders/fx_light.gdshaderinc"

uniform sampler2D layer0 : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D layer1 : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D layer2 : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D layer3 : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D alpha_atlas : hint_default_black, filter_linear, repeat_disable;
uniform int layer_count = 1;
uniform float tiling = 8.0;
uniform float shadow_strength = 0.3;

global uniform vec3 wow_ambient;
global uniform vec3 wow_diffuse;
global uniform vec3 wow_sun;
global uniform vec3 wow_fog;
global uniform float wow_fog_start;
global uniform float wow_fog_end;
varying vec3 world_normal;
varying vec3 world_position;
void vertex() { world_normal = normalize(MODEL_NORMAL_MATRIX * NORMAL); world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
vec3 linear_from_gamma(vec3 v) { return mix(v / 12.92, pow((v + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), v)); }
// The mask of this chunk alone. R, G and B stand for other tilesets in every
// chunk, so the filter must never mix two cells: that painted a thin line of a
// wrong tileset along the edges of the chunks. UV says where in the chunk we
// are, which keeps the cell right even on its very edge.
vec4 chunk_mask(vec2 local, vec2 atlas_uv) {
    vec2 cells = vec2(textureSize(alpha_atlas, 0)) / 64.0;
    vec2 cell = round(atlas_uv * cells - local);
    return textureLod(alpha_atlas, (cell + clamp(local, vec2(0.5 / 64.0), vec2(63.5 / 64.0))) / cells, 0.0);
}
void fragment() {
    if (!wow_cut_bypass && wow_cut_feet.w > -0.5) {
        // A hillside above a buried room projects in front of it even
        // outside the building footprint. Trace it to the occupied floor
        // before testing the room boundary. Keep terrain-backed huts intact.
        if (wow_cut_feet.w > 0.5 && wow_room_floor && world_position.y > wow_room_focus+0.35) {
            vec3 to_ground = world_position-wow_cut_camera;
            if (to_ground.y < -0.001) {
                vec3 projected = wow_cut_camera+to_ground*((wow_room_focus-wow_cut_camera.y)/to_ground.y);
                if (cut_in_occupied_volume(projected)) discard;
            }
        }
        if (wow_cut_feet.w > 1.5 && cut_in_occupied_volume(world_position) && cut_roof(world_position, world_normal)) discard;
        // A hillside can hide an occupied room even when the terrain sample
        // directly under the player is low. Open just the view to the actor.
        vec3 chest = wow_cut_feet.xyz + vec3(0.0, 1.0, 0.0);
        vec3 axis = wow_cut_camera - chest;
        vec3 offset = world_position - chest;
        float t = dot(offset, axis) / max(dot(axis, axis), 0.0001);
        if (world_position.y > wow_cut_feet.y + 0.35 && t > 0.0 && t < 1.0) {
            float radius = length(offset - axis * t);
            if (wow_cut_feet.w == 0.0 ? cut_outdoor_sight(radius, t, FRAGCOORD.xy) : radius < mix(2.4, 3.5, t)) discard;
        }
    }
    vec2 tile_uv = UV * tiling;
    vec4 mask = chunk_mask(UV, UV2);

    vec3 albedo = texture(layer0, tile_uv).rgb;
    if (layer_count > 1) {
        albedo = mix(albedo, texture(layer1, tile_uv).rgb, mask.r);
    }
    if (layer_count > 2) {
        albedo = mix(albedo, texture(layer2, tile_uv).rgb, mask.g);
    }
    if (layer_count > 3) {
        albedo = mix(albedo, texture(layer3, tile_uv).rgb, mask.b);
    }

    albedo *= 1.0 - shadow_strength * mask.a;

    vec3 n = normalize(world_normal);
    vec3 light = wow_diffuse * max(dot(n, wow_sun), 0.0) + wow_ambient * mix(0.62, 1.0, n.y * 0.5 + 0.5);
    vec3 lit = albedo * light;
    lit += albedo * fx_lighting(world_position, n);
    float fog = clamp((length(world_position - CAMERA_POSITION_WORLD) - wow_fog_start) / max(wow_fog_end-wow_fog_start,1.0),0.0,1.0);
    lit = mix(lit, wow_fog, fog);
    lit = mix(lit,room_dark,room_shadow(world_position));
    ALBEDO = OUTPUT_IS_SRGB ? lit : linear_from_gamma(lit);
    if(wow_cut_debug) ALBEDO=wow_cut_feet.w>1.5&&cut_in_occupied_volume(world_position)?(cut_roof(world_position,world_normal)?vec3(1,0,1):vec3(0,1,0)):vec3(0);
    ROUGHNESS = 1.0;
    METALLIC = 0.0;
    SPECULAR = 0.05;
}
