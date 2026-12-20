// Blackened structural concrete. The lower decks catch diffused sodium light.
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = vec2(abs(i.normal.z)>.5 ? i.position.x : i.position.z, i.position.y);
    if (abs(i.normal.y)>.8) p=i.position.xz;
    float stone = noise2(p*.38)+.48*noise2(p*.92)+.21*noise2(p*4.1);
    vec2 c=p*vec2(.195,.446);
    c.x += .5*mod(floor(c.y),2.);
    float joint = smoothstep(.033,.067,min(fract(c.x),fract(c.y)));
    float damp = 1.-smoothstep(-78.,-12.,i.position.y-.34*stone);
    float lamps = pow(max(0.,cos(p.x*.495)),9.)*exp(-abs(i.position.y+16.)*.53);
    s.baseColor *= (.34+.84*stone)*(.58+.42*joint)*(1.-.55*damp);
    s.roughness = .86-.5*damp;
    s.metallic = .07;
    s.emissive = vec3(.19,.068,.017)*lamps + vec3(.013,.028,.046)*stone+vec3(.173,.062,.021)*damp;
}
