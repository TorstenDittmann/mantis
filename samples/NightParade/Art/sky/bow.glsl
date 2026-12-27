// The rainbow: long flat strokes that overlap.   uv: -1 to 1 along and across   color: rgb the pot times how strong it is, w its place on the ring in 200 steps and behind the point a number of its own
// instance: x how much of it there is, y how bright the sky is
void unlit(inout Unlit u, SurfaceInput i) {
    float dice = fract(i.color.w), place = floor(i.color.w) / 200., strong = max(i.color.r, max(i.color.g, i.color.b)); vec3 d = -i.view;
    // It is pulled from one foot to the other, and thins out in places as if the brush ran dry.
    float there = smoothstep(place - .06, place + .06, i.instance.x * 1.2 - .1), dry = .80 + .20 * sin(place * 41. + 1.3) * sin(place * 17. + .4);
    float ends = abs(i.uv.x) + .10 * sin(i.uv.y * 9. + dice * 40.) + .06 * sin(i.uv.y * 23. + dice * 90.), side = abs(i.uv.y) + .10 * sin(i.uv.x * 5. + dice * 60.);
    float soft = max(fwidth(side), .04); u.color = i.color.rgb / strong * i.instance.y * (.92 + .16 * dice);
    u.alpha = strong * there * dry * .80 * smoothstep(.92, .92 - soft * 2., ends) * smoothstep(.86, .86 - soft * 2., side) * smoothstep(-.02, .10, d.y);
}
