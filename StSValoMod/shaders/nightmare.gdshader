shader_type canvas_item;

uniform bool portrait = false;

void fragment() {
    vec3 ink = vec3(0.055, 0.012, 0.09);
    vec3 ember = vec3(1.0, 0.075, 0.27);
    if (portrait) {
        // Two hanging chains with alternating broad links and narrow connectors.
        vec2 p = vec2(min(UV.x, 1.0 - UV.x), UV.y * 0.76);
        p.x -= 0.055 + 0.32 * pow(1.0 - UV.y, 3.0) + 0.16 * UV.y * UV.y;
        float y = mod(p.y + 0.06, 0.12) - 0.06;
        float ring = abs(length(vec2(p.x, max(abs(y) - 0.019, 0.0))) - 0.029);
        float bar = length(vec2(p.x, max(0.034 - abs(y), 0.0)));
        float d = min(ring, bar);
        vec3 steel = mix(vec3(0.21, 0.09, 0.29), vec3(0.98, 0.69, 0.81),
                         smoothstep(0.003, 0.012, d) * 0.84);
        vec3 link = mix(steel, ink, smoothstep(0.011, 0.016, d));
        COLOR.rgb = mix(link, COLOR.rgb + ember * 0.65 * exp(-32.0 * d), smoothstep(0.019, 0.024, d));
    } else {
        float value = dot(COLOR.rgb, vec3(0.3, 0.59, 0.11));
        COLOR.rgb = mix(ink, ember, smoothstep(0.17, 0.66, value)) + value * vec3(0.18, 0.08, 0.24);
    }
}
