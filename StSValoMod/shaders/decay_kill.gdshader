shader_type canvas_item;
render_mode unshaded;

uniform float elapsed = 0.0;
uniform bool front = false;
uniform bool body = false;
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

const vec3 ink = vec3(0.025, 0.018, 0.075);
const vec3 violet = vec3(0.29, 0.14, 0.48);
const vec3 rose = vec3(1.0, 0.09, 0.29);
const vec3 ember = vec3(1.0, 0.78, 0.63);
const vec3 glint = vec3(0.26, 0.94, 0.96);

// The viewport ends at the feet. Draw the lower silhouette inward before it burns away.
vec4 consume(sampler2D tex, vec2 uv, float t) {
    float drag = smoothstep(0.35, 1.04, t);
    float stain = smoothstep(0.07, 0.56, t);
    float grain = fbm(uv * vec2(24.0, 7.0) - vec2(0.0, t * 2.8));
    float curl = smoothstep(0.25, 1.0, uv.y) * drag;
    vec2 src = uv;
    src.y -= drag * drag * 1.06;
    src.x += curl * ((uv.x - 0.5) * 2.2 + (grain - 0.5) * 0.28);
    vec4 c = texture(tex, clamp(src, vec2(0.0), vec2(1.0)));
    float edge = 1.15 - drag * 0.32 - uv.y + (grain - 0.5) * 0.28;
    c.a *= smoothstep(0.0, 0.016, edge) * step(abs(src.x - 0.5), 0.5) * step(0.0, src.y);
    c.rgb = mix(c.rgb, ink + c.rgb * violet, stain);
    c.rgb += rose * exp(-abs(edge) * 13.0) + ember * exp(-abs(edge) * 64.0);
    return c;
}

// Tapered ink ribbons coil around the silhouette and recoil into the same point.
vec4 ribbon(vec2 p, float t, float phase, float side, vec3 tint) {
    float rise = smoothstep(0.0, 0.38, t - phase);
    float fall = smoothstep(0.52, 1.07, t - phase);
    float h = -p.y / (0.01 + (0.62 - phase) * rise * (1.0 - fall));
    float taper = 1.0 - smoothstep(0.18, 1.0, h);
    float wave = h * 6.1 - t * 4.2 + phase * 21.0;
    float x = (0.13 + 0.155 * sin(wave) + 0.08 * h) * (1.0 - fall);
    float u = side * p.x - x;
    float width = (0.038 + 0.021 * cos(wave)) * taper * rise;
    float d = abs(u) - width;
    float mask = smoothstep(-0.02, 0.05, h) * taper * rise * (1.0 - fall);
    float rim = exp(-abs(u + width) * 250.0);
    vec3 color = ink + violet * 0.58 * smoothstep(-width, width + 0.001, u);
    color += tint * (rim + 0.36 * exp(-abs(u + width * 1.38) * 440.0));
    return vec4(color, mask * (1.0 - smoothstep(-0.002, 0.006, d)));
}

vec4 gaze(vec2 p, float t) {
    float blink = smoothstep(0.14, 0.38, t) * (1.0 - smoothstep(0.79, 1.01, t));
    vec2 q = p + vec2(0.0, 0.52 - 0.12 * smoothstep(0.63, 1.0, t));
    q.y += q.x * 0.13;
    float x = abs(q.x) / 0.185;
    float lid = abs(q.y - 0.023 * (1.0 - x) * blink) - 0.068 * blink * (1.0 - x * x);
    float iris = length(q * vec2(1.0, 0.86));
    float slit = abs(q.x) + q.y * q.y * 4.0;
    float inside = 1.0 - smoothstep(-0.003, 0.001, lid);
    vec3 col = mix(ink, rose, 1.0 - smoothstep(0.042, 0.061, iris));
    col += ember * exp(-abs(iris - 0.043) * 400.0);
    col *= smoothstep(0.007, 0.011, slit);
    col += rose * exp(-abs(lid) * 48.0) + ember * exp(-abs(lid) * 300.0);
    float halo = exp(-abs(lid) * 31.0) * (1.0 - smoothstep(0.95, 1.3, x));
    return vec4(col, max(inside, halo) * smoothstep(0.0, 0.28, blink));
}

void fragment() {
    float t = elapsed;
    if (body) {
        COLOR = consume(TEXTURE, UV, t);
    } else {
        vec2 p = UV - vec2(0.5, 0.72);
        float open = smoothstep(0.0, 0.22, t);
        float close = smoothstep(0.97, duration - 0.08, t);
        float pulse = exp(-abs(t - 0.95) * 18.0);
        float scale = 0.02 + open * (1.0 - close);
        vec2 q = p / vec2(0.36 * scale, 0.085 * scale);
        float r = length(q);
        vec2 dir = q / max(r, 0.001);
        float angle = r * 4.6 + t * 5.8;
        vec2 spin = mat2(vec2(cos(angle), sin(angle)), vec2(-sin(angle), cos(angle))) * dir;
        float swirl = fbm(spin * 3.1 + r * 1.7);
        float rim = r + (swirl - 0.48) * 0.33;
        float pit = 1.0 - smoothstep(0.88, 1.08, rim);
        float streak = exp(-abs(rim - 0.93) * 22.0);
        vec3 tint = mix(rose, glint, smoothstep(0.35, 0.94, dir.x));
        vec3 col = ink + violet * swirl * min(r, 1.0) + tint * streak * (0.45 + swirl);
        float alpha = max(pit, streak) * open * (1.0 - close);
        if (front) {
            alpha *= smoothstep(-0.018, 0.012, p.y);
            float flare = open * exp(-abs(p.y) * 158.0 - abs(p.x) * 6.5) * (pulse + close * (1.0 - close) * 3.0);
            col = mix(col, ember, flare);
            alpha = max(alpha, flare);
        } else {
            float smoke = fbm(p * vec2(7.0, 4.0) - vec2(0.0, t * 1.8));
            float height = smoothstep(0.0, 0.32, t) * (1.0 - smoothstep(0.77, 1.18, t));
            float dist = length(vec2(p.x * 1.28, p.y + 0.29 * height));
            float veil = (1.0 - smoothstep(0.21, 0.44, dist + (smoke - 0.5) * 0.32))
                       * height * (1.0 - smoothstep(-0.08, 0.04, p.y));
            col = mix(ink + violet * smoke * 0.55, col, alpha);
            alpha = max(alpha, veil * 0.92);
        }
        vec4 a = ribbon(p, t, front ? 0.10 : 0.0, 1.0, rose);
        vec4 b = ribbon(p, t, front ? 0.17 : 0.05, -1.0, glint);
        col = mix(col, a.rgb, a.a);
        col = mix(col, b.rgb, b.a);
        alpha = max(alpha, max(a.a, b.a));
        if (!front) {
            vec4 eye = gaze(p, t);
            col = mix(col, eye.rgb, eye.a);
            alpha = max(alpha, eye.a);
        }
        float bounds = max(abs(UV.x - 0.5), abs(UV.y - 0.5));
        COLOR = vec4(col, alpha * (1.0 - smoothstep(0.41, 0.49, bounds)));
    }
}
