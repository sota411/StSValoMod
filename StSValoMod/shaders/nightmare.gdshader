shader_type canvas_item;

uniform bool portrait = false;
uniform bool banner = false;
uniform bool ancient = false;

float hash21(vec2 p) {
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

float noise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = hash21(i);
    float b = hash21(i + vec2(1.0, 0.0));
    float c = hash21(i + vec2(0.0, 1.0));
    float d = hash21(i + vec2(1.0, 1.0));
    return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

float fbm(vec2 p) {
    float v = 0.0;
    float a = 0.5;
    for (int i = 0; i < 4; i++) {
        v += a * noise(p);
        p *= 2.07;
        a *= 0.5;
    }
    return v;
}

// Signed distance to a beveled heavy chain along a curve coordinate (across, along).
vec2 chainLink(vec2 p, float pitch, float linkLen, float linkRad) {
    float cell = floor((p.y + pitch * 0.5) / pitch);
    float y = mod(p.y + pitch * 0.5, pitch) - pitch * 0.5;
    // Alternate front-facing open rings and edge-on solid bars.
    float even = mod(cell, 2.0);
    float ring = abs(length(vec2(p.x, max(abs(y) - linkLen, 0.0))) - linkRad);
    float bar = length(vec2(p.x * 1.15, max(abs(y) - linkLen * 1.32, 0.0)));
    float d = mix(ring, bar, step(0.5, even));
    // Slight ridge highlight for metallic feel.
    float bevel = mix(
        1.0 - smoothstep(0.0, 0.011, d),
        1.0 - smoothstep(0.0, 0.013, bar),
        step(0.5, even)
    );
    return vec2(d, bevel);
}

// Sharp eye slit tucked into the dark border.
float cursedEye(vec2 p, vec2 center, float angle, float open) {
    vec2 v = p - center;
    float ca = cos(angle), sa = sin(angle);
    v = mat2(vec2(ca, sa), vec2(-sa, ca)) * v;
    float x = abs(v.x) * 1.0;
    float lid = max(0.0, 0.022 * open - x * x * 10.0);
    float shape = 1.0 - smoothstep(0.002, 0.007, abs(v.y) - lid);
    float pupil = 1.0 - smoothstep(0.004, 0.010, length(vec2(v.x * 1.6, v.y)));
    return clamp(shape * (0.85 + 0.5 * pupil), 0.0, 1.0);
}

void fragment() {
    float t = TIME;
    vec3 ink = vec3(0.045, 0.008, 0.085);
    vec3 plum = vec3(0.21, 0.035, 0.25);
    vec3 ember = vec3(1.0, 0.085, 0.30);
    vec3 magenta = vec3(0.92, 0.22, 0.88);
    vec3 cyan = vec3(0.08, 0.94, 0.98);

    vec4 src = texture(TEXTURE, UV);

    if (banner) {
        // Unified blackened-crimson cursed ribbon so the title banner matches the frame.
        float lum = dot(src.rgb, vec3(0.299, 0.587, 0.114));
        float wave = 0.5 + 0.5 * sin(t * 2.6 - abs(UV.x - 0.5) * 8.0);
        float edgeMask = smoothstep(0.02, 0.14, src.a) * (1.0 - smoothstep(0.28, 0.65, lum));
        vec3 base = mix(ink * 1.2, plum * 1.35, smoothstep(0.18, 0.68, lum));
        float trim = smoothstep(0.58, 0.86, lum);
        vec3 col = mix(base, ember * (0.78 + 0.36 * wave), trim * 0.72);
        col += magenta * smoothstep(0.84, 1.0, lum) * (0.35 + 0.25 * wave);
        col += ember * edgeMask * 0.18 * wave;
        COLOR = vec4(col, COLOR.a);
    } else if (portrait) {
        vec2 uv = UV;
        float sway = sin(t * 1.7 + uv.y * 4.5) * 0.007 * (1.0 - uv.y * 0.45);
        float pulse = 0.68 + 0.32 * sin(t * 3.1);
        float cyanSweep = pow(max(0.0, sin(t * 1.35 - uv.y * 4.2 + abs(uv.x - 0.5) * 3.0)), 6.0);

        // Creeping dark nightmare ink tendrils around the portrait perimeter.
        vec2 center = uv - vec2(0.5, 0.52);
        float edgeDist = max(abs(center.x) * 1.85, abs(center.y) * 1.9);
        float n1 = fbm(uv * vec2(6.5, 5.2) + vec2(t * 0.22, -t * 0.35));
        float n2 = fbm(uv * vec2(11.0, 9.0) + vec2(-t * 0.30, t * 0.24));
        float tendril = smoothstep(0.60, 1.06, edgeDist + (n1 - 0.38) * 0.56);
        float wisp = smoothstep(0.50, 0.90, edgeDist + n2 * 0.48 - 0.12) * (1.0 - tendril * 0.4);

        vec3 col = src.rgb;
        // Darken outer rim and tint with bruised violet so the chains pop violently.
        col = mix(col, mix(ink, plum * 0.95, n2), tendril * 0.86);
        col += mix(ember, magenta, n1) * wisp * (0.28 + 0.22 * pulse);

        // Symmetrical outer hanging chains (thick, fierce, anchored high at the corners).
        float mx = min(uv.x, 1.0 - uv.x);
        float curveA = 0.045 + 0.28 * pow(1.0 - uv.y, 2.55) + 0.115 * uv.y * uv.y + sway;
        vec2 pA = vec2(mx - curveA, uv.y * (ancient ? 0.98 : 0.88));
        vec2 linkA = chainLink(pA, 0.105, 0.020, 0.029);

        // Secondary diagonal taut chains crossing near the upper corners for layered depth.
        vec2 pB = vec2((mx - 0.04) * 0.78 - (uv.y - 0.18) * 0.52, (mx - 0.04) * 0.52 + (uv.y - 0.18) * 0.78);
        vec2 linkB = chainLink(pB, 0.095, 0.017, 0.023);
        float maskB = smoothstep(0.46, 0.34, uv.y) * smoothstep(0.0, 0.06, mx);
        float dB = mix(1.0, linkB.x, maskB);

        // Crisp dark outline + crimson-violet metallic links + rim glint.
        float glowA = exp(-28.0 * max(linkA.x, 0.0));
        float glowB = exp(-34.0 * max(dB, 0.0)) * maskB;
        float glow = max(glowA, glowB * 0.85);
        col += mix(ember, cyan, cyanSweep * 0.55) * glow * (0.58 + 0.34 * pulse);

        // Draw secondary crossed chain first (behind main chains) in dark forged iron.
        vec3 metalB = mix(vec3(0.08, 0.025, 0.12), vec3(0.56, 0.22, 0.42), smoothstep(0.002, 0.011, dB) * 0.85);
        vec3 steelB = mix(metalB, ink, smoothstep(0.010, 0.016, dB));
        float alphaB = (1.0 - smoothstep(0.015, 0.021, dB)) * maskB;
        col = mix(col, steelB, alphaB * 0.94);

        // Draw primary heavy chains on top: dark obsidian-iron core with sharp crimson-rose edge bevels.
        float shine = smoothstep(0.52, 0.97, sin(uv.y * 18.0 - t * 3.8 + mx * 6.0) * 0.5 + 0.5);
        vec3 steelA = mix(vec3(0.075, 0.022, 0.125), vec3(0.62, 0.24, 0.44), smoothstep(0.002, 0.012, linkA.x) * 0.92);
        steelA += vec3(1.0, 0.62, 0.82) * linkA.y * (0.16 + 0.42 * shine);
        steelA += ember * smoothstep(0.005, 0.014, linkA.x) * 0.46 * pulse;
        steelA = mix(steelA, ink, smoothstep(0.013, 0.019, linkA.x));
        float alphaA = 1.0 - smoothstep(0.019, 0.025, linkA.x);
        col = mix(col, steelA, alphaA);

        // Tiny glowing rune embers drifting upward along both edges.
        vec2 emberUv = vec2(mx * 9.0, (uv.y + t * 0.16) * 7.5);
        vec2 eCell = floor(emberUv);
        vec2 eFrac = fract(emberUv) - 0.5;
        float rnd = hash21(eCell);
        float speck = (1.0 - smoothstep(0.04, 0.16, length(eFrac - vec2((rnd - 0.5) * 0.55, (fract(rnd * 7.3) - 0.5) * 0.55))))
            * step(0.68, rnd) * smoothstep(0.38, 0.04, mx);
        vec3 sparkCol = rnd > 0.88 ? cyan : ember;
        col += sparkCol * speck * (0.85 + 0.45 * sin(t * 7.0 + rnd * 20.0));

        // Subtle menacing eye slits gleaming in the upper corners.
        float blink = 0.78 + 0.22 * sin(t * 2.2 + 0.6);
        float eyeL = cursedEye(uv, vec2(0.115, ancient ? 0.13 : 0.15), 0.34, blink);
        float eyeR = cursedEye(uv, vec2(0.885, ancient ? 0.13 : 0.15), -0.34, blink);
        float eyes = max(eyeL, eyeR);
        col += mix(ember, cyan, 0.25) * eyes * (0.88 + 0.35 * pulse);

        COLOR = vec4(col, COLOR.a);
    } else {
        // Card frame: obsidian-violet iron with living crimson veins & cyan nightmare pulse.
        float value = dot(src.rgb, vec3(0.3, 0.59, 0.11));
        vec2 c = UV - 0.5;
        float border = smoothstep(0.28, 0.48, max(abs(c.x), abs(c.y)));
        float veinNoise = fbm(UV * 12.0 + vec2(t * 0.32, -t * 0.26));
        float veins = smoothstep(0.47, 0.52, veinNoise) * (1.0 - smoothstep(0.52, 0.59, veinNoise));
        float wave = 0.5 + 0.5 * sin(t * 3.2 - (UV.x * 3.0 + UV.y * 5.0));
        float cyanGlint = pow(max(0.0, sin(t * 1.8 - (UV.x * 4.5 - UV.y * 6.0))), 10.0);

        // Rim glow along the card silhouette (outer frame alpha transition).
        float rim = smoothstep(0.22, 0.70, value);
        vec3 base = mix(ink, mix(plum, ember, 0.58 + 0.30 * wave), smoothstep(0.15, 0.66, value));
        // Keep interior description field dark & crisp while boosting the outer border.
        float edgeLift = border * (0.35 + 0.65 * rim);
        vec3 col = base + value * vec3(0.20, 0.06, 0.28);
        col += ember * veins * (0.55 + 0.85 * edgeLift) * (0.68 + 0.50 * wave);
        col += mix(magenta, cyan, cyanGlint) * rim * (0.28 + 0.52 * edgeLift) * (0.45 + 0.55 * wave);
        col += vec3(1.0, 0.55, 0.74) * smoothstep(0.76, 0.96, value) * (0.22 + 0.22 * wave);
        COLOR = vec4(col, COLOR.a);
    }
}
