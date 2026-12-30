shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;
uniform float elapsed = 0.0;

void fragment() {
    float t = elapsed;
    vec2 q = UV - 0.5;
    vec2 p = q * vec2(1.0, SCREEN_PIXEL_SIZE.x / SCREEN_PIXEL_SIZE.y);
    vec3 blood = vec3(1.0, 0.032, 0.15);
    // The eye slit opens before the tendrils race across the viewport.
    float open = smoothstep(0.0, 0.15, t - 0.065 * p.x);
    float edge = 0.12 * open - abs(p.y + 0.058 * p.x);
    float slit = smoothstep(0.0, 0.003, edge);
    vec2 uv = vec2(0.5, 0.45) + p * vec2(1.0, 3.0) / (1.0 + 0.15 * t + 0.26 * exp(-15.0 * t));
    vec3 face = texture(TEXTURE, uv).rgb;
    float flash = exp(-17.0 * abs(t - 0.29));
    face += flash * (vec3(0.2, 0.76, 1.0) * exp(-20.0 * distance(uv, vec2(0.334, 0.44)))
                   + vec3(1.0, 0.53, 0.09) * exp(-20.0 * distance(uv, vec2(0.677, 0.44))));
    vec3 color = face * slit + blood * open * exp(-360.0 * abs(edge));

    // Use screen-relative distance for coverage even on ultrawide screens.
    float r = length(q);
    float a = atan(q.y, q.x + 0.00001);
    float bend = a + 0.17 * sin(9.0 * r - t * 7.0 + sin(5.0 * a)) + r * 0.6;
    float veins = sin(19.0 * bend) + 0.52 * sin(33.0 * bend + 5.0 * r) + 0.24 * sin(71.0 * bend);
    float front = (t - 0.34) * 1.86 - r + 0.105 * veins;
    float flood = smoothstep(-0.045, 0.012, front);
    vec3 curse = vec3(0.024, 0.006, 0.058) + vec3(0.105, 0.033, 0.175) * smoothstep(-1.2, 1.5, veins);
    curse += blood * (exp(-65.0 * abs(front)) + 0.55 * exp(-16.0 * abs(veins - 1.16)));
    color = mix(color, curse, flood);
    float clear = smoothstep(0.88, 1.33, t + 0.09 * r + 0.035 * veins);
    COLOR = vec4(color, max(slit, flood)) * (1.0 - clear);
}
