shader_type canvas_item;
uniform sampler2D fire : source_color, filter_linear, repeat_disable;
uniform bool weapon = false;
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
        // Lead with the eyes, then tip the rifle out and settle it back.
        float phase = mod(TIME, 4.2);
        float inspect = smoothstep(0.0, 0.81, phase) - smoothstep(1.65, 2.85, phase);
        float reach = smoothstep(0.31, 1.38, phase) - smoothstep(1.83, 3.23, phase);
        float reset = smoothstep(2.85, 3.43, phase) - smoothstep(3.43, 4.2, phase);
        float torso = 1.0 - smoothstep(216.0, 335.0, p.y);
        float head = (1.0 - smoothstep(106.0, 170.0, p.y)) * (1.0 - smoothstep(337.0, 371.0, p.x));
        vec2 q = turn(p, vec2(306.0, 121.0), head * (-0.26 * inspect + 0.065 * reset - 0.12 * ult + 0.02 * breath));
        // Rotate the whole shoulder cap together and fade the motion toward the pocket.
        float arm = smoothstep(350.0, 378.0, p.x) * (1.0 - smoothstep(245.0, 345.0, p.y));
        q = turn(q, vec2(406.0, 153.0), arm * (-0.19 * reach + 0.08 * reset));
        q = turn(q, vec2(319.0, 350.0), torso * (-0.085 * reach + 0.035 * reset - 0.12 * recoil));
        q.y -= torso * (7.0 * breath + 14.0 * ult);
        q += (1.0 - smoothstep(408.0, 766.0, p.y)) * vec2(-29.0 * recoil, 19.0 * recoil + 32.0 * strike);

        // Only the sleeve blends into the grip. The leg behind the stock stays planted.
        vec2 gun = turn(p, vec2(223.0, 869.0), -0.107 * reach + 0.02 * reset - 0.048 * recoil - 0.035 * ult);
        float sleeve = smoothstep(170.0, 257.0, p.y) * (1.0 - smoothstep(231.0, 265.0, p.x));
        q = mix(q, gun, weapon ? 1.0 : sleeve * (1.0 - smoothstep(313.0, 342.0, p.y)));
        VERTEX = (q - vec2(300.0, 880.0)) * 0.37;
    }
}

void fragment() {
    if (strike > 0.17) {
        if (weapon || (strike <= 0.83 && UV.x * 724.0 > 595.0)) { discard; }
        COLOR = tint * texture(fire, vec2(UV.x * 0.5, UV.y));
    } else {
        vec2 p = UV * vec2(587.0, 900.0);
        float edge = p.y < 327.0 ? 242.0 : p.y < 368.0 ? 253.0 :
                     p.y < 405.0 ? 244.0 :
                     p.y < 451.0 ? 255.0 : p.y < 705.0 ? 243.0 + 0.055 * max(p.y - 505.0, 0.0) : 260.0;
        bool grip = p.y > 254.0 && p.x < edge && (p.y < 518.0 || p.x > 209.0 || p.y > 625.0);
        if (weapon) {
            if (!grip) { discard; }
        } else if (grip) {
            // Fill the strip of trouser visible when the rifle tips away.
            float knee = 185.0 + abs(p.y - 581.0) * (p.y < 581.0 ? 0.32 : 0.44);
            if (p.y < 396.0 || p.y > 762.0 || p.x < knee || p.x > 241.0 + abs(p.y - 585.0) * 0.65) { discard; }
            vec3 fabric = p.y < 480.0 ? vec3(0.21,0.16,0.15) : vec3(0.085,0.068,0.070);
            if (p.x < knee + 16.0 && p.y < 622.0) { fabric = vec3(0.29,0.28,0.31); }
            COLOR = vec4(fabric, 1.0);
        }
    }
    COLOR.rgb += vec3(0.5, 0.13, 0.06) * recoil + vec3(1.0, 0.68, 0.24) * ult;
}
