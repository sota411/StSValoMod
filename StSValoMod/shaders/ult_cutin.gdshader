shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;

uniform float elapsed = 0.0;
uniform sampler2D jett : source_color, filter_linear, repeat_disable;

const vec3 ICE = vec3(0.22, 0.93, 1.0);
const vec3 FROST = vec3(0.82, 0.98, 1.0);
const vec3 DEEP = vec3(0.008, 0.03, 0.075);

float glint(vec2 p) {
    p.y += 0.10 * p.x;
    return 0.46 * exp(-40.0 * length(p))
        + max(0.0, 1.0 - dot(abs(p), vec2(4.5, 420.0)))
        + max(0.0, 1.0 - dot(abs(p), vec2(360.0, 18.0)));
}

// Tapered wind ribbons and their fine inner contours share one polar coordinate.
float swirl(vec2 p, float arms, float twist, float t) {
    float r = length(p);
    float a = atan(p.y, p.x + 0.00001);
    float phase = a * arms + r * twist - t * 8.5;
    float band = abs(sin(phase * 0.5));
    float width = 0.05 + 0.085 * (1.0 - smoothstep(0.10, 0.72, r));
    float stroke = min(band - width, abs(band - width - 0.045) - 0.012);
    return (1.0 - smoothstep(0.0, 0.012, stroke))
        * smoothstep(0.08, 0.24, r) * (1.0 - smoothstep(0.70, 1.02, r));
}

void wind_burst(inout vec4 scene, vec2 p, vec2 center, float age) {
    if (age < 0.0 || age > 1.0) return;
    float r = length(p - center);
    float radius = 0.02 + 0.17 * (1.0 - (1.0 - age) * (1.0 - age) * (1.0 - age));
    float width = 0.004 + 0.014 * age;
    float d = (r - radius) / width;
    float ring = exp(-d * d) * (1.0 - age);
    scene.rgb += ICE * ring * 0.9;
}

// Reuse the floating kunai from the combat rig, including its luminous ring.
vec4 draw_kunai(vec4 scene, vec2 p, vec2 pos, vec2 dir, float size, float spin, float trail, float alpha) {
    if (alpha <= 0.001) return scene;
    vec2 perp = vec2(-dir.y, dir.x);
    vec2 offset = p - pos;
    float along = dot(offset, dir);
    float across = dot(offset, perp);
    float stretch = size * (0.78 + 0.22 * spin);
    if (trail > 0.001) {
        float tail = smoothstep(-2.2, 0.05, along) * (1.0 - smoothstep(-0.02, 0.12, along));
        float tw = max(0.015, 0.012 + 0.085 * size * (-along + 0.15));
        float ad = across / tw;
        float streak = exp(-ad * ad) * tail * trail;
        float ribbon = 0.55 + 0.45 * sin(across * 110.0 / max(size, 0.05) + along * 9.0);
        scene.rgb += ICE * streak * ribbon * 1.3;
    }
    vec2 local = vec2(along, across) / stretch;
    vec2 uv = vec2(local.y * 2.4 / (0.75 + 0.24 * spin), -local.x) + 0.5;
    if (any(lessThan(uv, vec2(0.0))) || any(greaterThan(uv, vec2(1.0)))) { return scene; }
    vec4 blade = texture(jett, (vec2(1508.0, 680.0) + uv * vec2(129.0, 310.0)) / vec2(textureSize(jett, 0)));
    // Exclude the wind ribbon touching the bottom of the ring in jett_full.
    if (uv.y > 0.81) {
        float radius = length((uv - vec2(0.55, 0.89)) * vec2(129.0, 310.0));
        blade.a *= 1.0 - smoothstep(34.0, 36.0, radius);
    }
    float shine = max(0.0, 1.0 - abs(uv.x - 0.5 - spin * 0.42) * 6.0);
    blade.rgb += ICE * (0.15 + 0.9 * shine);
    float ring = length((uv - vec2(0.5, 0.905)) * vec2(129.0, 310.0));
    float rd = (ring - 20.0) / 7.0;
    scene.rgb += ICE * exp(-rd * rd) * alpha * 0.55;
    blade.a *= alpha;
    scene = mix(scene, vec4(0.006, 0.025, 0.055, 1.0), blade.a * 0.55);
    scene = mix(scene, vec4(blade.rgb, 1.0), blade.a);
    scene.rgb += ICE * blade.a * 0.12;
    return scene;
}

void fragment() {
    float t = elapsed;
    vec2 q = UV - 0.5;
    vec2 p = q * vec2(1.0, SCREEN_PIXEL_SIZE.x / SCREEN_PIXEL_SIZE.y);
    float r = length(p);
    float a = atan(p.y, p.x + 0.00001);
    float fade_in = smoothstep(0.0, 0.10, t);
    float fade_out = 1.0 - smoothstep(1.04, 1.32, t + 0.05 * r);
    float active = smoothstep(0.02, 0.20, t) * (1.0 - smoothstep(1.02, 1.30, t));

    // Deep navy wind tunnel with broad rotating wind ribbons.
    vec3 bg = DEEP + vec3(0.0, 0.055, 0.11) * smoothstep(0.0, 0.75, r);
    float spiral = swirl(p, 2.0, 8.0, t) + 0.6 * swirl(vec2(-p.x, p.y), 3.0, -10.5, t * 0.9);
    float needle = swirl(p, 1.0, 12.5, t * 1.15);
    float flecks = pow(max(0.0, sin(a * 9.0 + r * 22.0 - t * 17.0)), 26.0)
        * smoothstep(0.08, 0.22, r) * (1.0 - smoothstep(0.27, 0.42, r));
    bg += ICE * (spiral * 0.50 + needle * 0.20 + flecks * 0.22) * active;
    bg += FROST * spiral * spiral * 0.10 * active;
    bg += vec3(0.03, 0.14, 0.22) * exp(-r * 4.5) * active;
    float cover = 0.90 * smoothstep(0.0, 0.12, t);
    vec4 scene = vec4(bg * cover, cover);

    // Five orbiting Blade Storm kunai, then a radial volley.
    float gather = smoothstep(0.05, 0.40, t);
    float orbit_r = mix(0.60, 0.34, gather);
    float rot = -0.70 + t * 2.5;
    for (int i = 0; i < 5; i++) {
        float fi = float(i);
        float theta = rot + fi * TAU / 5.0;
        vec2 radial = vec2(cos(theta), sin(theta));
        vec2 dir = normalize(radial + vec2(-radial.y, radial.x) * 0.15);
        float appear = smoothstep(0.05 + fi * 0.04, 0.21 + fi * 0.04, t);
        float age = t - (0.58 + fi * 0.07);
        vec2 pos = radial * orbit_r;
        if (age > 0.0) {
            pos += radial * (age * 2.6 + age * age * 1.6);
            dir = radial;
            wind_burst(scene, p, radial * orbit_r, age / 0.35);
        }
        float trail = appear * (0.30 + 0.75 * gather);
        float size = mix(0.08, 0.26, appear) * (1.0 + 0.15 * max(age, 0.0));
        scene = draw_kunai(scene, p, pos, dir, size, 0.7 + 0.3 * sin(t * 6.0 + fi * 1.7), trail, appear);
        float od = (r - orbit_r) / 0.007;
        float orbit_wake = exp(-od * od)
            * (1.0 - smoothstep(0.0, 0.75, mod(theta - a, TAU)))
            * appear * (1.0 - smoothstep(0.50, 0.66, t));
        scene.rgb += ICE * orbit_wake * 0.55;
    }

    // Cut-in eyes with the original diagonal reveal and spark.
    float diagonal = p.y + 0.115 * p.x;
    float open = smoothstep(0.0, 0.15, t - 0.055 - 0.065 * p.x) * (1.0 - smoothstep(0.92, 1.16, t - 0.06 * p.x));
    float edge = 0.17 * open - abs(diagonal);
    float reveal = smoothstep(0.0, 0.008, edge);
    float snap = pow(1.0 - smoothstep(0.055, 0.23, t), 3.0);
    float track = smoothstep(0.13, 0.82, t);
    float zoom = 1.08 + 0.32 * snap + 0.16 * track;
    vec2 uv = vec2(0.51 + 0.075 * track - 0.12 * snap, 0.57) + p * vec2(1.0, 3.0) / zoom;
    vec4 face = texture(TEXTURE, uv);
    float ink = smoothstep(0.31, 0.49, dot(face.rgb, vec3(0.29, 0.6, 0.11)));
    face.rgb = mix(mix(vec3(0.01, 0.03, 0.09), ICE, ink), face.rgb, smoothstep(0.11, 0.21, t));
    float spark = smoothstep(0.15, 0.22, t) * (1.0 - smoothstep(0.22, 0.48, t));
    face.rgb += ICE * spark * 2.3 * (glint((uv - vec2(0.442, 0.57)) * vec2(1.0, 0.333))
        + 0.65 * glint((uv - vec2(0.727, 0.567)) * vec2(1.0, 0.333)));
    scene = mix(scene, vec4(face.rgb, 1.0), reveal * face.a);
    scene.rgb += ICE * open * exp(-540.0 * abs(diagonal)) * 0.9;
    scene.rgb += vec3(0.7, 0.96, 1.0) * reveal * exp(-180.0 * abs(diagonal)) * 0.25;
    COLOR = scene * fade_in * fade_out;
}
