// The polished granite of the forecourt, dry under its roof.
void surface(inout Surface s, SurfaceInput i) {
    bool top = abs(i.normal.y) > .5;
    vec2 p = top ? i.position.xz : vec2(i.position.x, i.position.y);
    float broad = noise2(p * .31 + 3.), stain = noise2(p * .83 + 5.), spot = noise2(p * 4.7), fine = noise2(p * 23.);
    s.metallic = 0.;
    // Slabs of 90 by 60 centimeters. Nobody lays them perfectly level, so a reflection breaks a little at every joint.
    vec2 size = vec2(.9, .6), at = p / size;
    at.x += .5 * mod(floor(at.y), 2.);
    vec2 slab = floor(at), in_slab = fract(at);
    vec2 edge = min(in_slab, 1. - in_slab) * size;
    float joint = 1. - smoothstep(.0015, .0045, min(edge.x, edge.y));
    // The scan shows three by two slabs. Each slab here takes one of them.
    vec2 whole = p.yx / size.yx * .94 / vec2(3., 2.), pick = floor(vec2(3., 2.) * vec2(hash21(slab), hash21(slab + 7.)));
    vec3 stone = textureGrad(granite, (pick + .03 + .94 * in_slab.yx) / vec2(3., 2.), dFdx(whole), dFdy(whole)).rgb;
    float grain = dot(stone, vec3(.333));
    vec3 base = mix(vec3(.004, .0043, .0048), vec3(.017, .0167, .016), smoothstep(.03, .4, grain)) * (.8 + .4 * hash21(slab + 3.));
    // Shoes have dulled the way along the kerb, and drops that dried left faint rims.
    float worn = smoothstep(.35, .8, broad * .6 + stain * .5), dry = smoothstep(.62, .7, spot) * smoothstep(.8, .72, spot);
    s.baseColor = mix(base, vec3(.012), joint);
    s.roughness = mix(.025 + .045 * worn + .04 * dry + .015 * fine, .75, joint);
    vec2 tilt = (vec2(hash21(slab + 11.), hash21(slab + 17.)) - .5) * .0065 + (vec2(noise2(p * 1.9), noise2(p * 1.9 + 31.)) - .5) * .004;
    s.normal = normalize(vec3(tilt.x, 1., tilt.y));
    if (!top) { s.roughness = .4; s.normal = normalize(i.normal); }
}
