shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;
uniform float elapsed = 0.0;

const vec3 ROSE = vec3(0.925, 0.282, 0.600);
const vec3 CYAN = vec3(0.369, 0.918, 0.831);
const vec3 VIOLET = vec3(0.486, 0.227, 0.929);
const vec3 PALE = vec3(0.992, 0.949, 0.973);
const vec3 DARK = vec3(0.032, 0.012, 0.058);

vec2 rotate(vec2 p, float a) {
    float c = cos(a);
    float s = sin(a);
    return vec2(c * p.x - s * p.y, s * p.x + c * p.y);
}

// Signed distance silhouette of a stylized flapping butterfly.
float butterfly(vec2 p, float flap, float scale) {
    vec2 v = p / scale;
    v.x = abs(v.x) / max(0.28, flap);
    vec2 upper = v - vec2(0.11, -0.055);
    upper = rotate(upper, -0.52);
    float du = length(upper * vec2(1.0, 1.85)) - 0.14;
    vec2 lower = v - vec2(0.085, 0.065);
    lower = rotate(lower, 0.58);
    float dl = length(lower * vec2(1.25, 1.65)) - 0.095;
    return 1.0 - smoothstep(0.0, 0.018, min(du, dl));
}

// Swirling violet smoke ribbons behind the diagonal slash.
float smoke_ribbon(vec2 p, float t) {
    float wave1 = sin(p.x * 7.5 - t * 4.2 + sin(p.y * 9.0 + t * 2.5));
    float wave2 = cos(p.x * 11.0 + t * 3.1 - p.y * 6.5);
    float w = 0.5 + 0.5 * sin(wave1 * 1.4 + wave2 * 1.2);
    float streak = smoothstep(0.45, 0.92, w);
    float edge = smoothstep(0.08, 0.42, abs(p.y + 0.045 * p.x));
    return streak * (0.35 + 0.65 * edge);
}

void fragment() {
    float t = elapsed;
    vec2 q = UV - 0.5;
    vec2 p = q * vec2(1.0, SCREEN_PIXEL_SIZE.x / SCREEN_PIXEL_SIZE.y);
    float r = length(p);
    float fade_in = smoothstep(0.0, 0.08, t);
    float fade_out = 1.0 - smoothstep(0.96, 1.33, t + 0.06 * r);
    float active = fade_in * (1.0 - smoothstep(0.95, 1.28, t));

    // Violet immortality smoke ground washing outward from center.
    float front = t * 1.75 - abs(q.x) * 0.72 - abs(q.y) * 0.45;
    float cover = smoothstep(-0.22, 0.14, front) * 0.86;
    float smoke = smoke_ribbon(p, t);
    vec3 bg = DARK + VIOLET * smoke * 0.24 * active;
    bg += ROSE * exp(-r * 4.2) * 0.18 * active;
    bg += CYAN * pow(max(0.0, sin(atan(p.y, p.x + 0.0001) * 8.0 - t * 2.6)), 18.0) * exp(-r * 3.2) * 0.20 * active;
    // Travelling smoke front edge sheen.
    bg += mix(ROSE, CYAN, 0.5 + 0.5 * sin(p.x * 9.0 + t * 5.0)) * exp(-7.5 * abs(front - 0.18)) * 0.34;
    vec4 scene = vec4(bg * cover, cover);

    // Sweeping rose-magenta / cyan activation slash flash.
    float sweep_t = clamp((t - 0.05) / 0.28, 0.0, 1.0);
    float sweep_vis = smoothstep(0.03, 0.11, t) * (1.0 - smoothstep(0.24, 0.40, t));
    float sweep_x = mix(-1.1, 1.1, sweep_t);
    float diag = p.y + 0.055 * p.x;
    float sx = (p.x - sweep_x) / 0.26;
    float band = exp(-diag * diag / 0.012) * exp(-sx * sx) * sweep_vis;
    scene.rgb += ROSE * band * 1.15;
    scene.rgb += CYAN * exp(-diag * diag / 0.0018) * exp(-sx * sx) * sweep_vis * 1.5;

    // Eye-line close-up inside a crisp diagonal rose/cyan slit.
    float open = smoothstep(0.0, 0.14, t - 0.05 - 0.05 * p.x) * (1.0 - smoothstep(0.84, 1.12, t - 0.04 * p.x));
    float slit_edge = 0.125 * open - abs(diag);
    float slit = smoothstep(0.0, 0.0035, slit_edge);
    float snap = pow(1.0 - smoothstep(0.02, 0.24, t), 3.0);
    vec2 uv = vec2(0.5, 0.50) + p * vec2(1.0, 3.0) / (1.04 + 0.12 * t + 0.24 * snap);
    vec3 face = texture(TEXTURE, uv).rgb;

    // Dual eye-glint flash: mortal cyan (viewer left) & spectral rose-gold (viewer right).
    float flash = exp(-15.0 * abs(t - 0.30));
    float glint_l = exp(-26.0 * distance(uv, vec2(0.335, 0.498)));
    float glint_r = exp(-26.0 * distance(uv, vec2(0.664, 0.475)));
    face += flash * (CYAN * glint_l * 1.55 + mix(ROSE, PALE, 0.45) * glint_r * 1.65);
    // Horizontal sharp anime eye flare lines.
    float flare_l = exp(-pow((uv.y - 0.498) * 32.0, 2.0)) * exp(-abs(uv.x - 0.335) * 8.0);
    float flare_r = exp(-pow((uv.y - 0.475) * 32.0, 2.0)) * exp(-abs(uv.x - 0.664) * 8.0);
    face += flash * (CYAN * flare_l * 0.65 + ROSE * flare_r * 0.72);
    // Subtle spectral ripple pulse across face around midpoint.
    float pulse = exp(-12.0 * abs(t - 0.56));
    face += mix(VIOLET, CYAN, 0.4) * pulse * 0.14;

    scene = mix(scene, vec4(face, 1.0), slit);

    // Glowing split razor border along upper & lower slit edges.
    float rim = exp(-420.0 * abs(slit_edge));
    vec3 rim_col = mix(CYAN, ROSE, smoothstep(-0.35, 0.35, p.x));
    scene.rgb += rim_col * open * rim * 1.35;
    scene.rgb += PALE * open * exp(-980.0 * abs(slit_edge)) * 0.85;

    // Flock of geometric butterflies bursting outward across the cut-in.
    for (int i = 0; i < 6; i++) {
        float fi = float(i);
        float side = mod(fi, 2.0) == 0.0 ? -1.0 : 1.0;
        float speed = 0.38 + 0.10 * mod(fi, 3.0);
        float bt = t - 0.08 - fi * 0.055;
        if (bt > 0.0 && bt < 1.15) {
            vec2 origin = vec2(side * (0.06 + 0.05 * floor(fi * 0.5)), -0.02 + 0.08 * sin(fi * 2.3));
            vec2 pos = origin + vec2(side * speed * bt * 1.15, (0.14 * sin(bt * 6.0 + fi) - 0.12) * bt);
            float flap = 0.45 + 0.55 * abs(sin(bt * 18.0 + fi * 1.7));
            float ang = side * (0.28 + 0.25 * cos(bt * 5.0 + fi));
            vec2 bp = rotate(p - pos, ang);
            float bmask = butterfly(bp, flap, 0.18 + 0.06 * mod(fi, 2.0));
            float bfade = smoothstep(0.0, 0.08, bt) * (1.0 - smoothstep(0.62, 1.10, bt));
            vec3 bcol = mod(fi, 3.0) == 0.0 ? CYAN : (mod(fi, 3.0) == 1.0 ? ROSE : VIOLET);
            scene.rgb += (bcol * 1.25 + PALE * 0.35) * bmask * bfade;
        }
    }

    // Diagonal crack slash bursts right as Clove returns from death.
    float crack_t = (t - 0.42) / 0.34;
    if (crack_t > 0.0 && crack_t < 1.0) {
        float line = abs(p.y - 0.20 * p.x + 0.01);
        float streak = exp(-line / 0.004) * smoothstep(-0.65, -0.08, p.x - crack_t * 0.9) * (1.0 - crack_t);
        scene.rgb += mix(ROSE, PALE, 0.5) * streak * 1.2;
    }

    COLOR = scene * fade_in * fade_out;
}
