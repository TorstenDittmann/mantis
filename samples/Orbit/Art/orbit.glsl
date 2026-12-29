// Orbit. Coordinates rise from the bottom of the picture. All colors are linear.
float edgeMask(float distanceToEdge) {
    float w = max(fwidth(distanceToEdge), .0001);
    return 1. - smoothstep(-.5*w, .5*w, distanceToEdge);
}

float stars(vec2 p, float time) {
    vec2 cell = floor(p);
    float seed = hash21(cell);
    vec2 center = .2 + .6 * vec2(hash21(cell + 1.), hash21(cell + 5.));
    vec2 q = abs(fract(p) - center);
    float dotMask = 1. - smoothstep(.004, .029, length(q));
    float crossMask = 1. - smoothstep(.004,.024, min(q.x,q.y) + .14 * max(q.x,q.y));
    return step(.64, seed) * (.4 + .3 * cos(time + 60.*seed)) *
           (dotMask + step(.967, seed) * crossMask);
}

float crag(float x, float layer) {
    float a = 0.;
    for(int n=0; n<6; n++) {
        a += (noise2(vec2(x, layer)) - .5) * exp2(-.82*float(n));
        x = 2.09*x+8.;
    }
    return a;
}

// A near bank of pines. Narrow tiers leave gaps between the lower branches.
float pines(vec2 p, float bank) {
    float id = floor(p.x * 7.);
    float size = (.13 + .22 * hash21(vec2(id, 5.))) * smoothstep(.32, 1.52, abs(p.x));
    float y = (p.y - bank + .045) / max(.001, size);
    float x = abs(fract(p.x * 7.) - .5);
    float radius = (.31 + .16 * fract(y * 7.)) * (1. - y);
    float gap = max(x - max(radius, .032), max(y - 1., -y));
    return edgeMask(gap);
}

void unlit(inout Unlit u, SurfaceInput i) {
    vec2 p = i.uv * i.instance.xy;
    float time = i.time;
    float horizon = -.56;
    // Mirror the sky below the lake edge and break up the reflection with ripples.
    float depth = max(horizon-p.y, 0.);
    vec2 water = vec2(p.x*2., p.y*160. + 1.3*sin(time));
    float ripple = noise2(water) - .5;
    vec2 s = p + vec2(ripple*.054*depth, depth*(2.45+.32*ripple));

    float t = vgpuSteppedGradient((s.y+.42)*.72, 18);
    vec3 c = mix(vec3(1.,.34,.14), vec3(.146,.048,.225), smoothstep(.0,.55,t));
    c = mix(c, vec3(.011,.012,.062), smoothstep(.4,1.,t));
    c += stars(s*12., time) * vec3(.92,.76,.6) * smoothstep(-.22,.52,s.y);
    c += stars(41.*s+3., time) * .22 * smoothstep(-.1,.58,s.y);

    // The light moves in a slow loop. The bands and the cool side share one normal.
    vec2 q = s - vec2(.05, .225);
    q = mat2(.956,-.293,.293,.956)*q;
    float radius = .523;
    float d = length(q);
    vec3 n = vec3(q / radius, sqrt(max(0., 1. - dot(q,q)/(radius*radius))));
    float light = dot(n, normalize(vec3(-.82+.24*sin(time),.58,.2+.25*cos(time))));
    float band = vgpuBandedDiffuse(light, vec3(.08,.44,.8), vec4(.035,.42,.8,1.));
    vec3 tone = vgpuWarmCoolTone(light, vec3(.89,.125,.088), vec4(.28,.52,.092,.66));
    float latitude = q.y+.10*n.z+.01*noise2(vec2(q.x*5.,q.y*30.));
    float clouds = vgpuSteppedGradient(noise2(vec2(latitude*23.,8.)), 5);
    vec3 body = mix(vec3(.048,.016,.126),tone,.18+band*.82) * (.72+.34*clouds);
    body += vec3(.9,.37,.08) * (.1+band) * pow(1.-n.z, 3.);
    float disc = edgeMask(d-radius);
    c += vec3(.38,.1,.065)*exp(-10.*abs(d-radius));
    c = mix(c, body, disc);

    // Ring gaps and the many fine concentric stripes fade as the rings recede.
    float orbit = length(vec2(q.x,q.y*4.8));
    float rings = edgeMask(abs(orbit-.918)-.203) * (1.-edgeMask(abs(orbit-.98)-.018));
    rings += .8*edgeMask(abs(orbit-1.157)-.007) + .6*edgeMask(abs(orbit-.648)-.009);
    float ink = vgpuStripeMask(orbit*78.,.32);
    vec3 ring = mix(vec3(.63,.126,.14), vec3(1.,.74,.39), .5+.5*cos(orbit*11.));
    ring *= .77+.23*ink;
    ring *= mix(.22, 1., smoothstep(.738,.767,orbit));
    c = mix(c, ring, rings * (q.y < 0. ? 1. : 1.-disc));

    // A small moon, with a terminator on its right.
    vec2 m = (s-vec2(-1.04,.51+.026*sin(time)))/.092;
    float mlight = -.86*m.x+.5*m.y+.4*sqrt(max(0.,1.-dot(m,m)));
    vec3 moon = mix(vec3(.09,.04,.16), vec3(1.,.63,.36),
        vgpuBandedDiffuse(mlight,vec3(.18,.4,.82),vec4(.03,.35,.85,1.)));
    c = mix(c,moon,edgeMask(length(m)-1.));

    // Overlapping ridges with a clear opening above the lake.
    for (int k=0; k<5; k++) {
        float j = float(k);
        float y = -.25 - .092*j + (.1+.034*j)*abs(s.x) + .27*crag(s.x*(2.+j*.36)+10.*j, j+7.);
        vec3 hill = mix(vec3(.47,.092,.124),vec3(.029,.012,.071),sqrt(j*.25));
        hill += vec3(.21,.046,.025) * max(0.,1.-.27*j) * smoothstep(.0,.25,y-s.y);
        c = mix(c, hill, edgeMask(s.y-y));
    }
    float reflection = vgpuStripeMask(75.*p.y+.3*ripple,.62);
    c = mix(c, c.bgr*vec3(.09,.12,.28) + c*(.25+.36*reflection), edgeMask(p.y-horizon));
    float bank = -.896 + .13*p.x*p.x;
    float shore = bank + .08*crag(p.x*2.5,42.);
    c = mix(c,vec3(.008,.006,.034), max(pines(p, bank), edgeMask(p.y-shore)));
    u.color = c;
}
