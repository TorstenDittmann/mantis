// The stars, each one dab of the brush.   uv: -1 to 1 across it   color: rgb its light, w its size in tenths and behind the point a number of its own
// instance: x how far the night has come, y the light of all, z the seconds   data: the way to the moon
void unlit(inout Unlit u, SurfaceInput i) {
    float dice = fract(i.color.w), size = floor(i.color.w) * .1, a = atan(i.uv.y, i.uv.x), far = length(i.uv); vec3 d = -i.view;
    // The moon outshines what stands beside it, and low over the land the air takes the small ones. The brightest come first, and each grows while it comes.
    float low = smoothstep(.02, .24, d.y), there = smoothstep(0., .9, i.instance.x * 1.5 - .5 * (1. - min(size, 1.))) * low * smoothstep(.10, .40, distance(d, i.data.xyz));
    // A stroke of the river: faint and flat, with a rough edge like those of the clouds.
    if (size > 2.) {
        float off = length(i.uv * vec2(1., 1.25 + .9 * dice)) * (1. + .16 * sin(3. * a + dice * 70.) + .11 * sin(5. * a + dice * 130.) + .05 * sin(11. * a + dice * 210.));
        float thin = max(fwidth(off), .03); u.color = i.color.rgb * i.instance.y * .036; u.alpha = smoothstep(.3, 1., i.instance.x) * low * smoothstep(.1, .9, distance(d, i.data.xyz)) * smoothstep(.76 + thin, .76 - thin, off); return;
    }
    // A bright one has four short points.
    float edge = size > .72 ? .40 + .50 * pow(abs(cos(2. * a)), 7.) * (.80 + .20 * sin(a + dice * 6.28)) : .62 + .15 * sin(2. * a + dice * 40.) + .09 * sin(3. * a + dice * 91.);
    edge *= (.45 + .55 * there) * (1. + (.05 + .10 * (1. - low)) * sin(i.instance.z * (1.1 + 1.7 * dice) + dice * 40.));
    float soft = max(fwidth(far), .02);
    u.color = i.color.rgb * i.instance.y * (1. + .7 * smoothstep(.45, .1, far / edge)); u.alpha = there * smoothstep(edge + soft, edge - soft, far);
}
