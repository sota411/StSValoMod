shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;

uniform float progress;
uniform float aspect;

float hash(vec2 p) {
    vec3 q = fract(p.xyx * vec3(.1031, .1030, .0973));
    q += dot(q, q.yzx + 33.33);
    return fract((q.x + q.y) * q.z);
}

float mist(vec2 p) {
    vec2 i = floor(p), f = fract(p);
    f = f*f*(3.0-2.0*f);
    return mix(mix(hash(i), hash(i+vec2(1,0)), f.x),
               mix(hash(i+vec2(0,1)), hash(i+vec2(1,1)), f.x), f.y);
}

void fragment() {
    vec2 p = (UV - vec2(.5,.63))*vec2(aspect,1.);
    float t = progress;
    float surge = smoothstep(0.,.23,t);
    float blast = max(0.,(t-.23)/.77);
    float radius = .035 + 1.56*blast*(1.7-.7*blast);
    // Upper silhouette is spherical. The near edge meets the floor in perspective.
    vec2 v = vec2(p.x, p.y + 2.65*max(0.,p.y));
    float d = max(length(v),.0001);
    float edge = d - radius;
    float front = smoothstep(.22,.29,t);
    float inside = (1.-smoothstep(-.004,.002,edge))*front;
    // Scroll smoke across the curved surface, with a thin white contact ring.
    vec2 uv = p/radius;
    uv.y += .22*uv.x*uv.x;
    float n = mist(uv*vec2(2.4,4.)+t);
    float vein = abs(mist(uv*vec2(2.,5.)+n*.85-t)-.48);
    float smoke = exp(-vein*29.)*(.04+.27*n);
    float light = inside*(.005 + smoke + .17*exp(-abs(edge)*80.));
    light += front*exp(-abs(edge)*230.)*smoothstep(-.04,.05,p.y);
    vec2 cell = (p-vec2(0.,-.1))*5./max(radius,.28);
    vec2 id = floor(cell);
    float spark = length(fract(cell)-.15-.7*vec2(hash(id),hash(id+4.)));
    light += inside*step(.62,hash(id-2.))*(exp(-spark*15.)*.56+exp(-spark*62.)*2.);
    float charge = surge*(1.-smoothstep(.23,.34,t));
    vec2 q = p+vec2(0.,.1);
    float dist = length(q);
    float streak = mist(normalize(q+vec2(.00001))*95.);
    light += charge*(.22 + .7*exp(-dist*9.) + pow(streak,12.)*2.*exp(-dist*2.));
    light += charge*.44*exp(-abs(dist-.45*(1.-surge))*96.);
    float fade = 1.-smoothstep(.72,1.,t);
    COLOR = vec4(vec3(light), max(inside,.32*charge))*fade;
}
