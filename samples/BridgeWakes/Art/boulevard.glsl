// Express lanes far below the stunt road, lit by banks of sodium lamps.
void surface(inout Surface s, SurfaceInput i) {
    vec2 p=i.position.xz;
    float z=abs(p.y);
    float stripe = abs(fract((z-3.)*.25)-.5);
    float dash = step(.55,fract(p.x*.13))*(1.-smoothstep(.021,.056,stripe));
    float light = pow(max(0.,.5+.5*cos(p.x*.263)),3.)*(.22+.78*smoothstep(7.,20.,z));
    vec3 t = mix(vec3(.15,.36,.5),vec3(.65,.254,.039),step(.0,p.y));
    float low = .39+.33*noise2(p*vec2(.32,1.28))+.23*noise2(p*.29);
    s.baseColor = vec3(.042,.064,.087)+vec3(.35)*dash;
    s.roughness = .38+.23*low;
    s.emissive = t*(.056+.086*dash+light*(.33+.74*dash))*low;
}
