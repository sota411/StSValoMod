shader_type canvas_item;
uniform float strike = 0.0;
uniform float recoil = 0.0;
uniform float ult = 0.0;
uniform bool selection = false;

varying vec4 tint;
void vertex() {
    tint = COLOR;
    vec2 point = (UV * vec2(587.0, 900.0) - vec2(285.0, 892.0)) * 0.37;
    float chest = smoothstep(75.0, 215.0, -point.y);
    float head = smoothstep(264.0, 305.0, -point.y);
    float inhale = sin(TIME * 2.05);
    point.y += (9.0 * recoil - 2.1 * inhale - 4.0 * ult) * chest;
    point.x += (1.7 * inhale - 18.0 * recoil + 30.0 * strike) * chest;
    point.x += head * sin(TIME * 1.4 + 0.35) * 1.4;
    if (selection) {
        float sway = sin(TIME * 1.4);
        point.x += 3.4 * sway * chest;
        point.y -= 2.4 * inhale * chest;
        float hair = smoothstep(0.49, 0.57, UV.x) * smoothstep(0.04, 0.14, UV.y)
                   * (1.0 - smoothstep(0.14, 0.20, UV.y));
        point.x += 2.7 * sin(TIME * 2.8 - UV.y * 12.0) * hair;
    }
    VERTEX = point;
}

void fragment() {
    COLOR.rgb += vec3(0.5, 0.13, 0.06) * recoil + vec3(0.65, 0.16, 1.0) * ult;
}
