// Generated from Mantis.Sdl/Shaders by compile.sh. Edit the GLSL sources.
export const litVertex = `#version 300 es
#define WEB
#ifdef WEB
precision highp float;
#define VARY(n)
uniform mat4 viewProjection;
uniform mat4 lightViewProjection;
uniform vec4 eyeTime;
uniform vec4 sunExposure;
uniform vec4 flash;
uniform vec4 haze;
uniform vec4 material;
#else
#define VARY(n) layout(location=n)
layout(set=1, binding=0, std140) uniform Camera {
    mat4 viewProjection;
    mat4 lightViewProjection;
    vec4 eyeTime;
    vec4 sunExposure;
    vec4 flash;
    vec4 haze;
    vec4 material;
};
#endif
layout(location=0) in vec3 position;
layout(location=1) in vec3 normal;
layout(location=2) in vec4 color;
layout(location=3) in vec2 uv;
layout(location=4) in mat4 model;
layout(location=8) in vec4 tint;
#ifndef SHADOW
VARY(0) out vec4 albedo;
VARY(1) out vec2 coord;
VARY(2) out vec3 world;
VARY(3) out vec3 surfaceNormal;
VARY(4) out vec3 shadowCoord;
VARY(5) flat out vec4 camera;
VARY(6) flat out vec4 sun;
VARY(7) flat out vec4 pointSource;
VARY(8) flat out vec4 fog;
VARY(9) flat out float kind;
VARY(10) out vec3 screenPosition;
#endif

void main() {
    vec3 p = (model * vec4(position, 1.)).xyz;
    // Give leaves and meadow grasses the same moving silhouette in both passes.
    if (material.x == 1.) {
        float wave = sin(eyeTime.w * 1.85 + dot(p.xz, vec2(.83,.47)) + p.y*.61);
        p.xz += vec2(.085,.046) * wave * clamp(p.y*.18+.16, 0., 1.);
    }
#ifdef SHADOW
    gl_Position = lightViewProjection * vec4(p, 1.);
#else
    gl_Position = viewProjection * vec4(p, 1.);
    if (material.x == 7.) gl_Position.z = gl_Position.w;
    vec3 n = vec3(0.,1.,0.);
    // Inverse-transpose of an orthogonal basis with independent axis scales.
    if (dot(normal,normal) > .0001) {
        mat3 m = mat3(model);
        vec3 lengths = vec3(dot(m[0],m[0]), dot(m[1],m[1]), dot(m[2],m[2]));
        n = normalize(m * (normal / max(lengths,vec3(.0000001))));
    }
    world = p;
    surfaceNormal = n;
    albedo = color * tint;
    coord = uv;
    kind = material.x;
    camera = eyeTime;
    sun = sunExposure;
    pointSource = flash;
    fog = haze;
    screenPosition = gl_Position.xyw;
    shadowCoord = (lightViewProjection * vec4(p + n*.022, 1.)).xyz;
    shadowCoord.xy = shadowCoord.xy * .5 + .5;
#ifndef WEB
    shadowCoord.y = 1. - shadowCoord.y;
#endif
#endif
#ifdef WEB
    gl_Position.z = 2. * gl_Position.z - gl_Position.w;
#endif
}
`;
export const litFragment = `#version 300 es
#define WEB
#ifdef WEB
precision highp float;
precision highp int;
precision highp sampler2D;
#define VARY(n)
uniform sampler2D atlas;
uniform sampler2D shadowMap;
#else
#define VARY(n) layout(location=n)
layout(set=2, binding=0) uniform sampler2D atlas;
layout(set=2, binding=1) uniform sampler2D shadowMap;
#endif
VARY(0) in vec4 albedo;
VARY(1) in vec2 coord;
VARY(2) in vec3 world;
VARY(3) in vec3 surfaceNormal;
VARY(4) in vec3 shadowCoord;
VARY(5) flat in vec4 camera;
VARY(6) flat in vec4 sun;
VARY(7) flat in vec4 pointSource;
VARY(8) flat in vec4 fog;
VARY(9) flat in float kind;
VARY(10) in vec3 screenPosition;
layout(location=0) out vec4 pixel;

float hash21(vec2 p) {
    vec3 a = fract(vec3(p.xyx) * vec3(.1031,.1030,.0973));
    a += dot(a, a.yzx + 33.33);
    return fract((a.x + a.y) * a.z);
}
float noise2(vec2 p) {
    vec2 q = floor(p), f = fract(p);
    f = f*f*(3.-2.*f);
    return mix(mix(hash21(q),hash21(q+vec2(1,0)),f.x),
               mix(hash21(q+vec2(0,1)),hash21(q+vec2(1,1)),f.x),f.y);
}

float visibility(vec3 p) {
    vec2 edge = min(p.xy, 1.-p.xy);
    float fade = smoothstep(.0,.065,min(edge.x,edge.y));
    if (fade == 0. || p.z < 0. || p.z > 1.) return 1.;
    vec2 d = .78 / vec2(textureSize(shadowMap,0));
    // Four rotated depth tests and a central tap. The vertex offset follows the normal.
    float z = p.z - .00024;
    float v = step(z, texture(shadowMap,p.xy).r);
    vec2 a = d*vec2(.53,1.23), b = d*vec2(1.23,-.53);
    v += step(z,texture(shadowMap,p.xy+a).r) + step(z,texture(shadowMap,p.xy-a).r);
    v += step(z,texture(shadowMap,p.xy+b).r) + step(z,texture(shadowMap,p.xy-b).r);
    return mix(1.,v*.2,fade);
}

const vec3 gold = vec3(1.,.725,.386);
vec3 sky(vec3 dir, float light) {
    float up = max(dir.y,0.);
    vec3 c = mix(fog.rgb, vec3(.23,.53,.74),smoothstep(0.,.54,up));
    c = mix(c,vec3(.105,.275,.52),smoothstep(.46,1.,up));
    float halo = pow(light,9.);
    c += vec3(.39,.205,.035)*halo;
    // A slowly moving cloud sheet with warm edges and cooler undersides.
    vec2 st = dir.xz * (1.65/(up+.085)) + vec2(camera.w*.009,0.);
    float cloud = .55*noise2(st) + .29*noise2(st*2.15) + .16*noise2(st*5.2);
    float cover = smoothstep(.48,.72,cloud)*smoothstep(.015,.19,up);
    vec3 cloudTint = mix(vec3(1.,.904,.766), vec3(.606,.655,.733), smoothstep(.54,.75,cloud));
    c = mix(c, cloudTint+halo*vec3(.28,.152,.025),cover*.85);
    c += gold*(pow(light,74.)*.55 + .62*pow(light,580.));
    return c + vec3(2.) * smoothstep(.99965,.99978,light);
}

// Shoulder rolloff in display space. Keep chroma in the highlights.
vec3 grade(vec3 c, vec2 ndc) {
    c *= sun.w;
    vec3 toe = max(vec3(0.), c-.68);
    c = min(c,vec3(.68)) + .34*toe/(toe+.34);
    c = (c - .43) * 1.105 + .43;
    c = mix(vec3(dot(c,vec3(.24,.67,.09))), c, 1.11);
    c += vec3(.012,.021,.046)*(1.-smoothstep(.0,.52,c.b));
    return c*(1.-.105*dot(ndc,ndc));
}

void main() {
    vec3 path = world-camera.xyz;
    float dist = max(.001,length(path));
    vec3 ray = path/dist;
    float light = max(0.,dot(ray,sun.xyz));
    vec2 ndc = screenPosition.xy/screenPosition.z;
    if (kind == 7.) {
        pixel = vec4(grade(sky(ray,light),ndc),1.);
        return;
    }
    vec4 base = albedo * texture(atlas,coord);
    vec3 n = normalize(surfaceNormal);
    vec3 h = normalize(sun.xyz-ray);
    vec3 rgb = base.rgb;
    float shadow = visibility(shadowCoord);
    float daylight = max(0.,dot(n,sun.xyz));
    float time = camera.w;
    vec2 plane = world.xz + vec2(.371,1.033)*world.y;
    float detail = hash21(floor(plane*24.))-.5;
    float mottling = noise2(plane*2.4)-.5;
    float local = 1. + .094*detail + .115*mottling;
    float flashDist = length(world - pointSource.xyz);
    float heat = pointSource.w / (1.+flashDist*flashDist*.11);
    vec3 c;
    if (kind == 2.) {
        // Moving wave normals, sky reflection, broken sun glitter and darker river depths.
        vec2 p = world.xz;
        float wave = noise2(p*vec2(1.9,9.) + vec2(time*.55,time*.87));
        float swell = sin(p.y*5.+p.x*2.1+time*2.4);
        vec3 wn = normalize(vec3(.07*swell+.14*(wave-.5),1.,.21*(wave-.5)+.038*swell));
        vec3 r = reflect(ray,wn);
        float fresnel = .14+.78*pow(1.-clamp(dot(wn,-ray),0.,1.),3.);
        float glint = pow(max(dot(r,sun.xyz),0.),138.);
        c = mix(rgb*(.63+wave*.17),mix(fog.rgb,vec3(.25,.49,.61),clamp(r.y*1.9,0.,1.)),fresnel);
        c = c*(.55+.45*shadow) + (glint*2.1+.22*pow(light,9.))*gold*shadow;
    } else if (kind == 3.) {
        c = rgb * 1.63 + vec3(.07,.044,.008);
    } else if (kind == 5.) {
        c = rgb*(.76+.24*shadow)+gold*heat*.93;
    } else {
        if (kind == 6.) local += .13*(noise2(plane*vec2(3.,29.))-.5);
        vec3 ambient = mix(vec3(.35,.30,.34),vec3(.67,.774,.924),.5+.5*n.y);
        ambient *= .84+.16*smoothstep(0.,1.3,world.y);
        vec3 direct = vec3(1.04,.66,.314)*daylight;
        if (kind == 1.) {
            direct += gold*.35*pow(light,3.5);
            ambient *= vec3(.94,1.04,.9);
        }
        // Soft sky wrap keeps faces and gear readable under awnings.
        ambient += vec3(.122,.114,.106) * max(dot(-ray,n),0.) * (1.-smoothstep(1.,8.,dist));
        c = rgb * (ambient + shadow*direct)*local;
        if (kind == 4. && n.y>.8) {
            float wet = smoothstep(.31,.64,noise2(world.xz*.54)+mottling*.16);
            float sheen = pow(1.-min(1.,abs(dot(n,ray))),3.);
            c *= 1.-.23*wet;
            c += wet * vec3(.23,.273,.292)*sheen*(.75+detail*.32);
            c += gold * shadow * pow(max(dot(n,h)+.022*mottling,0.),74.)*(.10+.64*wet);
        }
        c += heat * (rgb+vec3(.22)) * vec3(1.45,.57,.12);
        c += vec3(.26,.146,.07)*shadow*pow(max(1.-abs(dot(ray,n)),0.),3.)*light;
    }
    float air = 1.-exp(-fog.w*max(0.,dist-3.)*(.86+.14*clamp(1.-world.y*.05,.0,1.)));
    vec3 airColor = mix(vec3(.53,.645,.728),fog.rgb,.26+.74*pow(light,4.));
    c = mix(c,airColor,air);
    c += gold*(.42*pow(light,38.)+.29*pow(light,7.))*(air+.055);
    pixel = vec4(grade(c,ndc),base.a);
}
`;
export const shadowFragment = `#version 300 es
#define WEB
#ifdef WEB
precision highp float;
#endif
void main() { }
`;
export const shadowVertex = litVertex.replace("#define WEB", "#define WEB\n#define SHADOW");
