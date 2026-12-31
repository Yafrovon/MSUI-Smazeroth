// Vanilla ADT terrain splat: up to four tilesets blended by the chunk's MCAL
// alpha maps, darkened by the artists' baked MCSH shadow mask.
//
// UV  = chunk-local 0..1 (tiles the tileset eight times per 33-yard chunk,
//       exactly as the real client does).
// UV2 = this chunk's cell in the region alpha atlas (R/G/B = layers 1..3,
//       A = shadow).
shader_type spatial;
render_mode cull_back, depth_draw_opaque;

uniform sampler2D layer0 : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D layer1 : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D layer2 : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D layer3 : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D alpha_atlas : hint_default_black, filter_linear, repeat_disable;
uniform int layer_count = 1;
uniform float tiling = 8.0;
uniform float shadow_strength = 0.45;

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

    ALBEDO = albedo;
    ROUGHNESS = 1.0;
    METALLIC = 0.0;
    SPECULAR = 0.05;
}
