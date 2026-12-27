// Things that lie on a trail. UV in metres. Vertex color: x what it is made of, y how light or worn it is, z a number of its own, w 1, or 0 in a groove that holds dirt.
//   0 bark, 1 straw, 2 glazed clay, 3 red lacquer, 4 paper, 5 rope, 6 stone, 7 cut wood, 8 charcoal and ink, 9 leaf, 10 cone, 11 bone white lacquer, 12 black lacquer, 13 rice, 14 bronze, 15 hair, 16 black feather, 17 white feather, 18 the red skin on a crane, 19 the winter coat of a hare, 20 the wet skin of a frog, 21 brown feather and fur
// Each has three clear tones of one family: shade, middle and light. What it is, its shape says.
void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    float kind = floor(i.color.x * 20. + .5), age = i.color.y, own = i.color.z, groove = clamp(i.color.w, 0., 1.), rough = .8, metal = 0., tone = age; vec2 q = i.uv + own * 7.;
    float part = noise2(q * vec2(34., 15.)); vec3 a, b, thin = vec3(0.);
    if (kind < .5) { a = vec3(.050, .034, .046); b = vec3(.175, .115, .082); tone = .6; }
    else if (kind < 1.5) { a = vec3(.24, .145, .070); b = vec3(.58, .43, .17); }
    else if (kind < 2.5) { tone = smoothstep(-.02, .02, age - .5 + .16 * (noise2(vec2(i.uv.x * 26., own)) - .5)); a = vec3(.27, .155, .100); b = vec3(.095, .052, .040); rough = mix(.8, .18, tone); }
    else if (kind < 3.5) { a = vec3(.085, .030, .040); b = vec3(.36, .035, .022); tone = .35 + .65 * age; rough = .24; }
    else if (kind < 4.5) { a = vec3(.50, .43, .39); b = vec3(.80, .73, .58); thin = vec3(.25, .20, .12); }
    else if (kind < 5.5) { a = vec3(.25, .165, .105); b = vec3(.50, .38, .19); }
    else if (kind < 6.5) { a = vec3(.085, .080, .115); b = vec3(.30, .275, .265); tone = .75 - .55 * age; rough = mix(.9, .25, age); }
    else if (kind < 7.5) { a = vec3(.20, .115, .085); b = vec3(.62, .42, .23); }
    else if (kind < 8.5) { a = vec3(.014, .012, .020); b = vec3(.030, .026, .036); }
    else if (kind < 9.5) { a = vec3(.22, .055, .030); b = vec3(.60, .235, .040); thin = vec3(.22, .08, .015); }
    else if (kind < 10.5) { a = vec3(.085, .044, .040); b = vec3(.33, .195, .105); }
    else if (kind < 11.5) { a = vec3(.36, .30, .29); b = vec3(.70, .64, .53); tone = .8; rough = .35; }
    else if (kind < 12.5) { a = vec3(.014, .011, .018); b = vec3(.034, .026, .040); rough = .2; }
    else if (kind < 13.5) { a = vec3(.56, .52, .50); b = vec3(.74, .71, .61); rough = .5; }
    else if (kind < 14.5) { a = vec3(.11, .23, .19); b = vec3(.52, .32, .12); metal = step(.5, age + .5 * (part - .5)); tone = metal; rough = mix(.8, .38, metal); }
    else if (kind < 15.5) { a = vec3(.075, .050, .060); b = vec3(.155, .108, .085); rough = .5; }
    else if (kind < 16.5) { a = vec3(.012, .010, .015); b = mix(vec3(.034, .025, .046), vec3(.018, .034, .042), smoothstep(.4, .7, abs(dot(n, i.view)) + own * .3)); rough = .4; }
    else if (kind < 17.5) { a = vec3(.47, .43, .47); b = vec3(.76, .73, .68); thin = vec3(.16, .15, .13); }
    else if (kind < 18.5) { a = vec3(.24, .030, .030); b = vec3(.48, .050, .030); rough = .55; }
    else if (kind < 19.5) { a = vec3(.44, .38, .38); b = vec3(.74, .71, .67); thin = vec3(.15, .14, .125); }
    else if (kind > 20.5) { a = vec3(.075, .046, .044); b = vec3(.31, .205, .125); thin = b * .15; }
    else { a = vec3(.52, .48, .33); b = mix(vec3(.120, .190, .040), vec3(.215, .130, .055), step(.55, own)); tone = smoothstep(.15, .45, age) * 1.2; part = mix(part, step(.42, part), step(.5, age)); rough = .26; thin = b * .25; }
    // A third of its planes lies a tone deeper and a few a tone lighter, so that the brush has something to follow.
    vec3 c = mix(a, b, clamp(tone, 0., 1.)) * mix(vec3(.72, .68, .80), vec3(1.), smoothstep(.36, .44, part)) * mix(1., 1.16, smoothstep(.62, .68, part));
    s.baseColor = c * mix(vec3(.42, .34, .46), vec3(1.), groove); s.roughness = rough; s.metallic = metal; s.translucency = thin; s.normal = n; s.alpha = 1.; s.occlusion = mix(.5, 1., groove);
}
