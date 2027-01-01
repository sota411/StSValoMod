shader_type canvas_item;

uniform float start_x;
uniform bool nightmare = false;
uniform float decay_x = 0.0;
varying float local_x;

void vertex() {
    local_x = VERTEX.x;
}

void fragment() {
    if (nightmare && local_x >= start_x) {
        COLOR.rgb = texture(TEXTURE, UV).rgb * vec3(0.78, 0.27, 1.0);
    } else if (local_x < decay_x) {
        COLOR.rgb = texture(TEXTURE, UV).rgb * mix(vec3(0.40, 0.07, 0.78), vec3(1.0, 0.04, 0.25), local_x / decay_x);
    } else if (local_x >= start_x) {
        COLOR.rgb = texture(TEXTURE, UV).rgb * vec3(1.0, 0.79, 0.18);
    }
}
