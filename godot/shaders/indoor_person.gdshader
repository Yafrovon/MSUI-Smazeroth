shader_type canvas_item;
// Somebody inside a building. The picture of the storey comes with a second one that tells how high each pixel is. With that the pixel's
// distance from the camera is known, so a wall, a shelf or a table in front covers the person, pixel by pixel.
uniform sampler2D high : filter_nearest, repeat_disable;
uniform vec2 corner;      // of the picture, in pixels of the map
uniform vec2 size;
uniform float low;        // the lowest floor, in yards
uniform vec2 feet;        // how far south, in pixels, and how high, in yards
uniform float ghost = 0.0; // the hero still shows a little
varying vec2 at;
void vertex() { at = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy; }
void fragment() {
	COLOR = texture(TEXTURE, UV);
	vec2 q = (at - corner) / size;
	if (all(greaterThanEqual(q, vec2(0.0))) && all(lessThan(q, vec2(1.0)))) {
		float h = textureLod(high, q, 0.0).r * 255.0;
		if (h > 0.5) {
			float y = low + (h - 25.0) / 12.0;
			if (y > feet.y + 0.4 && at.y + y * 1.1106 * 16.0 > feet.x + 7.0) COLOR = vec4(COLOR.rgb * 0.25 + vec3(0.12, 0.14, 0.24), COLOR.a * ghost * mod(floor(at.x) + floor(at.y), 2.0));
		}
	}
}
