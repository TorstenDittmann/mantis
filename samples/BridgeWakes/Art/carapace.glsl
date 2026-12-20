// Coordinates are in bind space. Worn enamel, exposed bronze, rain and
// glazed optical facets follow their joints as the bridge unfolds.
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv1;
    float cloud = noise2(p*2.24);
    float mottling = noise2(p*6.38+7.32);
    float grit = noise2(p*26.);
    float scrape = noise2(p*vec2(4.2,122.));
    float chip = smoothstep(.71,.87, .42*mottling+.17*scrape+.28*grit+.13*cloud);
    float exposed = smoothstep(.64,.77,.56*cloud+.31*mottling+.13*grit);
    vec3 paint = i.color.rgb*(.67+cloud*.39+mottling*.24);
    vec3 base = mix(paint,vec3(.205,.109,.056),exposed*.49);
    s.baseColor = mix(base,vec3(.51,.48,.396),chip);
    s.metallic = .72+.22*chip;
    s.roughness = .228+.16*mottling+.085*grit+.096*chip;
    float drop = smoothstep(.77,.90,noise2(p*42.));
    s.normal = normalize(i.normal + vec3(grit-.5,scrape-.5,cloud-.5)*(.094+.29*drop));
    float rim = pow(1.-abs(dot(i.view,i.normal)),3.);
    s.emissive = vec3(.011,.042,.053)*(.47+1.4*rim)+.086*s.baseColor;
    if (i.instance.y>1.) {
        float scar=noise2(.72*p)+.36*cloud+.29*mottling+.12*grit;
        float cut=1.56-.42*(i.instance.y-1.);
        float soot=smoothstep(cut-.32,cut,scar);
        float edge=1.-smoothstep(.005,.042,abs(scar-cut));
        s.baseColor=mix(s.baseColor,vec3(.029,.013,.011),soot*.94);
        s.roughness+=soot*.29;
        s.emissive+=edge*vec3(3.86,.46,.035)*(.032+i.instance.z-1.);
    }
}
