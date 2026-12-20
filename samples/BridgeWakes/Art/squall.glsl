// A moving cloud ceiling, a gap in the clouds over the destination and forked lightning.
float cloud(vec2 p) {
    float result = 0., weight = .54;
    for (int n = 0; n < 5; n++) {
        result += weight * noise2(p);
        p = vec2(1.71*p.x + 1.27*p.y, 1.71*p.y - 1.27*p.x) + 3.12;
        weight *= .49;
    }
    return result;
}
void surface(inout Surface s, SurfaceInput i) {
    vec3 d = -i.view;
    float h = max(.0, d.y);
    vec2 p = d.xz / (.13 + h) * vec2(.8, 1.4) + vec2(.013, .002)*i.time;
    float fog = cloud(p + cloud(.7*p));
    float cloudLight = smoothstep(.24, .77, fog);
    vec3 horizon = mix(vec3(.036,.077,.22), vec3(.53,.116,.35), pow(max(d.x,.0),12.));
    vec3 col = mix(horizon, vec3(.007,.011,.043), 1.-exp(-4.6*h));
    col = mix(col, vec3(.005,.012,.035) + vec3(.026,.068,.124)*fog, cloudLight * smoothstep(.0,.15,h));
    float arc = abs(d.z + .27 - cloud(vec2(17.*h, 2.1))*.16 + h*.28);
    col += strike.x * smoothstep(.01, .08, h) * vec3(.47,.72,1.) *
        (.42 + cloudLight + max(0.,d.x)*(2.*exp(-19.*arc) + 11.*exp(-460.*arc)));
    col += vec3(.67,.174,.15)*exp(-19.*distance(d, normalize(vec3(1.,.067,.04))));
    // Distant ridges beyond the last three-dimensional hills. Cover every view
    // azimuth, including the reverse views from the helicopter and final pullback.
    vec2 bearing = d.xz;
    float ridge = .073 + .175*noise2(bearing*6.7+4.) + .039*noise2(bearing*26.);
    float mist = 1.-smoothstep(ridge-.032,ridge+.017,d.y);
    col = mix(col,vec3(.029,.059,.152)+.14*col,mist*.82);
    float foothills = .036+.103*noise2(bearing*10.5)+.025*noise2(bearing*32.);
    col = mix(col,vec3(.013,.031,.086),1.-smoothstep(foothills-.008,foothills+.011,d.y));
    s.emissive = col;
    s.baseColor = vec3(0.);
    s.occlusion = 0.;
    s.roughness = 1.;
}
