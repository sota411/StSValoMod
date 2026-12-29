shader_type canvas_item;

uniform vec3 cyan : source_color = vec3(0.22, 0.78, 1.0);
uniform vec3 gold : source_color = vec3(1.0, 0.84, 0.42);
uniform float speed = 2.2;

varying vec4 tint;

void vertex() {
    tint = COLOR;
}

void fragment() {
    vec4 src = texture(TEXTURE, UV);
    float lum = dot(src.rgb, vec3(0.299, 0.587, 0.114));
    float wave = 0.5 + 0.5 * sin((UV.x * 1.15 + UV.y * 1.65) * 6.283185 - TIME * speed);
    float shine = smoothstep(0.56, 1.0, wave);
    vec3 col = mix(cyan * (0.42 + 0.9 * lum), gold, shine * 0.55);
    col += gold * smoothstep(0.62, 1.0, lum) * (0.22 + 0.32 * wave);
    col += cyan * (0.12 * wave);
    COLOR = vec4(col * 1.12, src.a) * tint;
}
