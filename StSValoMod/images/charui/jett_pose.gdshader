shader_type canvas_item;

// Joint coordinates are in the original 2615 x 3334 painting. Each mesh
// samples just its own piece; shared joints blend over a short overlap.
uniform float airborne : hint_range(0.0, 1.0) = 0.0;
uniform float strike : hint_range(-0.32, 1.0) = 0.0;
uniform float recoil : hint_range(0.0, 1.0) = 0.0;
uniform float landing : hint_range(0.0, 1.0) = 0.0;
uniform float blades : hint_range(0.0, 1.0) = 0.0;
uniform float ult : hint_range(0.0, 1.0) = 0.0;
uniform int layer = 0;

vec2 turn(vec2 p, vec2 pivot, float a) {
    float c = cos(a);
    float s = sin(a);
    return pivot + mat2(vec2(c, s), vec2(-s, c)) * (p - pivot);
}

varying vec4 tint;

void vertex() {
    tint = COLOR;
    if (layer == 6) {
        UV = (vec2(955.0, 1180.0) + UV * vec2(690.0, 280.0)) / vec2(2615.0, 3334.0);
    } else if (layer >= 3) {
        UV = (vec2(1508.0, 680.0) + UV * vec2(129.0, 310.0)) / vec2(2615.0, 3334.0);
    } else if (layer == 1) {
        UV = (vec2(1340.0, 650.0) + UV * vec2(620.0, 810.0)) / vec2(2615.0, 3334.0);
    } else if (layer == 2) {
        UV = (vec2(930.0, 1690.0) + UV * vec2(830.0, 1570.0)) / vec2(2615.0, 3334.0);
    }
    vec2 p = UV * vec2(2615.0, 3334.0);
    vec2 q = p;
    float breath = sin(TIME * 2.0);
    float gust = sin(TIME * 3.0);
    float lift = airborne;
    float crouch = 100.0 * landing + 42.0 * recoil;
    float lean = 0.029 * lift + 0.19 * strike - 0.14 * recoil + 0.009 * breath;
    float toss = 1.0 - smoothstep(0.0, 1.05, abs(mod(TIME, 4.3) - 1.5));
    float elbow = -0.39 * toss - 0.25 * lift - 0.12 * blades + 0.36 * strike;
    float wrist = 0.23 * toss - 0.26 * strike;
    vec2 hip = vec2(950.0, 1730.0);
    if (layer == 6) {
        q = turn(q, vec2(1350.0, 1360.0), wrist * smoothstep(1220.0, 1310.0, p.x));
        q = turn(q, vec2(1050.0, 1300.0), elbow);
    } else if (layer >= 3) {
        // Blade Storm: fan the spare knives behind the throwing shoulder.
        float slot = float(layer - 3);
        float drift = sin(TIME * 3.0 + slot * 1.4);
        vec2 center = vec2(1572.0, 835.0);
        q = turn(p, center, 0.89 + 0.29 * slot + 0.1 * drift) - center;
        q = q * blades + vec2(345.0 - 85.0 * slot, 535.0 + 340.0 * slot + 46.0 * drift);
        tint.a *= blades;
    } else if (layer == 1) {
        // The hovering blade and its air trail follow the wrist with a delay.
        q = turn(q, vec2(1580.0, 964.0), 0.18 * gust + 0.65 * toss + 1.18 * strike - 0.28 * blades);
        q += vec2(18.0 * gust + 548.0 * max(strike, 0.0) + 135.0 * toss + 90.0 * lift, 51.0 * sin(TIME * 3.0 - 0.6) - 102.0 * toss - 65.0 * blades - 240.0 * strike);
        q = turn(q, vec2(1050.0, 1300.0), elbow);
    } else if (layer == 2) {
        // Front thigh swings forward while the shin folds under it.
        float thigh = smoothstep(1740.0, 2020.0, p.y);
        float calf = smoothstep(2120.0, 2390.0, p.y);
        q = turn(q, vec2(1390.0, 2930.0), 0.29 * lift * smoothstep(2800.0, 3010.0, p.y));
        q = turn(q, vec2(1230.0, 2240.0), calf * (0.79 * lift + 0.16 * landing));
        q = turn(q, vec2(1050.0, 1800.0), thigh * (-0.65 * lift + 0.038 * lift * gust - 0.09 * landing));
    } else {
        float hair = (1.0 - smoothstep(730.0, 799.0, p.x)) * (1.0 - smoothstep(595.0, 645.0, p.y));
        q = turn(q, vec2(786.0, 514.0), hair * (0.21 * sin(TIME * 3.0 - 0.4) + 0.26 * lift + 0.28 * strike));
        float head = 1.0 - smoothstep(610.0, 820.0, p.y);
        q = turn(q, vec2(882.0, 680.0), head * (0.053 * sin(TIME * 2.0 + 0.7) - 0.09 * lift + 0.08 * recoil));
        float cloth = (1.0 - smoothstep(480.0, 650.0, p.x)) * smoothstep(1700.0, 2050.0, p.y);
        q = turn(q, vec2(680.0, 1780.0), cloth * (0.23 * sin(TIME * 3.0 - p.y * 0.005) + 0.33 * lift + 0.24 * strike));
        float leg = smoothstep(1830.0, 2130.0, p.y) * (1.0 - cloth);
        q = turn(q, vec2(703.0, 2900.0), smoothstep(2760.0, 3020.0, p.y) * 0.32 * lift);
        q = turn(q, vec2(735.0, 2280.0), smoothstep(2140.0, 2410.0, p.y) * (0.37 * lift + 0.13 * landing));
        q = turn(q, vec2(783.0, 1790.0), leg * (0.075 * lift - 0.067 * landing));
    }
    float upper = 1.0 - smoothstep(1470.0, 1820.0, p.y);
    q = turn(q, hip, lean * upper);
    q.y -= upper * (28.0 * breath + 35.0 * lift + 55.0 * ult);
    float planted = smoothstep(1820.0, 2940.0, p.y);
    q = mix(q, p, planted * (1.0 - lift));
    q += (1.0 - planted) * vec2(177.0 * strike - 154.0 * recoil + 6.0 * breath, crouch + 90.0 * max(-strike, 0.0));
    q += lift * vec2(34.0 * gust, -412.0 + 49.0 * sin(TIME * 3.0 - 0.4));
    // Local origin is the ground between the feet.
    VERTEX = (q - vec2(1070.0, 3208.0)) * 0.113;
}

void fragment() {
    vec2 p = UV * vec2(2615.0, 3334.0);
    bool floating = p.x > 1360.0 && p.y < 1440.0 && (
        p.y < 1210.0 || (p.y < 1286.0 && p.x < 1450.0 - (p.y - 1240.0) * 0.65)
        || p.x > 1625.0 || (p.y < 1246.0 && p.x > 1520.0) || (p.x > 1560.0 && p.y > 1370.0));
    bool front = p.y > 1710.0 && p.x > 943.0 + clamp((p.y - 1940.0) * 0.20, 0.0, 90.0);
    int piece = floating ? 1 : (front ? 2 : 0);
    bool forearm = p.x > 1007.0 && p.x < 1625.0 && !floating
                   && p.y > (p.x > 1370.0 ? 1210.0 : min(1310.0, 938.0 + 0.25 * p.x))
                   && p.y < min(1430.0, 1170.0 + 0.2 * p.x);
    if (layer == 6 && !forearm) { discard; }
    if (layer == 0 && forearm && p.x > 1090.0) { discard; }
    if (layer < 3 && piece != layer) { discard; }
    // Filter the high-resolution silhouette at combat scale, including alpha.
    vec2 dx = dFdx(UV) * 0.25;
    vec2 dy = dFdy(UV) * 0.25;
    COLOR = tint * 0.25 * (texture(TEXTURE, UV + dx + dy) + texture(TEXTURE, UV - dx + dy)
                         + texture(TEXTURE, UV + dx - dy) + texture(TEXTURE, UV - dx - dy));
    COLOR.rgb += vec3(0.32, 0.68, 0.85) * blades * (layer == 1 || (layer >= 3 && layer < 6) ? 0.62 : 0.085);
    COLOR.rgb += vec3(0.43, 0.14, 0.10) * recoil;
    COLOR.rgb += vec3(0.38, 0.86, 1.0) * ult * (0.55 + 0.25 * blades);
    COLOR.rgb += vec3(1.0, 0.82, 0.35) * ult * 0.14;
}
