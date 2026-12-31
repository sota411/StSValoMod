shader_type canvas_item;
render_mode unshaded, blend_add;

uniform float elapsed = 0.0;
uniform float intensity = 1.0;

float hash11(float p) {
    p = fract(p * 0.1031);
    p *= p + 33.33;
    p *= p + p;
    return fract(p);
}

// Fade-style swirling nightmare ink curl around the breaking seal.
float spiralCurl(vec2 p, float t, float speed, float arms) {
    float r = length(p);
    float a = atan(p.y, p.x);
    float wave = sin(a * arms + r * 18.0 - t * speed);
    return smoothstep(0.58, 0.98, wave) * exp(-r * 3.4);
}

// Diagonal razor slash cut across the shattered card.
float slash(vec2 p, float angle, float width, float progress) {
    float ca = cos(angle), sa = sin(angle);
    vec2 v = mat2(vec2(ca, sa), vec2(-sa, ca)) * p;
    float along = clamp(0.5 + v.x / 1.08, 0.0, 1.0);
    float taper = sin(along * 3.14159265);
    float tip = smoothstep(progress + 0.14, progress - 0.04, along);
    float core = exp(-abs(v.y) / max(0.002, width * taper));
    return core * taper * tip;
}

// Shattering chain cross stretching from corner to corner.
float sealChain(vec2 p, float angle, float burst) {
    float ca = cos(angle), sa = sin(angle);
    vec2 v = mat2(vec2(ca, sa), vec2(-sa, ca)) * p;
    float gap = smoothstep(0.0, 0.34, burst);
    float split = abs(v.x) - gap * 0.42;
    float links = abs(sin(v.x * 26.0)) * 0.015 + 0.011;
    float line = exp(-abs(v.y) / links) * smoothstep(0.0, 0.02, split) * smoothstep(0.46 + gap * 0.18, 0.12 + gap * 0.12, abs(v.x));
    return line;
}

void fragment() {
    float t = elapsed;
    vec2 p = UV - 0.5;
    float r = length(p);
    float a = atan(p.y, p.x);

    vec3 crimson = vec3(1.0, 0.07, 0.30);
    vec3 violet = vec3(0.60, 0.12, 1.0);
    vec3 cyan = vec3(0.06, 0.96, 1.0);
    vec3 white = vec3(1.0, 0.94, 0.97);

    // Phase timings (total ~0.82s).
    float charge = smoothstep(0.0, 0.14, t) * (1.0 - smoothstep(0.18, 0.30, t));
    float flash = exp(-abs(t - 0.19) * 28.0);
    float burst = max(0.0, t - 0.16);
    float fade = 1.0 - smoothstep(0.46, 0.82, t);

    // 1. Expanding + contracting cursed magic seal ring with segmented rune ticks.
    float ringR = mix(0.24, 0.145, smoothstep(0.0, 0.16, t)) + pow(burst * 1.45, 0.85) * 0.52;
    float ringWidth = mix(0.016, 0.008, smoothstep(0.16, 0.65, t));
    float ring = exp(-abs(r - ringR) / ringWidth);
    float runeTicks = step(0.32, sin(a * 14.0 + t * 8.0)) * exp(-abs(r - ringR * 0.84) / 0.010);

    // Secondary delayed electric-cyan shockwave ring.
    float ring2R = max(0.0, t - 0.21) * 0.92;
    float ring2 = exp(-abs(r - ring2R) / 0.015) * smoothstep(0.20, 0.26, t) * (1.0 - smoothstep(0.50, 0.80, t));

    // 2. Crossed nightmare chains that glow violently then snap open from the center!
    float snap = sealChain(p, 0.72, burst * 1.65) + sealChain(p, -0.72, burst * 1.65);
    float chainFade = smoothstep(0.0, 0.08, t) * (1.0 - smoothstep(0.24, 0.52, t));

    // 3. Swirling nightmare ink curls erupting outward.
    float curl = spiralCurl(p, t, 14.0, 5.0) * smoothstep(0.10, 0.24, t) * fade;

    // 4. Radial starburst rays shooting out from the card center.
    float raySeed = floor((a + 3.14159265) / 0.2618);
    float rnd = hash11(raySeed);
    float rayShape = pow(max(0.0, cos((a + 3.14159265) * 12.0 + rnd * 1.4)), 14.0);
    float rayLen = smoothstep(0.04 + burst * 0.45, 0.0, abs(r - (0.08 + burst * (0.65 + rnd * 0.45))));
    float rays = rayShape * rayLen * smoothstep(0.14, 0.22, t) * fade;

    // 5. Sharp dual diagonal slashes across the card (cyan + crimson).
    float slashProg = smoothstep(0.11, 0.27, t);
    float slashFade = 1.0 - smoothstep(0.26, 0.48, t);
    float s1 = slash(p, -0.58, 0.022, slashProg) * slashFade;
    float s2 = slash(p, 0.52, 0.015, smoothstep(0.15, 0.30, t)) * slashFade;

    // 6. Hot core burst right at impact (kept tight so slashes stay sharp).
    float core = exp(-r * r * (mix(28.0, 56.0, burst))) * (flash * 0.92 + charge * 0.36);

    vec3 col = vec3(0.0);
    col += mix(violet, crimson, 0.65) * (ring * 1.15 + runeTicks * 0.72) * fade;
    col += mix(crimson, cyan, 0.85) * ring2 * 1.35;
    col += mix(crimson, white, flash * 0.78) * snap * chainFade * 1.35;
    col += mix(violet, crimson, smoothstep(0.05, 0.35, r)) * curl * 0.85;
    col += mix(crimson, cyan, step(0.55, rnd)) * rays * 1.20;
    col += mix(crimson, white, 0.55) * s1 * 1.55;
    col += mix(cyan, white, 0.45) * s2 * 1.45;
    col += mix(crimson, white, 0.75) * core;

    col *= intensity;
    float alpha = clamp(max(max(col.r, col.g), col.b), 0.0, 1.0);
    COLOR = vec4(col, alpha);
}
