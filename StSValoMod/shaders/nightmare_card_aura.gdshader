shader_type canvas_item;
render_mode blend_add;

float hash21(vec2 p) {
    p = fract(p * vec2(127.1, 311.7));
    p += dot(p, p + 34.5);
    return fract(p.x * p.y);
}

float noise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(
        mix(hash21(i), hash21(i + vec2(1.0, 0.0)), f.x),
        mix(hash21(i + vec2(0.0, 1.0)), hash21(i + vec2(1.0, 1.0)), f.x),
        f.y
    );
}

float fbm(vec2 p) {
    float v = 0.0;
    float a = 0.5;
    for (int i = 0; i < 4; i++) {
        v += a * noise(p);
        p *= 2.04;
        a *= 0.5;
    }
    return v;
}

// Rounded rectangle SDF in UV space centered at (0.5, 0.5).
float roundRect(vec2 p, vec2 b, float r) {
    vec2 d = abs(p) - b + r;
    return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0) - r;
}

void fragment() {
    float t = TIME;
    vec2 p = UV - 0.5;
    // Card occupies inner ~80% of this aura TextureRect (380x510 over 300x422).
    float d = roundRect(p, vec2(0.39, 0.405), 0.045);

    // Rising nightmare flames / tendrils around the card border.
    vec2 flowUv = vec2(p.x * 7.0, p.y * 5.2 + t * 1.15);
    float f = fbm(flowUv + fbm(flowUv * 1.3 - vec2(0.0, t * 0.7)) * 0.9);
    float dist = max(d, 0.0);
    float flame = smoothstep(0.115 * (0.55 + 0.9 * f), 0.0, dist) * step(-0.025, d);
    float tightRim = exp(-dist * 42.0) * smoothstep(-0.015, 0.0, d);

    float pulse = 0.72 + 0.28 * sin(t * 3.4);
    float cyanWave = pow(max(0.0, sin(t * 1.7 + p.y * 5.0 - abs(p.x) * 4.0)), 8.0);

    vec3 crimson = vec3(1.0, 0.07, 0.30);
    vec3 violet = vec3(0.58, 0.12, 0.95);
    vec3 cyan = vec3(0.08, 0.92, 0.98);

    vec3 col = mix(violet, crimson, smoothstep(0.25, 0.72, f)) * flame * (0.78 * pulse);
    col += mix(crimson, vec3(1.0, 0.58, 0.78), 0.35) * tightRim * (0.85 * pulse);
    col += cyan * tightRim * cyanWave * 0.65;

    float alpha = clamp(flame * 0.78 + tightRim * 0.85, 0.0, 1.0);
    COLOR = vec4(col * alpha, alpha);
}
