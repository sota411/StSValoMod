shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;
uniform float elapsed = 0.0;
uniform sampler2D prowler : source_color, filter_linear, repeat_disable;

void fragment() {
    vec2 p = (UV - 0.5) * vec2(1.0, SCREEN_PIXEL_SIZE.x / SCREEN_PIXEL_SIZE.y);
    float t = elapsed;
    float open = smoothstep(0.0, 0.14, t - p.x * 0.08) * (1.0 - smoothstep(0.61, 0.84, t));
    float edge = 0.116 * open - abs(p.y + 0.07 * p.x);
    float mask = smoothstep(0.0, 0.003, edge);
    vec2 uv = vec2(0.5, 0.50) + p * vec2(1.0, 3.0) / (1.08 + 0.2 * t + 0.5 * exp(-16.0 * t));
    vec3 face = texture(TEXTURE, uv).rgb;
    float flash = exp(-18.0 * abs(t - 0.29));
    face += flash * vec3(0.21, 0.65, 1.0) * exp(-20.0 * distance(uv, vec2(0.30, 0.52)));
    face += flash * vec3(1.0, 0.51, 0.1) * exp(-20.0 * distance(uv, vec2(0.70, 0.52)));
    for (int i = 0; i < 2; i++) {
        vec2 q = vec2(p.x - (t - 0.38 - float(i) * 0.13) * 2.8, p.y + 0.085 - 0.16 * float(i));
        vec2 coord = q * vec2(2.8, 4.5) + 0.5;
        vec3 hound = texture(prowler, coord).rgb;
        float silhouette = 1.0 - smoothstep(0.09, 0.25, max(hound.r, hound.b));
        face = mix(face, vec3(0.016, 0.01, 0.05), silhouette * (1.0 - smoothstep(0.32, 0.5, length(coord - 0.5))));
    }
    float slash = exp(-460.0 * abs(edge) - 3.0 * abs(p.x - 3.1*t + 0.9));
    COLOR = vec4(face * mask + vec3(2.8, 0.03, 0.18) * open * slash, mask);
}
