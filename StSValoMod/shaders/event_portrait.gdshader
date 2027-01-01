shader_type canvas_item;
uniform bool centered_art;

void fragment() {
    vec2 uv = UV;
    if (centered_art) {
        uv.x = clamp(0.5 + (uv.x - 0.26) * 1.65, 0.0, 1.0);
    }
    vec3 paint = texture(TEXTURE, uv).rgb;
    float light = 1.0 - smoothstep(0.30, 0.54, UV.x);
    vec2 edge = min(SCREEN_UV, 1.0 - SCREEN_UV);
    float rim = smoothstep(0.015, 0.17, min(edge.x * 1.7, edge.y));
    COLOR.rgb = mix(vec3(0.035, 0.045, 0.065), mix(texture(TEXTURE, UV).rgb * 0.095, paint, light), 0.10 + 0.90 * rim);
}
