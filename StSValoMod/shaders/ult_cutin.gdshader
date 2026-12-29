shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;

uniform float elapsed = 0.0;
uniform sampler2D jett : source_color, filter_linear, repeat_disable;

const vec3 ICE = vec3(0.22, 0.93, 1.0);

float glint(vec2 p) {
    p.y += 0.10 * p.x;
    return 0.46 * exp(-40.0 * length(p))
        + max(0.0, 1.0 - dot(abs(p), vec2(4.5, 420.0)))
        + max(0.0, 1.0 - dot(abs(p), vec2(360.0, 18.0)));
}

// Reuse the floating kunai from the combat rig, including its luminous ring.
vec4 throw_blade(vec4 under, vec2 p, float progress, float height, float slope, float size) {
    if (progress < 0.0 || progress > 1.0) { return under; }
    float x = mix(-0.72, 0.88, progress);
    vec2 direction = normalize(vec2(1.0, slope));
    vec2 offset = p - vec2(x, height + x * slope);
    vec2 local = vec2(dot(offset, direction), dot(offset, vec2(-direction.y, direction.x)))
        / (size * (0.75 + progress * 0.6));
    float tail = max(0.0, 1.0 - abs(local.x + 0.4) * 0.65 - abs(local.y) * 31.0);
    float wake = max(0.0, 1.0 - abs(local.x + 0.65) * 0.82 - abs(abs(local.y) + 0.058 * local.x - 0.09) * 68.0);
    under.rgb += ICE * (tail * tail * 1.8 + wake * 0.9);
    float roll = sin(progress * 8.0 + height * 12.0);
    vec2 uv = vec2(local.y * 2.4 / (0.75 + 0.24 * roll), -local.x) + 0.5;
    if (any(lessThan(uv, vec2(0.0))) || any(greaterThan(uv, vec2(1.0)))) { return under; }
    vec4 blade = texture(jett, (vec2(1508.0, 680.0) + uv * vec2(129.0, 310.0)) / vec2(textureSize(jett, 0)));
    // Exclude the wind ribbon touching the bottom of the ring in jett_full.
    if (uv.y > 0.81) {
        float radius = length((uv - vec2(0.55, 0.89)) * vec2(129.0, 310.0));
        blade.a *= 1.0 - smoothstep(34.0, 36.0, radius);
    }
    float shine = max(0.0, 1.0 - abs(uv.x - 0.5 - roll * 0.42) * 6.0);
    blade.rgb += ICE * (0.14 + 0.8 * shine);
    return mix(under, vec4(blade.rgb, 1.0), blade.a);
}

void fragment() {
    float t = elapsed;
    // Coordinates are in screen widths, with the origin at the centre.
    vec2 p = (UV - 0.5) * vec2(1.0, SCREEN_PIXEL_SIZE.x / SCREEN_PIXEL_SIZE.y);
    float diagonal = p.y + 0.115 * p.x;
    float dim = smoothstep(0.0, 0.10, t) * (1.0 - smoothstep(0.65, 0.84, t));
    vec4 scene = vec4(0.006, 0.017, 0.045, 0.57) * dim;

    // The first slash runs ahead of the opening. The last knife wipes it away.
    float front = (t - 0.055) * 9.0 - p.x;
    float last = (t - 0.58) / 0.29;
    float wipe = p.x - mix(-0.72, 0.88, last) + diagonal * 0.6;
    float gap = smoothstep(0.0, 0.095, t - 0.065 - 0.067 * p.x);
    float edge = gap * 0.28 - abs(diagonal);
    float reveal = smoothstep(0.0, 0.008, edge) * smoothstep(-0.035, 0.0, wipe);

    // Snap into focus, then track across the eyes as the foreground passes.
    float snap = pow(1.0 - smoothstep(0.055, 0.23, t), 3.0);
    float track = smoothstep(0.13, 0.82, t);
    float zoom = 1.09 + 0.34 * snap + 0.17 * track;
    vec2 uv = vec2(0.51 + 0.085 * track - 0.12 * snap, 0.57) + p * vec2(1.0, 3.0) / zoom;
    vec4 face = texture(TEXTURE, uv);
    float ink = smoothstep(0.31, 0.49, dot(face.rgb, vec3(0.29, 0.6, 0.11)));
    face.rgb = mix(mix(vec3(0.01, 0.03, 0.09), ICE, ink), face.rgb, smoothstep(0.105, 0.19, t));
    float spark = smoothstep(0.15, 0.22, t) * (1.0 - smoothstep(0.22, 0.48, t));
    face.rgb += ICE * spark * 2.3 * (glint((uv - vec2(0.442, 0.57)) * vec2(1.0, 0.333))
        + 0.65 * glint((uv - vec2(0.727, 0.567)) * vec2(1.0, 0.333)));
    scene = mix(scene, vec4(face.rgb, 1.0), reveal * face.a);

    float slash = smoothstep(0.0, 0.055, front) * (1.0 - smoothstep(0.06, 0.84, front));
    scene.rgb += ICE * slash * (2.4 * exp(-550.0 * abs(diagonal)) + 0.5 * exp(-75.0 * abs(diagonal)));
    scene.rgb += ICE * exp(-100.0 * abs(wipe)) * (1.0 - smoothstep(0.07, 0.19, abs(diagonal)));

    scene = throw_blade(scene, p, (t - 0.12) / 0.33, -0.135, -0.155, 0.14);
    scene = throw_blade(scene, p, (t - 0.31) / 0.32, 0.135, -0.17, 0.20);
    COLOR = throw_blade(scene, p, last, 0.0, -0.115, 0.32);
}
