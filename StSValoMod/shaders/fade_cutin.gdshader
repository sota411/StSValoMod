shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;
uniform float elapsed = 0.0;

// Tapered spirals and their fine inner contours share one polar coordinate.
float curl(vec2 v, float twist) {
    float r = length(v);
    float phase = atan(v.y, v.x + 0.00001) + twist * r;
    float band = abs(sin(phase * 0.5)) * r;
    float width = 0.006 + 0.045 * r * (1.0 + cos(phase + r * 11.0));
    float stroke = min(band - width, abs(band - width - 0.024) - 0.003);
    return (1.0 - smoothstep(0.0, 0.006, stroke)) * (1.0 - smoothstep(0.34, 0.53, r));
}

float nightmare(vec2 pos, float t) {
    pos.x += 0.18 * floor(pos.y);
    vec2 cell = floor(pos);
    vec2 v = fract(pos) - 0.5;
    float seed = dot(cell, vec2(4.35, 7.13));
    v.x *= sin(seed) > 0.0 ? -1.0 : 1.0;
    float angle = 0.65 * sin(seed * 3.6 + 0.45 * t);
    v = mat2(vec2(cos(angle), sin(angle)), vec2(-sin(angle), cos(angle))) * v;
    v.y += 0.06 * sin(seed + 4.0 * v.x + t * 2.0);
    float ink = curl(v - vec2(0.21, 0.18), 14.0 + sin(t * 4.0 + seed));
    ink += curl(v + vec2(0.23, 0.19), -17.0);
    ink += curl((v - vec2(0.25, -0.25)) * 2.1, 19.0);
    ink += curl((v + vec2(0.28, -0.26)) * 2.8, -22.0);

    // Eyes open behind the travelling wave. Other cells bare serrated teeth.
    float x = abs(v.x);
    float y = abs(v.y + v.x * 0.38);
    float lid = (0.125 - x * x * 1.52) * smoothstep(0.02, 0.37, t + 0.07 * sin(seed));
    float d = length(v);
    float glyph = 1.0 - smoothstep(0.006, 0.014, abs(y - lid));
    if (cos(seed) > -0.2) {
        glyph += (1.0 - smoothstep(0.067, 0.076, d)) * smoothstep(0.018, 0.025, d);
        glyph += 1.0 - smoothstep(0.002, 0.008, abs(d - 0.096));
    } else {
        float tooth = abs(fract(v.x * 19.0) - 0.5);
        glyph += smoothstep(lid - 0.082 + tooth * 0.17, lid - 0.072 + tooth * 0.17, y);
    }
    ink = mix(ink, glyph, smoothstep(-0.018, -0.01, lid - y));
    return clamp(ink, 0.0, 1.0) * (1.0 - smoothstep(0.39, 0.5, d));
}

void fragment() {
    float t = elapsed;
    vec2 q = UV - 0.5;
    vec2 p = q * vec2(1.0, SCREEN_PIXEL_SIZE.x / SCREEN_PIXEL_SIZE.y);
    float depth = 1.0 - UV.y;
    vec2 floor_uv = vec2(p.x * 3.3, -depth * 1.65) / (1.0 - depth * 0.38);
    floor_uv += 0.065 * sin(floor_uv.yx * 5.0 + vec2(t * 2.7, -t * 2.0));
    float ink = nightmare(floor_uv, t);
    float thread = sin(9.0 * floor_uv.y + 2.0 * sin(4.5 * floor_uv.x + t));
    ink += (1.0 - ink) * 0.65 * (1.0 - smoothstep(0.01, 0.065, abs(thread)));
    float front = t * 1.62 - depth - 0.16 * abs(q.x) + 0.04 * sin(20.0 * p.x + t * 7.0);
    float wave = exp(-6.0 * abs(front - 0.17));
    float cover = smoothstep(-0.34, 0.06, front) * smoothstep(0.0, 0.16, t);
    float opacity = cover * (0.67 + 0.26 * wave);
    vec3 ground = vec3(0.006, 0.016, 0.045) + ink * vec3(0.01, 0.92, 0.94) * (0.27 + 1.15 * wave);
    ground += vec3(0.0, 0.12, 0.15) * wave;

    // Composite the face above the wave, leaving the floor visible as the slit closes.
    float open = smoothstep(0.0, 0.15, t - 0.065 * p.x) * (1.0 - smoothstep(0.72, 0.96, t));
    float edge = 0.12 * open - abs(p.y + 0.058 * p.x);
    float slit = smoothstep(0.0, 0.003, edge);
    vec2 uv = vec2(0.5, 0.45) + p * vec2(1.0, 3.0) / (1.0 + 0.15 * t + 0.26 * exp(-15.0 * t));
    vec3 face = texture(TEXTURE, uv).rgb;
    float flash = exp(-17.0 * abs(t - 0.29));
    face += flash * (vec3(0.2, 0.76, 1.0) * exp(-20.0 * distance(uv, vec2(0.334, 0.44)))
                   + vec3(1.0, 0.53, 0.09) * exp(-20.0 * distance(uv, vec2(0.677, 0.44))));
    vec3 color = face * slit + vec3(1.0, 0.032, 0.15) * open * exp(-360.0 * abs(edge));
    float clear = smoothstep(0.93, 1.34, t + 0.16 * UV.y);
    color += ground * opacity * (1.0 - slit);
    COLOR = vec4(color, slit + opacity * (1.0 - slit)) * (1.0 - clear);
}
