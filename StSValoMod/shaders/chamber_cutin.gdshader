shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;
uniform float elapsed = 0.0;

const vec3 GOLD = vec3(1.0, 0.68, 0.18);
const vec3 PALE = vec3(1.0, 0.95, 0.68);
const vec3 TRACER = vec3(1.0, 0.796, 0.322);
const vec3 VIOLET = vec3(0.60, 0.24, 1.0);
const vec3 DARK = vec3(0.018, 0.012, 0.032);

float octagon(vec2 p) {
    return max(max(abs(p.x), abs(p.y)), (abs(p.x) + abs(p.y)) * 0.70710678);
}

vec2 rotate(vec2 p, float a) {
    float c = cos(a);
    float s = sin(a);
    return vec2(c * p.x - s * p.y, s * p.x + c * p.y);
}

void fragment() {
    float t = elapsed;
    vec2 q = UV - 0.5;
    vec2 p = q * vec2(1.0, SCREEN_PIXEL_SIZE.x / SCREEN_PIXEL_SIZE.y);
    vec2 s = q * 2.0;
    float r = length(p);
    float a = atan(p.y, p.x + 0.00001);
    float fade_in = smoothstep(0.0, 0.10, t);
    float fade_out = 1.0 - smoothstep(1.04, 1.33, t + 0.05 * r);
    float active = smoothstep(0.0, 0.16, t) * (1.0 - smoothstep(1.02, 1.28, t));

    // Dark Art Deco backdrop with a rotating gold sunburst and diamond filigree.
    vec3 bg = DARK + vec3(0.04, 0.015, 0.065) * exp(-r * 5.5);
    float rays = pow(max(0.0, sin(a * 12.0 + t * 1.4)), 26.0);
    float ray_mask = smoothstep(0.03, 0.10, r) * (1.0 - smoothstep(0.22, 0.38, r));
    bg += GOLD * rays * ray_mask * 0.45 * active;
    vec2 lp = vec2(s.x + s.y, s.x - s.y) * 4.5;
    float lattice = (1.0 - smoothstep(0.0, 0.035, abs(fract(lp.x) - 0.5)))
                  + (1.0 - smoothstep(0.0, 0.035, abs(fract(lp.y) - 0.5)));
    bg += GOLD * lattice * 0.085 * smoothstep(0.28, 0.72, octagon(s)) * active;
    float cover = 0.90 * smoothstep(0.0, 0.10, t);
    vec4 scene = vec4(bg * cover, cover);

    // Golden Art Deco activation flash sweeps across (official Tour De Force equip flash).
    float flash_t = clamp((t - 0.08) / 0.26, 0.0, 1.0);
    float flash_vis = smoothstep(0.05, 0.13, t) * (1.0 - smoothstep(0.24, 0.38, t));
    float sweep_x = mix(-1.25, 1.25, flash_t);
    float band_center = s.y + 0.14 * s.x + 0.03 * sin(s.x * 14.0 + t * 30.0);
    float band_x = (s.x - sweep_x + 0.42) / 0.52;
    float band = exp(-band_center * band_center / 0.020) * exp(-band_x * band_x) * flash_vis;
    float deco = 0.55 + 0.45 * step(0.5, fract((s.x + s.y) * 8.0 - t * 7.0));
    scene.rgb += GOLD * band * deco * 1.4;
    scene.rgb += PALE * exp(-band_center * band_center / 0.003) * exp(-band_x * band_x) * flash_vis * 1.5;

    // Octagonal Tour De Force scope frame snaps in.
    float scope_snap = 1.0 - smoothstep(0.18, 0.34, t);
    float scope_vis = smoothstep(0.16, 0.30, t) * (1.0 - smoothstep(0.97, 1.22, t));
    vec2 sp = rotate(s, -0.06 * scope_snap);
    float scope_r = mix(0.86, 0.93, scope_snap);
    float oct = octagon(sp) / scope_r;
    float in_scope = 1.0 - smoothstep(0.96, 1.02, oct);
    scene.rgb *= mix(1.0, 0.20, (1.0 - in_scope) * scope_vis);
    float b1 = (oct - 1.0) / 0.016;
    float b2 = (oct - 0.95) / 0.010;
    float b3 = (oct - 1.0) / 0.07;
    float b4 = (oct - 0.90) / 0.008;
    float border = exp(-b1 * b1) + 0.55 * exp(-b2 * b2);
    scene.rgb += GOLD * (border * 1.6 + exp(-b3 * b3) * 0.30) * scope_vis;
    scene.rgb += GOLD * exp(-b4 * b4) * 0.25 * scope_vis;

    // Violet Tour De Force energy core charging behind the cut-in.
    float charge = smoothstep(0.16, 0.38, t) * (1.0 - smoothstep(0.58, 0.78, t));
    float core_r = length(p);
    float cr = (core_r - (0.115 + 0.025 * sin(t * 14.0))) / 0.007;
    float core_ring = exp(-cr * cr);
    scene.rgb += VIOLET * (core_ring * 0.45 + exp(-core_r * core_r * 130.0) * 0.25) * charge;

    // Cut-in face and rifle in the diagonal slit.
    float diagonal = p.y + 0.065 * p.x;
    float open = smoothstep(0.0, 0.15, t - 0.06 - 0.055 * p.x) * (1.0 - smoothstep(0.94, 1.18, t - 0.05 * p.x));
    float edge = 0.125 * open - abs(diagonal);
    float mask = smoothstep(0.0, 0.004, edge);
    float snap = pow(1.0 - smoothstep(0.04, 0.24, t), 3.0);
    float zoom = 1.13 + snap * 0.5 + 0.12 * t;
    vec2 uv = vec2(0.47 + 0.065 * t, 0.43) + p * vec2(1.0, 3.0) / zoom;
    vec3 face = texture(TEXTURE, uv).rgb;
    vec2 sight = (uv - vec2(0.54, 0.42)) * vec2(1.0, 0.333);
    float eye_ring = abs(length(sight) - (0.047 + 0.26 * snap + 0.015 * (1.0 - smoothstep(0.23, 0.4, t))));
    float crosshair = min(abs(sight.x), abs(sight.y));
    face += GOLD * (exp(-720.0 * eye_ring) + exp(-970.0 * crosshair)) * smoothstep(0.12, 0.22, t);
    float face_flash = exp(-26.0 * abs(t - 0.36));
    face += GOLD * face_flash * (0.48 + 4.0 * exp(-90.0 * length(sight)));
    face += PALE * face_flash * 0.35;
    scene = mix(scene, vec4(face, 1.0), mask);
    scene.rgb += GOLD * open * exp(-480.0 * abs(diagonal)) * 0.85;

    // Octagonal slow-field ripples (Tour De Force's golden field boundary).
    for (int i = 0; i < 2; i++) {
        float fi = float(i);
        float field_t = (t - 0.64 - fi * 0.10) / 0.52;
        if (field_t >= 0.0 && field_t <= 1.0) {
            float field_r = 0.12 + 1.05 * (1.0 - pow(1.0 - field_t, 3.0));
            float field_oct = octagon(s) / field_r;
            float fd = (field_oct - 1.0) / (0.024 + 0.012 * fi);
            float ring_line = exp(-fd * fd) * (1.0 - field_t) * (1.0 - 0.35 * fi);
            float fill = (1.0 - smoothstep(0.0, 1.0, field_oct)) * 0.06 * (1.0 - field_t) * (1.0 - fi);
            scene.rgb += GOLD * (ring_line * 1.5 + fill);
        }
    }

    // Tour De Force's golden tracer lingers across the frame after the shot.
    float shot_t = (t - 0.52) / 0.50;
    if (shot_t >= 0.0 && shot_t <= 1.0) {
        float fly = smoothstep(0.0, 0.22, shot_t);
        float head = mix(0.20, 0.85, fly);
        float along = p.x - head;
        float trail = smoothstep(-1.15, -0.05, along) * (1.0 - smoothstep(-0.01, 0.025, along));
        float afterglow = 1.0 - smoothstep(0.45, 1.0, shot_t);
        float beam_mask = trail * afterglow;
        float beam_y = p.y + 0.065 * p.x - 0.018;
        float beam_d = beam_y / 0.0055;
        float glow_d = abs(beam_y) / 0.030;
        float halo_d = abs(beam_y) / 0.080;
        float dark_d = beam_y / 0.045;
        scene.rgb *= 1.0 - 0.28 * exp(-dark_d * dark_d) * beam_mask;
        scene.rgb += TRACER * exp(-halo_d) * beam_mask * 0.55;
        scene.rgb += GOLD * exp(-glow_d) * beam_mask * 1.0;
        scene.rgb += PALE * exp(-beam_d * beam_d) * beam_mask * 2.2;
        float head_d = (p.x - head) / 0.035;
        scene.rgb += PALE * exp(-head_d * head_d) * exp(-beam_d * beam_d) * fly * afterglow * 2.2;
        float mote = pow(max(0.0, sin(p.x * 34.0 + p.y * 11.0 + t * 25.0)), 24.0);
        float mote_d = beam_y / 0.016;
        scene.rgb += VIOLET * mote * exp(-mote_d * mote_d) * beam_mask * 0.9;
        float fire_t = (t - 0.50) / 0.16;
        if (fire_t >= 0.0 && fire_t <= 1.0) {
            vec2 mp = p - vec2(0.20, 0.005);
            float m1 = mp.x / 0.075;
            float m2 = mp.y / 0.045;
            float flash = exp(-(m1 * m1 + m2 * m2)) * (1.0 - fire_t);
            float star = exp(-abs(mp.y) / 0.008) * exp(-abs(mp.x) / 0.10)
                       + exp(-abs(mp.x) / 0.008) * exp(-abs(mp.y) / 0.075);
            scene.rgb += PALE * (flash * 2.0 + star * 0.7) * (1.0 - fire_t);
            scene.rgb += GOLD * exp(-length(mp) * 6.0) * (1.0 - fire_t) * 0.7;
        }
    }
    COLOR = scene * fade_in * fade_out;
}
