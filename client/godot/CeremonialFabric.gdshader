shader_type canvas_item;

// Local coordinates keep the folds continuous across stripes, emblems and trim.
uniform vec2 extent;
uniform bool reverse_folds;
varying vec2 cloth;

void vertex() {
	cloth = VERTEX / max(extent, vec2(1.0));
}

void fragment() {
	float x = reverse_folds ? 1.0 - cloth.x : cloth.x;
	float y = cloth.y;
	float u = x + 0.014 * sin(6.0 * y + x * 4.0) * y;
	float fold = 6.283185 * (3.65 * u + 0.06 * sin(12.0 * u + y));
	float hem = 0.958 - 0.045 * x + 0.025 * sin(fold) + 0.017 * sin(9.0 * x);
	float edge = min(hem - y, min(x - 0.014 * y, 1.0 - x - 0.034 * y));
	edge = min(edge, y - 0.27 * pow(x, 1.55));
	float light = 0.83 + 0.16 * sin(fold) + 0.09 * cos(fold * 2.0 + 0.4);
	light *= 1.06 - 0.14 * y;
	vec3 gold = vec3(0.94, 0.69, 0.29);
	float trim = 1.0 - smoothstep(0.009, 0.013, edge);
	COLOR.rgb = mix(COLOR.rgb, gold, trim) * light + 0.07 * pow(max(sin(fold), 0.0), 8.0);
	COLOR.a *= smoothstep(0.0, 0.004, edge);
}
