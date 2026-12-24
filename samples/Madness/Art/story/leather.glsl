// The cover of the notebook: black oilcloth, worn brown at the edges and corners.
void surface(inout Surface s, SurfaceInput i) {
    vec2 cm = i.uv * 100.; float skin = noise2(cm * 20.) * .55 + noise2(cm * 51. + 4.) * .3 + noise2(cm * 3.) * .15; float worn = clamp(i.color.r + .35 * noise2(cm * 2.4) - .25, 0., 1.);
    s.baseColor = mix(vec3(.030, .024, .021), vec3(.095, .058, .034), worn * smoothstep(.3, .7, skin)) * (.7 + .5 * skin); s.roughness = mix(.42, .8, worn) + .15 * skin; float h = skin * .00006;
    vec3 across = vec3(1., 0., 0.) + 2. * cross(lies.xyz, cross(lies.xyz, vec3(1., 0., 0.)) + lies.w * vec3(1., 0., 0.)), along = vec3(0., 0., 1.) + 2. * cross(lies.xyz, cross(lies.xyz, vec3(0., 0., 1.)) + lies.w * vec3(0., 0., 1.)); vec2 ux = dFdx(i.uv), uy = dFdy(i.uv);
    vec3 dx = across * ux.x + along * ux.y, dy = across * uy.x + along * uy.y, n = i.normal, r1 = cross(dy, n), r2 = cross(n, dx); float det = dot(dx, r1); s.normal = normalize(abs(det) * n - sign(det) * (dFdx(h) * r1 + dFdy(h) * r2));
}
