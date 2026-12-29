shader_type canvas_item;

uniform float opening = 0.0;

void fragment() {
    // Follow the angle of the streak through the left iris.
    float distance_to_cut = abs(UV.y - 0.57 + (UV.x - 0.44) * 0.29);
    float edge = opening * 0.62 - distance_to_cut;
    float gleam = 1.0 - smoothstep(0.0, 0.08, edge);
    COLOR.rgb = mix(COLOR.rgb, vec3(0.76, 1.0, 1.0), gleam);
    COLOR.a *= smoothstep(0.0, 0.006, edge);
}
