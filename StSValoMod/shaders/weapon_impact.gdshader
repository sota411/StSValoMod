shader_type canvas_item;
render_mode unshaded;

uniform float elapsed = -1.0;

uniform float seed;

float hash(float x) {
    x = fract(x * 0.1031 + seed);
    x *= x + 33.33;
    return fract(x * (x + x));
}

// Linear interpolation keeps the corners of broken glass sharp.
float jagged(float x) {
    return mix(hash(floor(x)), hash(floor(x) + 1.0), fract(x)) - 0.5;
}

void fragment() {
    if (elapsed >= 0.0) {
        // Keep the puncture above the type plaque, on the weapon itself.
        vec2 p = (UV - vec2(0.5, 0.347)) * vec2(1.0, 1.408);
        float r = length(p);
        float a = atan(p.y, p.x + 0.00001);
        float flash = exp(-elapsed * 19.0);
        float heat = exp(-elapsed * 7.5);
        float turn = fract(a / TAU + seed);
        float chips = jagged(turn * 71.0);
        float radius = 0.168 * mix(0.45, 1.0, smoothstep(0.0, 0.055, elapsed));
        float edge = r - radius - 0.019 * jagged(turn * 19.0) - 0.025 * chips;
        float torn = edge - 0.017 - 0.019 * jagged(turn * 107.0);
        vec3 gold = vec3(1.0, 0.61, 0.12);
        vec3 paper = vec3(1.0, 0.92, 0.69);
        vec3 charred = vec3(0.045, 0.019, 0.047);

        // Long tapered fractures bend at irregular intervals and occasionally fork.
        float sector = turn * 9.0;
        float id = floor(sector);
        float bias = hash(id + 23.0) - 0.5;
        float reach = 0.33 + 0.32 * hash(id + 7.0);
        float travel = smoothstep(0.025, 0.16, elapsed);
        float tip = mix(0.17, reach, travel);
        float mask = (1.0 - smoothstep(tip - 0.04, tip, r))
                   * (1.0 - smoothstep(0.215, 0.31, abs(p.y)));
        float bend = jagged(r * 16.0 + id * 9.0);
        float line = (fract(sector) - 0.5 + 0.64 * bias) * r * (TAU / 9.0)
                   + 0.042 * bend + 0.009 * jagged(r * 55.0 + id);
        float fork = max(0.0, r - 0.21 - 0.09 * hash(id));
        float branch = line + sign(bias) * fork * (0.4 + 0.5 * bend);
        float width = mix(0.008 + 0.012 * hash(id + 4.0), 0.001, smoothstep(0.18, reach, r));
        float crack = min(abs(line) - width, abs(branch) - width * 0.4 + 0.012 * smoothstep(0.045, 0.14, fork));
        float split = 1.0 - smoothstep(-0.001, 0.003, crack);

        // Broken concentric arcs and short splinters cluster near the entry wound.
        float spoke = turn * 78.0 + 0.24 * jagged(r * 32.0 + floor(turn * 78.0));
        float lengthLimit = 0.19 + 0.17 * pow(hash(floor(spoke)), 2.0);
        float splinters = (1.0 - smoothstep(0.04, 0.18, abs(fract(spoke) - 0.5)))
                        * (1.0 - smoothstep(0.18, lengthLimit, r));
        float arc = r + 0.025 * jagged(turn * 17.0);
        float rings = min(abs(arc - 0.236), abs(arc - 0.304));
        float web = (1.0 - smoothstep(0.001, 0.005, rings)) * smoothstep(-0.18, 0.15, jagged(turn * 24.0 + r * 65.0));
        float damage = max(split, max(splinters, web)) * mask;
        vec3 col = mix(COLOR.rgb, charred, max(damage, 1.0 - smoothstep(0.0, 0.008, torn)));
        float reflection = 1.0 - smoothstep(0.0, 0.005, abs(line + width));
        col += mix(gold, paper, heat) * reflection * mask * (0.78 + heat);
        col += gold * exp(-abs(torn) * 92.0) * (0.65 + chips + 1.65 * heat);
        col += paper * exp(-abs(edge) * 145.0) * (0.4 + heat);
        float rays = pow(abs(cos(a * 6.0 + 0.4)), 24.0);
        float wave = r - 0.15 - elapsed * 1.65;
        float sparks = rays * exp(-abs(wave + 0.055 * sin(a * 9.0)) * 18.0);
        float burst = 1.0 - smoothstep(0.05, 0.22, elapsed);
        col += burst * (paper * sparks * 3.0 + gold * exp(-abs(wave) * 85.0));
        float streak = exp(-abs(p.y + p.x * 0.32) * 135.0 - abs(p.x) * 5.0);
        col += flash * (paper * (4.0 * streak + 2.8 * exp(-r * 6.0)) + gold * rays * 3.0 * exp(-r * 3.0));
        COLOR = vec4(col, COLOR.a * max(flash, smoothstep(-0.003, 0.003, edge)));
    }
}
