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
        // Keep the wrist, fingers and grip on one mesh. Both layers share the
        // same transform across the seam below the cuff.
        float cuff = 1.0 - smoothstep(240.0, 252.0, p.x - 8.0 * (1.0 - smoothstep(285.0, 310.0, p.y)));
        float sleeve = smoothstep(185.0, 260.0, p.y) * cuff;
        q = mix(q, gun, weapon ? 1.0 : sleeve * (1.0 - smoothstep(329.0, 347.0, p.y)));
        VERTEX = (q - vec2(300.0, 880.0)) * 0.37;
    }
}

void fragment() {
    if (strike > 0.17) {
        if (weapon || (strike <= 0.83 && UV.x * 724.0 > 595.0)) { discard; }
        COLOR = tint * texture(fire, vec2(UV.x * 0.5, UV.y));
    } else {
        vec2 p = UV * vec2(587.0, 900.0);
        float edge = p.y < 367.0 ? 252.0 : p.y < 403.0 ? 244.0 :
                     p.y < 444.0 ? 256.0 - 0.28 * abs(p.y - 419.0) :
                     p.y < 705.0 ? 245.0 + 0.055 * max(p.y - 505.0, 0.0) : 260.0;
        bool rifle = p.y > 316.0 && p.x < edge && (p.y < 518.0 || p.x > 209.0 || p.y > 625.0);
        if (weapon) {
            if (!rifle) { discard; }
        } else if (rifle) {
            // Continue the visible trouser folds behind the rifle to the knee.
            float outer = 185.0 + abs(p.y - 581.0) * (p.y < 581.0 ? 0.325 : 0.44);
            float inner = 241.0 + abs(p.y - 585.0) * 0.65;
            if (p.y < 378.0 || p.x < outer || p.x > inner) { discard; }
            float sample_x = max(259.0, edge + 2.0 + (edge - p.x) * 0.4);
            vec4 fold = texture(TEXTURE, vec2(sample_x, p.y - (edge - p.x) * 0.35) / vec2(587.0, 900.0));
            vec3 fabric = mix(vec3(0.12, 0.09, 0.09), fold.rgb, fold.a * (1.0 - smoothstep(493.0, 548.0, p.y)));
            if (p.x < outer + smoothstep(444.0, 530.0, p.y) * 17.0 && p.y < 613.0) { fabric = vec3(0.29, 0.28, 0.31); }
            if (p.x < outer + 2.0) { fabric = vec3(0.87, 0.87, 0.85); }
            COLOR = tint * vec4(fabric, 1.0);
        }
    }
    COLOR.rgb += vec3(0.5, 0.13, 0.06) * recoil + vec3(1.0, 0.68, 0.24) * ult;
}
