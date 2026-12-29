shader_type canvas_item;
uniform sampler2D fire : source_color, filter_linear, repeat_disable;
uniform float strike = 0.0;
uniform float recoil = 0.0;
uniform float ult = 0.0;

varying vec4 tint;
void vertex() {
    tint = COLOR;
    bool shooting = strike > 0.17;
    vec2 point = shooting ? (UV * 724.0 - vec2(263.0, 711.0)) * 0.46
                          : (UV * vec2(587.0, 900.0) - vec2(300.0, 880.0)) * 0.37;
    float chest = smoothstep(75.0, 215.0, -point.y);
    float head = smoothstep(264.0, 305.0, -point.y);
    float inhale = sin(TIME * 2.05);
    point.y += (9.0 * recoil - 2.1 * inhale - 4.0 * ult) * chest;
    point.x += (1.7 * inhale - 18.0 * recoil + 6.0 * strike) * chest;
    point.x += head * sin(TIME * 1.4 + 0.35) * 1.4;
    VERTEX = point;
}

void fragment() {
    if (strike > 0.17) {
        COLOR = tint * texture(fire, vec2((UV.x + step(strike, 0.83)) * 0.5, UV.y));
    }
    COLOR.rgb += vec3(0.5, 0.13, 0.06) * recoil + vec3(1.0, 0.68, 0.24) * ult;
}
