shader_type canvas_item;
uniform float strike = 0.0;
uniform float recoil = 0.0;
uniform float ult = 0.0;
uniform bool selection = false;

vec2 turn(vec2 p, vec2 pivot, float angle) {
    float c = cos(angle);
    float s = sin(angle);
    return pivot + mat2(vec2(c, s), vec2(-s, c)) * (p - pivot);
}

void vertex() {
    vec2 p = UV * vec2(587.0, 900.0);
    vec2 q = p;
    float t = TIME * 2.15;
    float breath = sin(t);
    float sway = sin(t * 0.56) * (selection ? 1.15 : 1.0);
    float cast = max(strike, 0.0);
    float draw = max(-strike, 0.0);
    float upper = 1.0 - smoothstep(290.0, 480.0, p.y);
    float planted = smoothstep(385.0, 752.0, p.y);

    // Open the collar from the elbows. Keep the face out of the wrist weights.
    float left = (1.0 - smoothstep(191.0, 242.0, p.x)) * smoothstep(68.0, 128.0, p.y);
    float right = smoothstep(321.0, 384.0, p.x) * smoothstep(103.0, 158.0, p.y);
    float arms = 1.0 - smoothstep(260.0, 319.0, p.y);
    float spread = 0.085 * sin(t - 0.62) + 0.16 * ult - 0.19 * draw;
    q = turn(q, vec2(162.0, 245.0), left * arms * (-spread - 0.18 * cast));
    q = turn(q, vec2(377.0, 272.0), right * arms * (spread + 0.26 * cast));
    q.x += arms * (right - left) * (7.0 * breath + 13.0 * ult + 12.0 * cast);

    float head = 1.0 - smoothstep(122.0, 183.0, p.y);
    float hair = smoothstep(283.0, 360.0, p.x) * smoothstep(23.0, 102.0, p.y);
    q.x += hair * head * (9.0 * sin(t * 1.5 - p.y * 0.015) - 7.0 * cast);
    q = turn(q, vec2(278.0, 144.0), head * (0.055 * sin(t - 0.8) - 0.14 * ult - 0.10 * recoil));
    q = turn(q, vec2(282.0, 365.0), upper * (0.055 * sway + 0.19 * strike - 0.15 * recoil));
    q.y -= upper * (10.0 * breath + 17.0 * ult);
    q += (1.0 - planted) * vec2(11.0 * sway + 64.0 * strike - 39.0 * recoil,
                                  21.0 * cast + 36.0 * draw + 24.0 * recoil);
    VERTEX = (q - vec2(285.0, 892.0)) * 0.37;
}

void fragment() {
    COLOR.rgb += vec3(0.5, 0.13, 0.06) * recoil + vec3(0.65, 0.16, 1.0) * ult;
}
