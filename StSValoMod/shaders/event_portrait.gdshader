shader_type canvas_item;
uniform bool centered_art;

void fragment() {
    // Fit to visible height independently of the overscan of the portrait node.
    float screen_aspect = SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x;
    float art_aspect = TEXTURE_PIXEL_SIZE.y / TEXTURE_PIXEL_SIZE.x;
    vec2 uv = SCREEN_UV;
    uv.x = (centered_art ? 0.5 : 0.25) + (uv.x - 0.25) * screen_aspect / art_aspect;
    vec3 paint = texture(TEXTURE, uv).rgb;
    float light = 1.0 - smoothstep(0.30, 0.54, SCREEN_UV.x);
    vec2 edge = min(SCREEN_UV, 1.0 - SCREEN_UV);
    float rim = smoothstep(0.015, 0.17, min(edge.x * 1.7, edge.y));
    COLOR.rgb = mix(vec3(0.035, 0.045, 0.065), paint, (0.06 + 0.94 * light) * (0.10 + 0.90 * rim));
}
