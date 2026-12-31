shader_type canvas_item;
render_mode unshaded, blend_add;

uniform float elapsed = 0.0;
uniform float intensity = 1.0;
uniform float tier = 1.0;
uniform bool ethereal = false;

float octagon(vec2 p) {
    vec2 a = abs(p);
    return max(max(a.x, a.y), (a.x + a.y) * 0.70710678);
}

float diamond(vec2 p) {
    return abs(p.x) + abs(p.y);
}

vec2 rotate(vec2 p, float a) {
    float c = cos(a), s = sin(a);
    return vec2(c * p.x - s * p.y, s * p.x + c * p.y);
}

// Sharp laser tracer line along an angle.
float tracer(vec2 p, float angle, float width, float prog, float len) {
    vec2 v = rotate(p, angle);
    float along = clamp(0.5 + v.x / len, 0.0, 1.0);
    float taper = sin(along * 3.14159265);
    float reveal = smoothstep(prog + 0.12, prog - 0.04, along);
    float core = exp(-abs(v.y) / max(0.0018, width * taper));
    return core * taper * reveal;
}

void fragment() {
    float t = elapsed;
    vec2 p = UV - 0.5;
    float r = length(p);
    float a = atan(p.y, p.x + 0.00001);

    vec3 gold = vec3(1.0, 0.68, 0.16);
    vec3 champagne = vec3(1.0, 0.94, 0.66);
    vec3 violet = vec3(0.62, 0.24, 1.0);
    vec3 white = vec3(1.0, 0.98, 0.90);

    float tierScale = 0.85 + 0.12 * clamp(tier - 1.0, 0.0, 3.0);
    float burst = max(0.0, t - 0.13);
    float flash = exp(-abs(t - 0.16) * 32.0);
    float fade = 1.0 - smoothstep(0.42, 0.78, t);

    // 1. Locking Art Deco octagon reticle snapping tight, then expanding sharply.
    vec2 pr = rotate(p, (t < 0.16 ? -t * 1.6 : 0.25 + burst * 0.65));
    float octR = (t < 0.15
        ? mix(0.24, 0.135, smoothstep(0.0, 0.14, t))
        : 0.135 + pow(burst * 1.55, 0.82) * 0.44) * tierScale;
    float octD = octagon(pr);
    float octRing = exp(-abs(octD - octR) / mix(0.011, 0.006, smoothstep(0.15, 0.6, t)));

    // Inner counter-rotating diamond filigree ring (stronger on higher tiers).
    vec2 pd = rotate(p, 0.78539816 + (t < 0.16 ? t * 2.1 : -burst * 0.85));
    float diaR = max(0.0, (0.095 + burst * 0.62) * tierScale);
    float diaRing = exp(-abs(diamond(pd) - diaR) / 0.009) * smoothstep(0.02, 0.12, t);

    // 2. Sniper crosshair ticks converging sharply onto the card center.
    float crossGap = (t < 0.15 ? mix(0.09, 0.022, smoothstep(0.0, 0.14, t)) : 0.022 + burst * 0.22);
    float crossLen = 0.28 * tierScale;
    float crossX = exp(-abs(p.y) / 0.0038) * smoothstep(crossGap - 0.005, crossGap + 0.006, abs(p.x))
                 * smoothstep(crossGap + crossLen, crossGap + crossLen * 0.35, abs(p.x));
    float crossY = exp(-abs(p.x) / 0.0038) * smoothstep(crossGap - 0.005, crossGap + 0.006, abs(p.y))
                 * smoothstep(crossGap + crossLen, crossGap + crossLen * 0.35, abs(p.y));
    float crosshair = (crossX + crossY) * (1.0 - smoothstep(0.32, 0.56, t));

    // 3. Expanding royal-violet prism shockwave ring following the gold snap.
    float vRingR = max(0.0, t - 0.18) * 0.90 * tierScale;
    float vRing = exp(-abs(r - vRingR) / 0.014) * smoothstep(0.17, 0.23, t) * (1.0 - smoothstep(0.46, 0.78, t));

    // 4. Art Deco radial sunburst (crisp alternating gold rays).
    float rayCount = tier >= 3.0 ? 12.0 : 8.0;
    float rays = pow(max(0.0, cos(a * rayCount + burst * 0.8)), 22.0);
    float rayBand = exp(-abs(r - (0.09 + burst * 0.62 * tierScale)) / 0.11);
    float sunburst = rays * rayBand * smoothstep(0.12, 0.18, t) * fade;

    // 5. Fine diamond lattice flash inside the outer shockwave.
    vec2 lp = vec2(p.x + p.y, p.x - p.y) * 10.5;
    float lattice = (1.0 - smoothstep(0.0, 0.06, abs(fract(lp.x) - 0.5)))
                  + (1.0 - smoothstep(0.0, 0.06, abs(fract(lp.y) - 0.5)));
    float latMask = smoothstep(vRingR + 0.02, max(0.0, vRingR - 0.16), r)
                  * smoothstep(max(0.0, vRingR - 0.24), vRingR - 0.06, r)
                  * smoothstep(0.18, 0.25, t) * (1.0 - smoothstep(0.48, 0.76, t));
    float filigree = lattice * latMask * (0.28 + 0.12 * clamp(tier - 1.0, 0.0, 3.0));

    // 6. Dual sleek sniper tracer streaks crossing through the lock-on point.
    float tProg = smoothstep(0.09, 0.24, t);
    float tFade = 1.0 - smoothstep(0.24, 0.44, t);
    float streakA = tracer(p, -0.42, 0.016, tProg, 1.08) * tFade;
    float streakB = tracer(p, 0.36, 0.011, smoothstep(0.13, 0.27, t), 0.96) * tFade * (tier >= 2.0 ? 1.0 : 0.45);

    // 7. Tight Art Deco muzzle/diamond flare right at impact.
    float core = exp(-r * r * (mix(36.0, 68.0, burst))) * (flash * 1.15 + smoothstep(0.0, 0.12, t) * (1.0 - smoothstep(0.15, 0.24, t)) * 0.42);
    float starFlash = (exp(-abs(p.x) / 0.008) * exp(-abs(p.y) / 0.12)
                     + exp(-abs(p.y) / 0.008) * exp(-abs(p.x) / 0.12)) * flash * (0.9 + 0.15 * tier);

    vec3 col = vec3(0.0);
    if (ethereal) {
        // Softer expiring gold-mist dissolve when lost to Ethereal.
        col += gold * (octRing * 0.70 + diaRing * 0.50 + filigree * 0.45) * fade;
        col += violet * vRing * 0.55;
        col += champagne * core * 0.55;
    } else {
        col += gold * (octRing * 1.25 + sunburst * 1.20 + filigree * 0.90) * fade;
        col += champagne * (diaRing * 0.95 + crosshair * 1.05) * fade;
        col += violet * (vRing * 1.35 + streakB * 1.25);
        col += mix(gold, white, 0.55) * streakA * 1.55;
        col += mix(champagne, white, 0.65) * (core + starFlash);
    }

    col *= intensity;
    float alpha = clamp(max(max(col.r, col.g), col.b), 0.0, 1.0);
    COLOR = vec4(col, alpha);
}
