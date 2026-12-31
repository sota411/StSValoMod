shader_type canvas_item;
render_mode unshaded;

uniform float elapsed = -1.0;

void fragment() {
    if (elapsed >= 0.0) {
        // Keep the puncture above the type plaque, on the weapon itself.
        vec2 p = (UV - vec2(0.5, 0.375)) * vec2(1.0, 1.408);
        float r = length(p);
        float a = atan(p.y, p.x + 0.00001);
        float flash = exp(-elapsed * 19.0);
        float heat = exp(-elapsed * 7.5);
        float jag = sin(5.0*a) * 0.003 + sin(13.0*a + 1.3) * 0.005 + sin(31.0*a) * 0.002;
        float edge = r - 0.066 - jag * 0.65;
        float torn = edge - 0.021 - jag * 0.8;
        float lip = 1.0 - smoothstep(-0.003, 0.003, torn);
        float facet = 0.5 + 0.5 * sin(17.0*a + 1.3);
        vec3 gold = vec3(1.0, 0.61, 0.12);
        vec3 paper = vec3(1.0, 0.92, 0.69);
        vec3 charred = vec3(0.065, 0.025, 0.055);
        vec3 rim = mix(charred, paper, clamp(facet * 0.72 - p.y * 4.0 + heat, 0.0, 1.0));
        rim *= smoothstep(0.0, 0.012, edge);
        float split = abs(sin(a * 5.5 + sin(a * 7.0) * 0.36 + sin(r * 83.0) * 0.12));
        float cracks = (1.0 - smoothstep(0.015, 0.12, split)) * (1.0 - smoothstep(0.09, 0.19 + jag * 3.0, r));
        vec3 col = mix(COLOR.rgb, charred, max(cracks, 0.85 * exp(-abs(torn) * 52.0)));
        col = mix(col, rim, lip);
        col += gold * exp(-abs(torn) * 99.0) * (0.65 + heat);
        float rays = pow(abs(cos(a * 6.0 + 0.4)), 24.0);
        float sparks = rays * exp(-abs(r - 0.08 - elapsed * 0.95) * 55.0);
        col += paper * sparks * heat * 1.8;
        float streak = exp(-abs(p.y + p.x * 0.32) * 135.0 - abs(p.x) * 5.0);
        col += flash * (paper * (2.0 * streak + 1.8 * exp(-r * 10.0)) + gold * rays * exp(-r * 5.0));
        COLOR = vec4(col, COLOR.a * max(flash, smoothstep(-0.003, 0.003, edge)));
    }
}
