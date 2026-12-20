// UV1 supplies the angle around the shell and height relative to the visor pivot.
// Decals and emitters move with the helmet, including the head turn at the blink.
void surface(inout Surface s, SurfaceInput i) {
    float x = abs(i.uv1.x);
    float y = i.uv1.y;
    float h = .008 + .014*smoothstep(.18,.94,x) - .009*smoothstep(1.04,1.34,x);
    float glass = (1.-smoothstep(1.39,1.5,x)) * smoothstep(-.055,-.042,y) * (1.-smoothstep(.042,.051,y));
    vec3 cyan = vec3(.022,4.9,7.3);
    vec3 led = vec3(0.);
    // Integrate the etched optics over the projected pixel footprint.
    vec2 width = max(fwidth(i.uv1), vec2(.00001));
    float feather = max(.00058,width.y*.67);
    float aa = max(.0005, length(width*vec2(.172,1.))*.59);
    if (glass > .001) {
        // Blue anti-glare coating, warm harbor lights below the eye line.
        float fresnel = pow(1.-max(0.,dot(i.view,s.normal)),3.);
        float glare = smoothstep(.0,.032,y) * (.22+.7*fresnel);
        s.baseColor = mix(s.baseColor, vec3(.011,.042,.079),glass*.67);
        s.metallic = mix(s.metallic,.49,glass);
        s.roughness = mix(s.roughness,.245,glass*.85);
        led += glass * (glare*vec3(.063,.32,.49) + vec3(.077,.015,.014)*(1.-smoothstep(-.042,-.009,y)));
        float bar = smoothstep(.061,.079,x) * (1.-smoothstep(1.23,1.277,x));
        float gap = abs(y-h);
        led += cyan * bar * ((1.-smoothstep(.002-feather,.002+feather,gap))*min(1.,.0028/feather)+.092*exp(-gap*156.));
        float reticle = length(vec2((x-.619)*.172,y+.003));
        float ring = (1.-smoothstep(.0008-aa,.0008+aa,abs(reticle-.0106)))*min(1.,.00116/aa);
        led += cyan * (.54*ring + .61*(1.-smoothstep(.0007,.002,reticle)));
        float row = smoothstep(.79,.811,x) * (1.-smoothstep(1.16,1.18,x));
        led += cyan * row * .43 * mix(.626,1.-smoothstep(.22,.405,abs(fract(x*24.-.187)-.5)),1.-smoothstep(.14,.56,width.x*24.)) * (1.-smoothstep(.0023,.0035,abs(y+.001)));
    }
    // Stenciled race number and inspection strip on both sides.
    vec2 q = vec2((x-1.59)*.142-(y-.072)*.19, y-.072);
    vec2 d = abs(q-vec2(.013,0.));
    float digit = max(d.x/.0103,d.y/.016);
    float zero = (1.-smoothstep(.945,1.04,digit))*smoothstep(.51,.63,digit);
    float seven = max((1.-smoothstep(.0025,.0035,abs(q.y-.013)))*(1.-smoothstep(.010,.011,abs(q.x+.013))),
        (1.-smoothstep(.0024,.0034,abs(q.x+.012+q.y*.41)))*(1.-smoothstep(.014,.016,abs(q.y))));
    float decal = max(zero,seven);
    float bars = mix(.45,.5+.5*cos(q.x*1614.),1.-smoothstep(.11,.53,width.x*36.5))*(1.-smoothstep(.022,.024,abs(q.x)))*(1.-smoothstep(.001,.002,abs(q.y+.022)));
    s.baseColor = mix(s.baseColor,vec3(.013,.02,.032),max(decal,bars));
    s.roughness = max(s.roughness,.236+.046*smoothstep(.001,.006,width.y));
    s.emissive = led;
}
