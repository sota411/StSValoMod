shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;
uniform float elapsed = 0.0;
const vec3 GOLD = vec3(1.0, 0.65, 0.16);

void fragment() {
    vec2 p = (UV - 0.5) * vec2(1.0, SCREEN_PIXEL_SIZE.x / SCREEN_PIXEL_SIZE.y);
    float t = elapsed;
    float snap = pow(1.0 - smoothstep(0.04, 0.24, t), 3.0);
    float zoom = 1.13 + snap * 0.5 + 0.14 * t;
    vec2 uv = vec2(0.47 + 0.065*t, 0.43) + p * vec2(1.0, 3.0) / zoom;
    float slit = abs(p.y + 0.065 * p.x);
    float open = smoothstep(0.0, 0.16, t - 0.065*p.x) * (1.0 - smoothstep(0.64, 0.84, t - 0.06*p.x));
    float edge = 0.123 * open - slit;
    float mask = smoothstep(0.0, 0.004, edge);
    vec3 face = texture(TEXTURE, uv).rgb;
    vec2 sight = (uv - vec2(0.54, 0.42)) * vec2(1.0, 0.333);
    float radius = 0.047 + 0.26 * snap + 0.015 * (1.0 - smoothstep(0.23, 0.4, t));
    float ring = abs(length(sight) - radius);
    float crosshair = min(abs(sight.x), abs(sight.y));
    face += GOLD * (exp(-720.0 * ring) + exp(-970.0 * crosshair)) * smoothstep(0.12, 0.22, t);
    float flash = exp(-26.0 * abs(t - 0.36));
    face += GOLD * flash * (0.48 + 4.0 * exp(-90.0 * length(sight)));
    float tracer = t * 3.3 - 1.47 - p.x;
    face += GOLD * 4.0 * exp(-abs(p.y + 0.056 * p.x) * 440.0 - abs(tracer) * 5.0);
    COLOR = vec4(face * mask + GOLD * open * exp(-480.0 * abs(edge)), mask);
}
