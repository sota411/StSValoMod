shader_type canvas_item;
uniform bool centered_art;

void fragment() {
    // Cover the viewport at any aspect ratio so no side or vertical bars appear.
    float screen_aspect = SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x;
    float art_aspect = TEXTURE_PIXEL_SIZE.y / TEXTURE_PIXEL_SIZE.x;
    vec2 uv = SCREEN_UV;
    float aspect_ratio = screen_aspect / art_aspect;
    if (aspect_ratio > 1.0) {
        uv.y = 0.5 + (uv.y - 0.5) * art_aspect / screen_aspect;
    } else {
        float anchor = centered_art ? 0.5 : 0.25;
        uv.x = anchor + (uv.x - anchor) * aspect_ratio;
    }
    vec3 paint = texture(TEXTURE, uv).rgb;
    float light = 1.0 - smoothstep(0.30, 0.54, SCREEN_UV.x);
    vec2 edge = min(SCREEN_UV, 1.0 - SCREEN_UV);
    float rim = smoothstep(0.015, 0.17, min(edge.x * 1.7, edge.y));
    COLOR.rgb = mix(vec3(0.035, 0.045, 0.065), paint, (0.06 + 0.94 * light) * (0.10 + 0.90 * rim));
}
