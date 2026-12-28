shader_type canvas_item;
// The PlayStation showed 32 steps of red, green and blue, and hid the edges between them with a fixed pattern of dots.
const float pattern[16] = float[](0., 8., 2., 10., 12., 4., 14., 6., 3., 11., 1., 9., 15., 7., 13., 5.);
void fragment() {
	ivec2 cell = ivec2(UV / TEXTURE_PIXEL_SIZE);
	vec3 c = texture(TEXTURE, UV).rgb;
	float dot_ = (pattern[(cell.y & 3) * 4 + (cell.x & 3)] + .5) / 16.;
	COLOR = vec4(floor(c * 31. + dot_) / 31., 1.);
}
