// fx_surface for marks left in the floor (fractures, char). Premultiplied blending lets one pass darken
// the ground and add ember light; purely additive marks read as pale paint on bright terrain.
shader_type spatial;
render_mode unshaded, blend_premul_alpha, cull_disabled, depth_draw_never, fog_disabled, shadows_disabled;
#define FX_GROUND
#include "res://shaders/vfx/fx_surface.gdshaderinc"
