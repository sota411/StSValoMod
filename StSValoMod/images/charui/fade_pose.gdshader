shader_type canvas_item;
uniform float strike = 0.0;
uniform float recoil = 0.0;
uniform float ult = 0.0;
uniform bool forearms = false;

vec2 turn(vec2 p, vec2 pivot, float angle) {
    float c = cos(angle);
    float s = sin(angle);
    return pivot + mat2(vec2(c, s), vec2(-s, c)) * (p - pivot);
}

void vertex() {
    vec2 p = UV * vec2(587.0, 900.0);
    vec2 q = p;
    float breath = sin(TIME * 2.1);
    // Loosen the collar one hand at a time, then rest between gestures.
    float reach = max(strike, 0.0);
    float left = 1.0 - smoothstep(0.0, 1.25, abs(mod(TIME, 6.4) - 1.6));
    float right = 1.0 - smoothstep(0.0, 1.5, abs(mod(TIME, 6.4) - 4.3));
    float upper = 1.0 - smoothstep(303.0, 465.0, p.y);
    if (forearms) {
        if (p.x < 280.0) {
            q = turn(q, vec2(222.0, 170.0), -0.13 * left + 0.12 * recoil);
            q = turn(q, vec2(161.0, 242.0), -0.35 * left - 0.50 * ult - 0.30 * strike);
        } else {
            q = turn(q, vec2(371.0, 189.0), 0.21 * right + 0.27 * reach);
            q = turn(q, vec2(379.0, 270.0), 0.39 * right + 0.48 * ult + 1.05 * reach);
        }
        upper = 1.0;
    } else {
        float head = 1.0 - smoothstep(127.0, 180.0, p.y);
        q = turn(q, vec2(279.0, 145.0), head * (0.09 * left - 0.14 * right - 0.19 * ult + 0.12 * recoil));
    }
    q = turn(q, vec2(282.0, 365.0), upper * (0.015 * breath + 0.14 * strike - 0.14 * recoil));
    q.y -= upper * (5.0 * breath + 12.0 * ult);
    q += (1.0 - smoothstep(385.0, 752.0, p.y)) *
         vec2(44.0 * strike - 32.0 * recoil, 22.0 * abs(strike) + 24.0 * recoil);
    VERTEX = (q - vec2(285.0, 892.0)) * 0.37;
}

void fragment() {
    // Trace the glove and sleeve edges in the source portrait. Overlap at the elbows.
    vec2 p = UV * vec2(587.0, 900.0);
    bool left = p.y > 112.0 && p.y < 269.0 && p.x > min(207.0, 416.0 - 1.15 * p.y)
                && p.x < min(243.0, 374.0 - 0.74 * p.y);
    bool right = p.y > 126.0 && p.y < 307.0 && p.x > clamp(258.0 + 0.56 * p.y, 339.0, 362.0)
                 && p.x < 416.0 && (p.y > 153.0 || p.x < 375.0);
    if (forearms) {
        if (!left && !right) { discard; }
        if (left && p.y < 112.0 + 0.55 * abs(p.x - 222.0)) { discard; }
        if (right && p.y < 126.0 + 0.65 * abs(p.x - 359.0)) { discard; }
    } else {
        // Reconstruct the upper sleeves hidden behind the original fists.
        bool is_left = p.x < 280.0;
        vec2 shoulder = is_left ? vec2(212.0, 166.0) : vec2(353.0, 168.0);
        vec2 elbow = is_left ? vec2(161.0, 242.0) : vec2(379.0, 270.0);
        vec2 axis = normalize(elbow - shoulder);
        vec2 delta = p - shoulder;
        float along = dot(delta, axis);
        float side = dot(delta, vec2(axis.y, -axis.x)) * (is_left ? -1.0 : 1.0);
        float edge = length(delta - axis * clamp(along, 0.0, distance(elbow, shoulder)));
        if (!is_left && p.x >= 375.0 && p.y < 154.0) { discard; }
        if (left || right || edge < 24.0) {
            if (edge > 24.0) {
                float collar = is_left ? 102.0 + (p.x - 207.0) * 0.86 : 150.0 - (p.x - 340.0) * 0.6;
                if (side > 0.0 || p.y < collar || p.y > 206.0) { discard; }
                COLOR = vec4(p.y < collar + 5.0 ? vec3(0.27, 0.31, 0.41) : vec3(0.085, 0.077, 0.14), 1.0);
            } else {
                vec3 cloth = side < -7.0 ? vec3(0.06, 0.05, 0.10) : vec3(0.12, 0.11, 0.20);
                if (side > 10.0 && along < 63.0) { cloth = vec3(0.20, 0.21, 0.36); }
                if (along < 12.0 - 0.42 * side) { cloth = vec3(0.24, 0.27, 0.41); }
                if (edge > 20.0) { cloth = side > 0.0 && along < 54.0 ? vec3(0.55, 0.62, 0.82) : vec3(0.04, 0.03, 0.08); }
                COLOR = vec4(cloth, 1.0);
            }
        }
    }
    COLOR.rgb += vec3(0.5, 0.13, 0.06) * recoil + vec3(0.65, 0.16, 1.0) * ult;
}
