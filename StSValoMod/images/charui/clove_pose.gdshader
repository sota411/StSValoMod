shader_type canvas_item;
uniform float strike = 0.0;
uniform float recoil = 0.0;
uniform float ult = 0.0;
uniform float spectral = 0.0;
uniform float ndy_mode = 0.0;

vec2 turn(vec2 p, vec2 pivot, float angle) {
    float c = cos(angle);
    float s = sin(angle);
    return pivot + mat2(vec2(c, s), vec2(-s, c)) * (p - pivot);
}

void vertex() {
    vec2 p = UV * vec2(587.0, 900.0);
    vec2 q = p;

    if (ndy_mode > 0.5) {
        // Suspended Death (Not Dead Yet) standing portrait: clove_ndy.png
        float hover = spectral > 0.0 ? sin(TIME * 3.1) * 7.5 * clamp(spectral, 0.0, 1.0) : 0.0;
        float breath = sin(TIME * 2.15);
        float upper = 1.0 - smoothstep(320.0, 560.0, p.y);
        float head = 1.0 - smoothstep(118.0, 215.0, p.y);
        float smoke_tip = smoothstep(330.0, 530.0, p.x) * (1.0 - smoothstep(260.0, 440.0, p.y));

        q = turn(q, vec2(265.0, 175.0), head * (0.045 * sin(TIME * 1.35) - 0.10 * ult + 0.11 * recoil));
        q = turn(q, vec2(260.0, 470.0), upper * (0.014 * breath + 0.12 * strike - 0.12 * recoil));
        q.y += smoke_tip * sin(TIME * 3.4 + p.x * 0.04) * (4.0 + 7.0 * clamp(spectral + ult, 0.0, 1.0));
        q.x += smoke_tip * cos(TIME * 2.6 + p.y * 0.03) * 3.0;

        q.y -= upper * (4.5 * breath + 11.0 * ult) + hover;
        q += (1.0 - smoothstep(420.0, 820.0, p.y)) *
             vec2(38.0 * strike - 30.0 * recoil, 18.0 * abs(strike) + 22.0 * recoil);
        VERTEX = (q - vec2(246.0, 892.0)) * 0.37;
    } else {
        // Normal floating crouch portrait: clove_full.png (bottom swirl anchored on ground)
        float air = 1.0 - smoothstep(555.0, 855.0, p.y);
        float bob = sin(TIME * 2.25) * 9.5 + sin(TIME * 1.15) * 3.5;
        float sway = cos(TIME * 1.45) * 4.5;

        // Cheeky slight head tilt (exclude the spectral shadow on the left side).
        float head_mask = (1.0 - smoothstep(138.0, 188.0, p.y)) * smoothstep(245.0, 290.0, p.x);
        q = turn(q, vec2(292.0, 148.0), head_mask * (0.045 * sin(TIME * 1.65) - 0.11 * ult + 0.10 * recoil));

        // Subtle tucked-pose tilt for Clove's airborne body.
        float body_mask = (1.0 - smoothstep(470.0, 620.0, p.y)) * smoothstep(175.0, 225.0, p.x);
        q = turn(q, vec2(305.0, 340.0), body_mask * (0.018 * sin(TIME * 1.8) + 0.11 * strike - 0.11 * recoil));

        // Trailing violet shadow figure behind Clove's shoulder drifts smoothly with slight phase lag.
        float shadow_mask = (1.0 - smoothstep(175.0, 240.0, p.x)) * (1.0 - smoothstep(320.0, 410.0, p.y));
        q.x += shadow_mask * (sin(TIME * 2.4 - p.y * 0.016) * 5.5 - 6.0 * ult);
        q.y += shadow_mask * (cos(TIME * 2.0 + p.x * 0.02) * 5.0 - 8.0 * ult);

        // Rising butterfly smoke ribbon between boots and ground swirl ripples softly.
        float plume_mask = smoothstep(340.0, 560.0, p.y) * (1.0 - smoothstep(795.0, 865.0, p.y)) * smoothstep(220.0, 330.0, p.x);
        float wave_t = (p.y - 340.0) * 0.016;
        q.x += plume_mask * sin(TIME * 3.1 - wave_t * 3.0) * (7.5 + 8.0 * ult);
        q.y += plume_mask * cos(TIME * 2.5 - wave_t * 2.0) * 3.5;

        // Fluttering butterflies near the base (above the grounded swirl ring).
        float base_flies = smoothstep(690.0, 760.0, p.y) * (1.0 - smoothstep(825.0, 865.0, p.y));
        q.y += base_flies * sin(TIME * 4.2 + p.x * 0.06) * 4.0;

        // Apply buoyant hover to everything above the swirl + combat strike / recoil / ult motion.
        q += air * vec2(sway + 42.0 * strike - 32.0 * recoil, -bob - 14.0 * ult + 18.0 * abs(strike) + 20.0 * recoil);
        VERTEX = (q - vec2(336.0, 888.0)) * 0.37;
    }
}

void fragment() {
    vec4 tex = texture(TEXTURE, UV);
    vec3 col = tex.rgb;
    float a = tex.a;

    // Gentle living shimmer along the smoke & shadow edges on normal pose too.
    if (ndy_mode <= 0.5 && a > 0.05) {
        float pulse_n = 0.5 + 0.5 * sin(TIME * 3.0 - UV.y * 10.0);
        float is_smoke = smoothstep(0.15, 0.45, tex.b - tex.g * 0.55) * (1.0 - smoothstep(0.85, 0.98, UV.y));
        col += vec3(0.08, 0.04, 0.14) * is_smoke * pulse_n * 0.35;
    }

    // Hit recoil flash (warm rose-red) & ULT surge (rose-magenta / violet).
    col += vec3(0.55, 0.10, 0.24) * recoil;
    col += vec3(0.62, 0.18, 0.58) * ult;

    // Spectral / Not Dead Yet state: cyan-violet ethereal aura, shimmering scan wave & ghost translucency.
    if (spectral > 0.0) {
        float s = clamp(spectral, 0.0, 1.0);
        float pulse = 0.5 + 0.5 * sin(TIME * 5.2 - UV.y * 9.0);
        float ripple = 0.5 + 0.5 * sin(UV.y * 34.0 - TIME * 7.5 + sin(UV.x * 18.0) * 1.6);
        vec3 cyan_aura = vec3(0.369, 0.918, 0.831);
        vec3 violet_aura = vec3(0.486, 0.227, 0.929);
        vec3 ghost_tint = mix(violet_aura, cyan_aura, 0.55 + 0.45 * pulse);

        vec2 px = TEXTURE_PIXEL_SIZE * 5.5;
        float a_min = min(
            min(texture(TEXTURE, UV + vec2(px.x, 0.0)).a, texture(TEXTURE, UV - vec2(px.x, 0.0)).a),
            min(texture(TEXTURE, UV + vec2(0.0, px.y)).a, texture(TEXTURE, UV - vec2(0.0, px.y)).a)
        );
        float rim = clamp((a - a_min) * 1.8, 0.0, 1.0);

        col = mix(col, col * vec3(0.76, 1.05, 1.12) + ghost_tint * 0.28, s * 0.65);
        col += cyan_aura * rim * s * (0.85 + 0.45 * pulse);
        col += mix(cyan_aura, vec3(0.925, 0.282, 0.600), ripple) * smoothstep(0.78, 0.99, ripple) * s * 0.16;
        a *= mix(1.0, 0.78 + 0.10 * pulse, s);
    }

    COLOR = vec4(col, a);
}
