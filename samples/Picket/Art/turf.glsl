// Mown turf for the yard: lanes of alternating shade across the ground, with a little grain.
// mow is a project global from Art/prepare.json: x is the lane width in metres, y the contrast between lanes.
void unlit(inout Unlit u, SurfaceInput i) {
    float lane = step(.5, fract(i.position.x / mow.x * .5)) * 2. - 1.;
    float grain = noise2(i.position.xz * 6.) - .5;
    u.color *= 1. + mow.y * lane + .06 * grain;
    u.alpha = 1.;
}
