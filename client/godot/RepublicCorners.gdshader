shader_type canvas_item;

uniform vec2 extent;
uniform float radius;
varying vec2 local_position;

void vertex() {
	local_position = VERTEX;
}

void fragment() {
	vec2 half_size = extent * 0.5;
	float r = min(radius, min(half_size.x, half_size.y));
	vec2 q = abs(local_position - half_size) - half_size + r;
	float distance_to_edge = length(max(q, vec2(0.0))) + min(max(q.x, q.y), 0.0) - r;
	float aa = max(0.001, fwidth(distance_to_edge) * 0.5);
	COLOR.a *= 1.0 - smoothstep(-aa, aa, distance_to_edge);
}
