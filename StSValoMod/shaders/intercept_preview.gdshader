shader_type canvas_item;

uniform float start_x;
varying float local_x;

void vertex() {
    local_x = VERTEX.x;
}

void fragment() {
    if (local_x >= start_x) {
        COLOR.rgb = texture(TEXTURE, UV).rgb * vec3(1.0, 0.79, 0.18);
    }
}
