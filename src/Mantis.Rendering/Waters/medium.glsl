// Light inside the water, for the surface and the view from below. The base factor is the color that the water
// scatters and the emission factor what each unit of it absorbs.

// Sun and sky that enter the water from above.
vec3 mediumLight() {
    vec3 ambient = vec3(.12);
    float strength = localLights[0].y;
    if (strength >= 0.) {
        float layers = ATLAS_LAYERS, pitch = float(textureSize(environmentMap, 0).x) / 6.;
        vec2 grid = vec2(6., 8. * layers);
        if (bakedLight[3].w > 0.) {
            pitch = bakedLight[3].w;
            grid = vec2(textureSize(environmentMap, 0)) / pitch;
        }
        ambient = strength * layerDiffuse(environmentFace(vec3(0., 1., 0.), pitch), 0., grid);
    }
    return ambient + skyLight[0].rgb * max(sun.y, 0.) * .7;
}

// Color of the water itself seen along a ray that starts at a depth below the surface.
vec3 mediumColor(float start, vec3 ray, float reach) {
    vec3 absorb = emissionNormal.rgb;
    // Most of the light comes from the first stretch of the ray, and dims with its depth.
    float at = max(start - ray.y * min(reach, 4.) * .5, 0.);
    vec3 toSun = unitOr(sun.xyz, vec3(0., 1., 0.));
    float forward = 1. + 1.2 * pow(max(dot(ray, normalize(toSun + vec3(0., 1.2, 0.))), 0.), 6.);
    return baseFactor.rgb * mediumLight() * exp(-absorb * at * .9) * forward;
}

// World position of the opaque surface at a screen position. Far away when there is none.
vec3 sceneAt(vec2 uv, vec3 ray) {
    float reach = sceneDistance(uv);
    if (reach > 1e8) return camera.xyz + ray * 1e5;
#ifdef WEB
    vec2 ndc = uv * 2. - 1.;
#else
    vec2 ndc = vec2(uv.x * 2. - 1., 1. - uv.y * 2.);
#endif
    vec4 far = cameraInverse * vec4(ndc, .5, 1.);
    return camera.xyz + normalize(far.xyz / far.w - camera.xyz) * reach;
}

// Focused light on the ground: two webs that drift apart. Averages to about one. The path of the view to p picks how
// sharp the web is.
float causticAt(vec3 p, float surface, float seconds, float path) {
    float depth = surface - p.y;
    if (finish.z <= 0. || depth <= 0. || sun.y <= .05) return 1.;
    vec2 q = p.xz + sun.xz / max(sun.y, .3) * depth;
    vec2 warp = (textureLod(grain, q * .17 + seconds * .013, 2.).rg - .5) * .1;
    float lod = max(log2(path * .16), 0.);
    float web = min(textureLod(grain, q * .37 + warp + seconds * vec2(.031, .019), lod).a,
        textureLod(grain, vec2(q.y, -q.x) * .31 - warp + seconds * vec2(-.026, .029), lod).a);
    float focus = smoothstep(0., .5, depth) * exp(-depth * .09) * finish.z;
    return 1. + focus * (web * 2.6 - .34);
}

// Haze lies in front of the water, but the engine adds it once more to what this function returns. Take out the haze
// that a color already has, or that it must not get.
vec3 withoutHaze(vec3 c, float dist, vec3 ray, float y) {
    if (fog.w <= 0.) return c;
    float light = max(0., dot(ray, sun.xyz));
    float air = 1. - exp(-fog.w * max(0., dist - 3.) * (.86 + .14 * clamp(1. - y * .05, 0., 1.)));
    vec3 color = srgbToLinear(hazeColor(light) + gold * (.42 * pow(light, 38.) + .29 * pow(light, 7.)));
    return max(c - color * air, vec3(0.)) / max(1. - air, .05);
}
