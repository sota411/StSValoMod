shader_type canvas_item;

uniform bool chamber = false;
uniform bool fade = false;
uniform bool clove = false;
uniform bool portrait = false;
uniform float speed = 2.2;

varying vec4 tint;
varying float diagonal;

void vertex() {
    tint = COLOR;
    // Local pixels keep the sweep independent of sprite atlas regions.
    diagonal = (VERTEX.x + 0.48 * VERTEX.y) / (portrait ? 1020.0 : 510.0);
}

void fragment() {
    vec4 src = texture(TEXTURE, UV);
    float lum = dot(src.rgb, vec3(0.299, 0.587, 0.114));
    float phase = 6.283185 * diagonal - TIME * speed;
    float wave = 0.5 + 0.5 * sin(phase);
    float shine = smoothstep(0.56, 1.0, wave);
    float glint = smoothstep(0.978, 1.0, wave);
    if (portrait) {
        float gold = smoothstep(0.08, 0.30, src.g - src.b) * smoothstep(0.4, 0.8, src.r);
        float violet = smoothstep(0.18, 0.5, src.b - src.g) * smoothstep(0.5, 0.9, src.r);
        src.rgb += vec3(1.0, 0.91, 0.65) * gold * (0.16 * shine + 0.64 * glint);
        src.rgb += vec3(0.48, 0.32, 1.0) * violet * wave;
    } else {
        vec3 base = clove ? vec3(0.925, 0.282, 0.600) : fade ? vec3(0.42, 0.12, 0.87) : chamber ? vec3(1.0, 0.63, 0.12) : vec3(0.17, 0.78, 1.0);
        vec3 foil = clove ? vec3(0.369, 0.918, 0.831) : fade ? vec3(1.0, 0.16, 0.36) : chamber ? vec3(0.76, 0.36, 1.0) : vec3(1.0, 0.84, 0.42);
        vec3 metal = mix(base * (0.42 + 0.9 * lum), foil, shine * 0.72);
        metal += vec3(1.0, 0.96, 0.82) * (glint * 0.72 + 0.32 * smoothstep(0.62, 1.0, lum));
        // Keep the dark description field legible throughout the sweep.
        src.rgb = mix(base * lum * 1.3, metal * 1.12, smoothstep(0.19, 0.36, lum));
    }
    COLOR = src * tint;
}
