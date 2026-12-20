void surface(inout Surface s, SurfaceInput i) {
    vec3 tint = i.color.rgb;
    float facing = max(0.,dot(i.view,i.normal));
    if (tint.b>.93) {
        // A dark corneal shell covers the smaller lenses. Work in the
        // mask's coordinates so the facets turn with the head.
        vec2 p=i.uv1*11.;
        vec2 tile=vec2(1.,1.73205);
        vec2 a=fract(p/tile)*tile-.5*tile;
        vec2 b=fract(p/tile+.5)*tile-.5*tile;
        vec2 cell=dot(a,a)<dot(b,b)?a:b;
        float edge=max(abs(cell.x),dot(abs(cell),vec2(.5,.866)));
        float aa=clamp(length(fwidth(p)),.01,1.);
        float detail=1.-smoothstep(.08,.91,aa);
        float bevel=detail*smoothstep(.39-.4*aa,.5+.4*aa,edge);
        float micro=hash21(floor(2.*(p-cell)+.5));
        float sweep=abs(i.uv1.y-.16-.12*sin(2.3*i.uv1.x));
        float slit=exp(-8.*sweep);
        float fresnel=pow(1.-facing,3.);
        float red=(.037+.77*slit)*(.39+.47*micro*detail+.23*(1.-detail));
        s.baseColor=vec3(.019,.024,.034)+.051*bevel;
        s.roughness=.15+.14*bevel+.063*micro*detail;
        s.metallic=.83;
        s.emissive=red*i.instance.rgb*vec3(2.35,.181,.036)*(1.-.91*bevel)
            +fresnel*vec3(.067,.17,.26);
        return;
    }
    s.baseColor = vec3(.038,.012,.007)+.13*tint;
    s.emissive = tint*vec3(6.4,3.11,1.76)*(.71+.29*facing)*i.instance.rgb;
    s.roughness = .21;
    s.metallic = .52;
}
