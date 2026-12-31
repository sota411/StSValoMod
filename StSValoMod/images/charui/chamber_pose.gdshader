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
    float t = TIME * 1.86;
    float breath = sin(t);
    float sway = sin(0.68 * t);
    if (strike > 0.17) {
        vec2 p = UV * 724.0;
        float body = 1.0 - smoothstep(270.0, 615.0, p.y);
        float arm = smoothstep(279.0, 344.0, p.x) * (1.0 - smoothstep(202.0, 272.0, p.y));
        float raise = strike > 0.83 ? -0.085 * kick : 0.38 * (0.6 - strike);
        vec2 q = turn(p, vec2(303.0, 127.0), arm * raise);
        q += body * vec2(6.0 - 21.0 * kick - 42.0 * recoil, 11.0 * kick + 24.0 * recoil);
        VERTEX = (q - vec2(263.0, 711.0)) * 0.46;
    } else {
        vec2 p = UV * vec2(587.0, 900.0);
        float torso = 1.0 - smoothstep(270.0, 445.0, p.y);
        float head = 1.0 - smoothstep(102.0, 162.0, p.y);
        float legs = 1.0 - smoothstep(365.0, 769.0, p.y);
        vec2 q = turn(p, vec2(306.0, 121.0), head * (0.064 * sin(t - 1.0) - 0.12 * ult));
        q = turn(q, vec2(319.0, 350.0), torso * (0.044 * sway - 0.14 * recoil - 0.24 * strike));
        q += legs * vec2(15.0 * sway - 36.0 * recoil, 20.0 * recoil + 55.0 * strike);
        q.y -= torso * (9.0 * breath + 14.0 * ult);
        q.x += smoothstep(361.0, 447.0, p.x) * torso * 11.0 * sin(t - 0.55);

        // Keep the rifle rigid from the grip to its planted stock.
        float rifle = (1.0 - smoothstep(228.0, 275.0, p.x)) * smoothstep(193.0, 265.0, p.y);
        vec2 gun = turn(p, vec2(223.0, 869.0), 0.030 * sin(t * 0.68 - 0.42) - 0.059 * recoil - 0.046 * ult);
        q = mix(q, gun, rifle);
        VERTEX = (q - vec2(300.0, 880.0)) * 0.37;
    }
}

void fragment() {
    if (strike > 0.17) {
        COLOR = tint * texture(fire, vec2((UV.x + step(strike, 0.83)) * 0.5, UV.y));
    }
    COLOR.rgb += vec3(0.5, 0.13, 0.06) * recoil + vec3(1.0, 0.68, 0.24) * ult;
}
