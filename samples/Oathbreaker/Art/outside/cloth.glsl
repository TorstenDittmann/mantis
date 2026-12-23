// Cloth and leather that froze in the weather.
//   vertex color  x light that reaches the point, z a number for the piece, w how open it lies to the sky
//   instance color  x is added to the number, y scales the light, w scales the openness to the sky
//   uv     metres across and up
//   tone   rgb, roughness
//   other  rgb where the sun and the years have faded it, how far that went
//   coat   snow, threads that show, frost, dirt
//   field  with DEVICE: width of the banner, where the device begins below the seam, its size, width of the hem, all in metres
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    float open = clamp(i.color.x * i.instance.y, 0., 1.), sky = i.color.w * i.instance.w; vec2 u = i.uv + i.color.z * 7. + i.instance.x * 3.; float keep = smoothstep(9., 2.5, distance(p, cameraPosition()));
    float broad = noise2(u * 2.3) * .6 + noise2(u * vec2(7.1, 5.3) + 3.) * .4, crease = noise2(vec2(u.x * 17. + 3.5 * noise2(u * 1.3), u.y * 1.4)) * .62 + noise2(u * 9. + 3. * vec2(noise2(u * 3.1), noise2(u.yx * 2.7 + 4.))) * .38;
    vec2 t = u * 260.; float weave = coat.y * keep * (sin(t.x) * sin(t.y) * .5);
    vec3 color = mix(tone.rgb, other.rgb, clamp(other.w * (broad * 1.3 - .15), 0., 1.)); color *= (.62 + .6 * crease) * (1. + .22 * weave);
#ifdef MATERIAL_DEVICE
    // The device is sewn on in black. Its stitches have come loose where the cloth is worn.
    float d = texture(device, vec2((i.uv.x - field.x * .5) / field.z + .5, (i.uv.y - field.y) / field.z)).r - .5 + .05 * (noise2(i.uv * 61.) - .5), hem = min(i.uv.x, field.x - i.uv.x) - field.w, lost = smoothstep(.62, .80, broad) * .55;
    float black = max(smoothstep(-.012, .018, d), smoothstep(.004, -.004, hem)) * (1. - lost), thread = max(smoothstep(.030, .012, abs(d + .035)), smoothstep(.009, .004, abs(hem - .012))) * (1. - lost) * (.45 + .55 * step(.35, fract(i.uv.y * 31. + i.uv.x * 23.)));
    color = mix(color, vec3(.010, .009, .012) * (.6 + .8 * crease), black); color = mix(color, vec3(.30, .20, .085) * (.5 + .6 * crease), .75 * thread);
#endif
    color *= mix(1., .4, coat.w * clamp(.6 * smoothstep(.6, .25, broad) + (1. - open), 0., 1.));
    float facing = n.y, snow = sky * smoothstep(.50, .70, facing + .4 * (broad - .5)) * smoothstep(1. - coat.x, 1.25 - coat.x, broad * 1.25 + .12 * crease), rime = sky * coat.z * smoothstep(.45, .85, crease * .6 + broad * .5) * .4, white = clamp(max(snow, rime), 0., 1.);
    color = mix(color, vec3(.72, .77, .84), white);
    vec3 g = vec3(noise2(p.yz * 9.) - .5, noise2(p.xz * 9.) - .5, noise2(p.xy * 9.) - .5);
    s.baseColor = color; s.alpha = 1.; s.metallic = 0.; s.roughness = mix(tone.w, .82, white); s.normal = normalize(n + .30 * g * (1. - snow)); s.occlusion = open;
}
