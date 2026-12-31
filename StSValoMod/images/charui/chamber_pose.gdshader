shader_type canvas_item;
uniform sampler2D fire : source_color, filter_linear, repeat_disable;
uniform float strike = 0.0;
uniform float kick = 0.0;
uniform float recoil = 0.0;
uniform float ult = 0.0;

vec2 turn(vec2 p, vec2 pivot, float angle) {
    float c = cos(angle);
    float s = sin(angle);
    return pivot + mat2(vec2(c, s), vec2(-s, c)) * (p - pivot);
}

varying vec4 tint;
void vertex() {
    tint = COLOR;
    float breath = sin(TIME * 1.86);
    if (strike > 0.17) {
        // Use one hand and pistol throughout the draw, shot and recovery.
        vec2 p = UV * 724.0;
        float bend = 1.0 - smoothstep(0.47, 0.84, strike);
        float sleeve = 1.0 - smoothstep(161.0, 225.0, p.y);
        float arm = smoothstep(286.0, 331.0, p.x) * sleeve;
        vec2 q = turn(p, vec2(477.0, 114.0), -0.12 * kick * sleeve * smoothstep(421.0, 462.0, p.x));
        q = turn(q, vec2(393.0, 124.0), -1.24 * bend * sleeve * smoothstep(368.0, 413.0, p.x));
        q = turn(q, vec2(307.0, 131.0), arm * (0.65 * bend - 0.065 * kick));
        q += (1.0 - smoothstep(325.0, 615.0, p.y)) *
             vec2(6.0 - 21.0 * kick - 42.0 * recoil, 11.0 * kick + 24.0 * recoil);
        VERTEX = (q - vec2(263.0, 711.0)) * 0.46;
    } else {
        vec2 p = UV * vec2(587.0, 900.0);
        float inspect = 1.0 - smoothstep(0.0, 1.42, abs(mod(TIME, 5.6) - 2.1));
        float torso = 1.0 - smoothstep(216.0, 335.0, p.y);
        float head = 1.0 - smoothstep(106.0, 170.0, p.y);
        vec2 q = turn(p, vec2(306.0, 121.0), head * (-0.21 * inspect - 0.12 * ult + 0.02 * breath));
        q = turn(q, vec2(319.0, 350.0), torso * (-0.038 * inspect - 0.12 * recoil));
        q.y -= torso * (6.0 * breath + 14.0 * ult);
        q += (1.0 - smoothstep(408.0, 766.0, p.y)) * vec2(-29.0 * recoil, 19.0 * recoil + 32.0 * strike);

        // The grip and rifle pivot together around the butt, anchored to the floor.
        float rifle = (1.0 - smoothstep(236.0, 278.0, p.x)) * smoothstep(193.0, 263.0, p.y);
        vec2 gun = turn(p, vec2(223.0, 869.0), -0.046 * inspect - 0.048 * recoil - 0.035 * ult);
        q = mix(q, gun, rifle);
        VERTEX = (q - vec2(300.0, 880.0)) * 0.37;
    }
}

void fragment() {
    if (strike > 0.17) {
        if (strike <= 0.83 && UV.x * 724.0 > 595.0) { discard; }
        COLOR = tint * texture(fire, vec2(UV.x * 0.5, UV.y));
    }
    COLOR.rgb += vec3(0.5, 0.13, 0.06) * recoil + vec3(1.0, 0.68, 0.24) * ult;
}
