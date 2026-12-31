shader_type canvas_item;
render_mode unshaded;

uniform float elapsed = 0.0;
uniform bool front = false;
uniform float duration = 1.45;

float hash21(vec2 p) {
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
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
        p *= 2.06;
        a *= 0.5;
    }
    return v;
}

// Heavy beveled chain link along local (across, along) coordinates.
vec2 chainLink(vec2 p, float pitch, float len, float rad) {
    float cell = floor((p.y + pitch * 0.5) / pitch);
    float y = mod(p.y + pitch * 0.5, pitch) - pitch * 0.5;
    float even = mod(cell, 2.0);
    float ring = abs(length(vec2(p.x, max(abs(y) - len, 0.0))) - rad);
    float bar = length(vec2(p.x * 1.18, max(abs(y) - len * 1.32, 0.0)));
    float d = mix(ring, bar, step(0.5, even));
    float bevel = mix(1.0 - smoothstep(0.0, 0.011, d), 1.0 - smoothstep(0.0, 0.012, bar), step(0.5, even));
    return vec2(d, bevel);
}

// Fade-style menacing eye opening inside the dark nightmare vortex.
float nightmareEye(vec2 p, vec2 center, float width, float open) {
    float vis = smoothstep(0.03, 0.20, open);
    if (vis <= 0.001) return 0.0;
    vec2 v = p - center;
    float x = abs(v.x) / max(0.001, width);
    float lid = max(0.0, (1.0 - x * x) * 0.115 * open);
    float inside = smoothstep(0.008, -0.004, abs(v.y) - lid) * step(x, 1.0);
    float rim = (1.0 - smoothstep(0.002, 0.013, abs(abs(v.y) - lid))) * step(x, 1.04);
    // Vertical slit pupil.
    float pupilDist = length(vec2(v.x * 3.4, v.y * 0.85));
    float pupil = (1.0 - smoothstep(0.018, 0.032, pupilDist)) * inside;
    float irisRing = (1.0 - smoothstep(0.003, 0.011, abs(length(v) - 0.056 * open))) * inside;
    return (clamp(max(rim, irisRing * 1.05) - pupil * 0.90, 0.0, 1.0) + inside * 0.34 * (1.0 - pupil)) * vis;
}

// Tapered diagonal execution slash.
float execSlash(vec2 p, float angle, float width, float prog) {
    float ca = cos(angle), sa = sin(angle);
    vec2 v = mat2(vec2(ca, sa), vec2(-sa, ca)) * p;
    float along = clamp(0.5 + v.x / 1.12, 0.0, 1.0);
    float taper = sin(along * 3.14159265);
    float tip = smoothstep(prog + 0.14, prog - 0.04, along);
    return exp(-abs(v.y) / max(0.002, width * taper)) * taper * tip;
}

void fragment() {
    float t = elapsed;
    vec2 uv = UV;
    // Rift horizon sits near the bottom third (y = 0.72), enemy stands centered at x = 0.5.
    float floorY = 0.72;
    vec2 p = vec2(uv.x - 0.5, uv.y - floorY);

    vec3 ink = vec3(0.032, 0.005, 0.068);
    vec3 plum = vec3(0.24, 0.03, 0.30);
    vec3 crimson = vec3(1.0, 0.07, 0.29);
    vec3 cyan = vec3(0.05, 0.95, 0.98);
    vec3 white = vec3(1.0, 0.94, 0.97);

    // Master open/hold/slam-shut timeline.
    float open = smoothstep(0.0, 0.24, t);
    float shut = 1.0 - smoothstep(duration - 0.34, duration, t);
    float envelope = open * shut;
    float pull = smoothstep(0.28, 0.98, t);
    float flash = exp(-abs(t - 0.34) * 24.0);

    // Expanding/closing oval abyss mouth at the feet.
    float mouthW = 0.34 * (0.25 + 0.75 * open) * (0.15 + 0.85 * shut);
    float mouthH = 0.085 * (0.20 + 0.80 * open) * (0.10 + 0.90 * shut);
    float mouthD = length(vec2(p.x / max(0.01, mouthW), p.y / max(0.01, mouthH)));

    vec3 col = vec3(0.0);
    float alpha = 0.0;

    if (!front) {
        // --- BACK PASS: Abyss pit, towering nightmare vortex, giant staring eye ---
        // 1. Dark void pit on the floor.
        float pit = 1.0 - smoothstep(0.86, 1.08, mouthD);
        float pitRim = exp(-abs(mouthD - 0.96) * 18.0) * envelope;
        col = mix(col, ink * 0.9, pit);
        alpha = max(alpha, pit * 0.96 * envelope);

        // 2. Towering swirling black-crimson ink plume rising behind the enemy.
        vec2 vp = vec2(p.x * (1.85 + 0.8 * max(0.0, -p.y)), p.y);
        float plumeDist = length(vec2(vp.x * 1.45, max(0.0, -vp.y) * 0.85 - 0.14));
        float n = fbm(vec2(uv.x * 6.5, uv.y * 5.0 + t * 0.95) + vec2(sin(t * 2.0) * 0.2, 0.0));
        float plume = (1.0 - smoothstep(0.18, 0.56, plumeDist + (n - 0.45) * 0.42))
                    * smoothstep(0.08, -0.10, p.y) * envelope;
        vec3 plumeCol = mix(ink, mix(plum, crimson * 0.65, smoothstep(0.45, 0.85, n)), 0.72);
        col = mix(col, plumeCol, plume * 0.88);
        alpha = max(alpha, plume * 0.86);

        // Rising cyan-crimson energy tendrils curling around the vortex edge.
        float edgeGlow = exp(-abs(plumeDist - 0.40) * 16.0) * smoothstep(0.08, -0.05, p.y) * n * envelope;
        col += mix(crimson, cyan, 0.35 + 0.35 * sin(t * 4.5 + uv.y * 10.0)) * edgeGlow * 1.45;
        alpha = max(alpha, edgeGlow * 0.85);

        // 3. Giant looming nightmare eye hovering above & staring down at the condemned enemy!
        float eyeOpen = smoothstep(0.08, 0.26, t) * (1.0 - smoothstep(0.84, 1.12, t));
        float eye = nightmareEye(p, vec2(0.0, -0.45), 0.24, eyeOpen);
        float eyeGlow = exp(-length(vec2(p.x * 0.85, (p.y + 0.45) * 1.9)) * 6.0) * smoothstep(0.03, 0.20, eyeOpen);
        col += mix(crimson, white, 0.30 * flash) * eye * 1.65;
        col += mix(crimson, cyan, 0.22) * eyeGlow * 0.72;
        alpha = max(alpha, clamp(eye * 0.98 + eyeGlow * 0.46, 0.0, 1.0));

        // 4. Pit rim halo.
        col += mix(crimson, cyan, 0.25 + 0.25 * sin(t * 5.0)) * pitRim * 1.45;
        alpha = max(alpha, pitRim * 0.92);
    } else {
        // --- FRONT PASS: Snapping iron chains dragging downward, serrated rift mouth, execution slash ---
        // 1. Twin heavy forged-iron chains crossing over the enemy and yanking down into the pit!
        float yShift = pull * 0.48;
        float chainFade = smoothstep(0.04, 0.14, t) * (1.0 - smoothstep(0.98, 1.24, t));
        float chainGrow = smoothstep(0.04, 0.24, t);
        float maskY = smoothstep(floorY + 0.03, floorY - 0.02, uv.y)
                    * smoothstep(floorY - 0.04 - chainGrow * 0.68, floorY - chainGrow * 0.56, uv.y);

        // Left-to-right and right-to-left diagonal chains.
        vec2 cA = vec2((p.x) * 0.80 + (p.y + 0.22 - yShift) * 0.60, (p.y + 0.22 - yShift) * 0.80 - (p.x) * 0.60);
        vec2 cB = vec2((p.x) * 0.80 - (p.y + 0.22 - yShift) * 0.60, (p.y + 0.22 - yShift) * 0.80 + (p.x) * 0.60);
        vec2 lA = chainLink(cA, 0.105, 0.020, 0.026);
        vec2 lB = chainLink(cB, 0.105, 0.020, 0.026);
        float dChain = min(lA.x, lB.x);
        float bevel = lA.x < lB.x ? lA.y : lB.y;
        float chainSolid = (1.0 - smoothstep(0.014, 0.022, dChain)) * maskY * chainFade;
        float chainGlow = exp(-max(0.0, dChain) * 28.0) * maskY * chainFade;

        vec3 steel = mix(vec3(0.06, 0.018, 0.10), vec3(0.75, 0.22, 0.45), smoothstep(0.002, 0.011, dChain) * 0.90);
        steel += mix(crimson, white, flash * 0.72) * bevel * (0.45 + 0.85 * flash);
        steel = mix(steel, ink, smoothstep(0.012, 0.018, dChain));
        col += steel * chainSolid + mix(crimson, cyan, 0.30 * sin(t * 9.0)) * chainGlow * 0.92;
        alpha = max(alpha, clamp(chainSolid + chainGlow * 0.62, 0.0, 1.0));

        // 2. Dark abyss lip with subtle flickering crimson/cyan rim hiding the sink seam cleanly!
        float rip = fbm(vec2(p.x * 18.0 + t * 1.8, p.y * 8.0));
        float mouthEdge = abs(p.y - (mouthH * 0.12 + (rip - 0.5) * 0.032));
        float spanX = 1.0 - smoothstep(mouthW * 0.65, mouthW * 1.06, abs(p.x));
        float seam = exp(-mouthEdge * 32.0) * spanX * envelope;
        // Front lower lip masks the submerged portion cleanly.
        float maskLower = smoothstep(0.004, 0.042, p.y) * (1.0 - smoothstep(0.86, 1.06, mouthD)) * envelope;
        col = mix(col, ink, maskLower * 0.98);
        alpha = max(alpha, maskLower * 0.98);
        col += mix(crimson, cyan, 0.38 * smoothstep(0.15, 0.78, rip)) * seam * 1.35;
        alpha = max(alpha, clamp(seam * 0.92, 0.0, 1.0));

        // 3. Sudden razor execution slash across the enemy right when the chains yank!
        float sProg = smoothstep(0.24, 0.40, t);
        float sFade = 1.0 - smoothstep(0.38, 0.60, t);
        float s1 = execSlash(p + vec2(0.0, 0.25), -0.52, 0.032, sProg) * sFade;
        float s2 = execSlash(p + vec2(0.0, 0.25), 0.46, 0.020, smoothstep(0.28, 0.44, t)) * sFade;
        col += mix(crimson, white, 0.62) * s1 * 1.85 + mix(cyan, white, 0.48) * s2 * 1.55;
        alpha = max(alpha, clamp((s1 + s2) * 0.96, 0.0, 1.0));

        // 4. Vertical rising crimson/violet nightmare flames bursting from the rim during sink.
        float flareT = smoothstep(0.20, 0.42, t) * (1.0 - smoothstep(0.88, 1.40, t));
        float fNoise = fbm(vec2(p.x * 11.0, p.y * 4.8 + t * 2.8));
        float flames = smoothstep(0.28, 0.74, fNoise) * spanX
                     * smoothstep(0.03, -0.02, p.y) * smoothstep(-0.52, -0.03, p.y) * flareT;
        col += mix(crimson, plum * 1.8, smoothstep(0.1, 0.6, fNoise)) * flames * 1.05;
        col += cyan * smoothstep(0.68, 0.90, fNoise) * flames * 0.65;
        alpha = max(alpha, flames * 0.78);
    }

    COLOR = vec4(col, clamp(alpha, 0.0, 1.0));
}
