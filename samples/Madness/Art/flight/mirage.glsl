// A city that is not there, and behind it the mountains that are. Nothing in it is quite as dark as stone, because the light has come a long way through ice dust.
// Vertex color of the mountains: how far back, how high, 1 in b. instance of the towers: a number of its own, how far back its row stands, how tall it is.
void unlit(inout Unlit u, SurfaceInput i) {
    vec3 n = normalize(i.normal); float lit = clamp(dot(n, sunward.xyz) * 1.2 + .1, 0., 1.), t = i.time; vec3 air = skylight.rgb * vec3(1.02, .95, .92) * .60 + sunshine.rgb * .05, dark = air * vec3(.03, .04, .09), warm = sunshine.rgb * vec3(.060, .034, .024) + air * .10;
    if (quake.x <= 0.) {
        // Ribs run down from the peaks to both sides, and snow lies on what leans back.
        float up = i.position.y - quake.z, x = i.position.x, bent = noise2(vec2(x / 420., up / 300.)) * 260., rock = noise2(vec2((x + up * .8 + bent) / 130., up / 420.)) * .5 + noise2(vec2((x - up * .7 - bent) / 90., up / 300.)) * .5, foot = smoothstep(-120., 420., up);
        vec3 c = mix(dark, warm, clamp(.25 + lit, 0., 1.) * smoothstep(.44, .60, rock)); c = mix(c, air, 0.03 + .22 * i.color.r + .24 * (1. - foot)) * .5; float a = quake.w * mix(.25, .98, foot) * i.color.b; u.color = c * a; u.alpha = a; return;
    }
    float down = quake.z - i.position.y, back = i.instance.y; // Rows of windows and courses, no more than a grain.
    float course = noise2(vec2(i.position.x / 40., i.position.y / 26.)), window = step(.62, noise2(floor(vec2(i.uv.x * 40., i.position.y / 34.)) * 1.7)) * .35; vec3 c = mix(dark, warm, lit * (.65 + .5 * course)); c *= 1. - window; c = mix(c * .24, air * .42, .02 + .16 * back);
    // Bands in which the light does not arrive, and a line above which it is only haze.
    float band = smoothstep(.20, .46, noise2(vec2(i.position.x / 5200., i.position.y / 120. - t * .22)) * .75 + noise2(vec2(i.position.x / 1300. + t * .1, i.position.y / 40.)) * .25), root = smoothstep(-300., 700., down), rises = smoothstep(0., 1., quake.w * 2.2 - .6 * (1. - down / 4200.) - .5 * i.instance.x);
    float tears = noise2(vec2(i.position.x / 700., i.position.y / 90.)) * .6 + noise2(vec2(i.position.x / 160., i.position.y / 35.)) * .4, holds = 1. - smoothstep(tears - .12, tears + .06, quake.y * 1.25);
    float a = .98 * mix(.66, 1., band) * root * rises * holds * (1. - .16 * back); u.color = c * a; u.alpha = a;
}
