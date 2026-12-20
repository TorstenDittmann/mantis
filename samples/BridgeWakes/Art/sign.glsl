// Normalized billboard artwork. All landmarks use the same material with
// independent ink, layout, and phase. No frame-randomized scanlines.
float lineS(vec2 p, vec2 a, vec2 b, float w, float aa) {
    vec2 ab=b-a;
    float d=length(p-a-ab*clamp(dot(p-a,ab)/dot(ab,ab),0.,1.));
    return 1.-smoothstep(w-aa,w+aa,d);
}
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv;
    float id = floor(i.color.r*8.);
    float time = i.time*.39+i.color.g*9.;
    vec2 q = p-.5;
    float aa = clamp(max(fwidth(p.x),fwidth(p.y))*.6,.003,.07);
    float r = length(q*vec2(1.,1.36));
    float border = max(abs(q.x),abs(q.y));
    float trim = 1.-smoothstep(.006,.009+aa,abs(border-.466));
    vec3 ink = mix(vec3(.08,2.65,3.86),vec3(4.95,.076,1.24),step(.49,i.color.b));
    vec3 flare = vec3(4.8,1.72,.22);
    float logo=0., alt=0.;
    if (id==0.) {
        // A sun descending through a bank of slats.
        float l = fract((p.y+.006*sin(time))*19.);
        float sun = 1.-smoothstep(.345-aa,.345+aa,r);
        logo=sun*mix(1.,smoothstep(.07,.19,l),smoothstep(.38,.68,p.y));
        alt=(1.-smoothstep(.005,.014+aa,abs(r-.399)));
        ink=mix(flare,vec3(5.7,.048,1.33),smoothstep(.27,.74,p.y));
    } else if(id==1.) {
        // Vertical mountain and river sign.
        ink = vec3(5.8,.35,.086);
        logo=lineS(p,vec2(.5,.102),vec2(.5,.406),.029,aa)
            +lineS(p,vec2(.22,.197),vec2(.22,.415),.029,aa)
            +lineS(p,vec2(.78,.197),vec2(.78,.415),.029,aa)
            +lineS(p,vec2(.22,.406),vec2(.78,.406),.028,aa);
        alt=lineS(p,vec2(.32,.56),vec2(.28,.881),.029,aa)
            +lineS(p,vec2(.514,.57),vec2(.514,.84),.026,aa)
            +lineS(p,vec2(.718,.55),vec2(.726,.883),.028,aa);
    } else if(id==2.) {
        // Twin rail chevrons.
        float d=abs(fract(p.y*3. - abs(q.x)*.70-time*.38)-.45);
        logo=(1.-smoothstep(.10,.13+aa,d))*(1.-smoothstep(.33,.37,abs(q.x)));
    } else if(id==3.) {
        // A coil winding round the transit emblem.
        vec2 u=vec2(q.x,q.y*1.32);
        float angle=atan(u.y,u.x+.0001);
        logo=1.-smoothstep(.034,.045+aa,abs(length(u)-.248-.052*cos(3.*angle-time)));
        alt=1.-smoothstep(.059,.07+aa,r);
    } else if(id==4.) {
        // Split mountain silhouette in the tower's lantern.
        logo=lineS(p,vec2(.14,.72),vec2(.45,.25),.045,aa)
            +lineS(p,vec2(.45,.25),vec2(.8,.72),.045,aa);
        alt=lineS(p,vec2(.42,.72),vec2(.63,.41),.032,aa);
        ink = vec3(.026,3.3,2.05);
    } else {
        // Dock numbers on vertical lane markers.
        logo=lineS(p,vec2(.22,.17),vec2(.78,.17),.041,aa)+lineS(p,vec2(.79,.17),vec2(.41,.831),.047,aa);
        alt=lineS(p,vec2(.24,.52),vec2(.66,.52),.016,aa);
    }
    s.emissive=(ink*(.029+.26*trim+min(1.,logo))+flare*min(1.,alt))*(1.-smoothstep(.475,.495,border));
    float wave=i.time-36.25-distance(i.position,vec3(144.,27.,0.))/193.;
    s.emissive*=1.-smoothstep(0.,.14,wave)*(1.-smoothstep(3.4,4.,wave));
    s.baseColor = vec3(.011,.024,.052);
    s.roughness=.38;
}
