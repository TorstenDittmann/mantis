// What a round mirror beside the pilot shows of the world behind the plane. It is all made up here: the evening, two walls of rock, mist, and what stands in the mist.
//   hind     the way back over the ground (x, z), how much mist lies there, 1 for something that is really there and near the snow
//   stand    how far to the side it stands, how much of it one sees, how high it is, how green it glows
float cloudy(vec2 p) { return .5 * noise2(p) + .3 * noise2(p * 2.1 + 7.1) + .2 * noise2(p * 4.4 + 2.3); }
void unlit(inout Unlit u, SurfaceInput i) {
    vec3 n = normalize(i.normal), r = reflect(-i.view, n); vec2 back = normalize(hind.xy + vec2(0., .00001)); float flat_ = max(length(r.xz), .001), x = (back.x * r.z - back.y * r.x) / flat_, y = r.y / flat_ - .12, t = i.time;
    // Behind the plane the sky is already going out. Only a band over the horizon keeps some light.
    vec3 day = skylight.rgb * mix(1.9, .9, smoothstep(.15, .6, dot(skylight.rgb, vec3(.33)))), high = day * vec3(.17, .19, .32), low = day * vec3(.78, .64, .64) + sunshine.rgb * .012; vec3 c = mix(low, high, smoothstep(-.05, .55, y)); c = mix(c, low, .30 * smoothstep(.50, .75, cloudy(vec2(x * 2.5 + t * .008, y * 11.))));
    // Walls of rock to both sides, with teeth, and the snow between them.
    float ridge = -.02 + .75 * smoothstep(.16, .72, abs(x + .05)) + .10 * (noise2(vec2(x * 7. + 3., 2.)) - .4) + .05 * noise2(vec2(x * 21., 5.)); vec3 rock = day * vec3(.030, .028, .042) + low * .05; c = mix(c, rock, smoothstep(ridge + .015, ridge - .015, y)); c = mix(c, low * vec3(.44, .45, .52), smoothstep(.02, -.06, y));
    // Mist rolls over itself between them. Its upper edge catches the last light, below it is dim.
    float roll = cloudy(vec2(x * 3.5 - t * .025, y * 4. - t * .08)), deep = cloudy(vec2(x * 8. + t * .04, y * 8. - t * .13)), top = -.12 + .34 * hind.z + .34 * (roll - .45), mist = min(1., hind.z * 1.5) * smoothstep(top + .09, top - .09, y); vec3 white = low * mix(.40, .95, smoothstep(top - .40, top, y)) * (.62 + .70 * deep);
    c = mix(c, white, mist * .94);
    // What stands there has shoulders and no head, and something above them that lifts and sinks again. It has no edge, and it only takes light away.
    float tall = stand.z, up = (y + .16) / max(tall, .01), sway = x - stand.x - .07 * up * sin(t * .37 + y * 2.) - .06 * (roll - .5), ragged = noise2(vec2(y * 5. + 3., t * .16)) - .5; float wide = tall * mix(.36, .15, smoothstep(.10, .95, up)) * (1. + .7 * ragged), body = smoothstep(wide + .09, wide - .09, abs(sway)) * smoothstep(1.02, .74, up + .25 * abs(sway) / max(tall, .01));
    float lifts = .55 + .45 * sin(t * .23), limb = 0.; for (int k = 0; k < 3; k++) { float s = float(k) - 1., root = .10 * s, h = clamp((up - .62) / (.30 + .22 * lifts), 0., 1.), at = tall * (root + s * (.10 + .30 * h * h) + .10 * sin(t * .31 + s * 2. + h * 3.)); limb = max(limb, smoothstep(.055, .0, abs(sway - at) - .035 * (1. - h)) * smoothstep(.55, .68, up) * smoothstep(1., .55, h) * (.55 + .25 * s)); }
    float heap = smoothstep(1.05, .75, length(vec2(sway / max(tall * 1.5, .01), max(up, 0.) * (1. - .25 * noise2(vec2(x * 14., t * .6)))))) * smoothstep(-.12, .0, up + .1), form = mix(max(body, limb), heap, hind.w), veil = smoothstep(.32, .68, cloudy(vec2(x * 4. + t * .09, y * 5. - t * .06) + 11.)), seen = clamp(stand.y * form * (1. - .62 * veil * (1. - hind.w)), 0., 1.); c = mix(c, rock * vec3(.8, .9, .9), seen * .84);
    // It really comes: a low black heap with wet green points.
    vec2 cell = floor(vec2(x, y) * 26.), in_ = fract(vec2(x, y) * 26.) - .5 - .3 * (vec2(noise2(cell * 1.7), noise2(cell * 1.7 + 9.)) - .5); float wink = step(.52, noise2(cell * 3.1 + 5.)) * (.5 + .5 * sin(t * 2. + cell.x * 3. + cell.y * 5.)); c += vec3(.05, .30, .07) * stand.w * stand.y * form * smoothstep(.22, .06, length(in_)) * wink * day;
    // Old silver: blind at its edge, two scratches, a little frost.
    float edge = length(i.uv), blind = smoothstep(.74, 1.02, edge + .14 * (noise2(i.uv * 7.) - .5)); c = mix(c * vec3(.92, .93, .88), low * .16, blind * .85); c += low * .07 * smoothstep(.985, 1., noise2(vec2(i.uv.x * 140. + i.uv.y * 60., i.uv.y * 5.))); c = mix(c, low * .55, .5 * smoothstep(.62, .95, edge) * smoothstep(.50, .75, cloudy(i.uv * 6. + 3.)));
    u.color = c; u.alpha = 1.;
}
