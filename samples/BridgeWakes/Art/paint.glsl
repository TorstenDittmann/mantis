// Clear coat over scratched paint. UV1 holds local side elevation, so the graphics
// remain attached to the shell on a bank or through the slow-motion jump.
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv1;
    float footprint = length(fwidth(p));
    float detail = 1.-smoothstep(.0016,.0078,footprint);
    float scuff = noise2(p*vec2(35.,161.)+3.6);
    float fine = noise2(p*vec2(119.,54.));
    float scratch = smoothstep(.76,.94,noise2(vec2(p.x*21.,p.y*266.-p.x*72.)))*smoothstep(.54,.69,scuff);
    scratch *= detail;
    s.roughness = .25+.135*scuff+.067*mix(.5,fine,detail)+.29*scratch;
    s.baseColor = mix(s.baseColor*(.79+.26*scuff),vec3(.34,.39,.43),scratch*.78);
    s.metallic = .35+.4*scratch;
    // Twin pearl pinstripes and the race team's stencil.
    vec2 q = p - vec2(1.226,.437);
    q.y -= q.x*.29;
    q.x -= q.y*.57;
    float panel = smoothstep(-.091,-.084,q.x)*(1.-smoothstep(.109,.113,q.x));
    float stripe = smoothstep(.105,.182,q.x)*(1.-smoothstep(.23,.235,q.x));
    float shape = max(abs(q.x+.036)/.028,abs(q.y)/.041);
    float zero = (1.-smoothstep(.91,1.,shape))*smoothstep(.43,.57,shape);
    float seven = max((1.-smoothstep(.005,.009,abs(q.y-.033)))*(1.-smoothstep(.024,.029,abs(q.x-.028))),
        (1.-smoothstep(.005,.009,abs(q.x-.028-q.y*.39)))*(1.-smoothstep(.031,.039,abs(q.y))));
    float band = panel*(1.-smoothstep(.044,.053,abs(q.y+.002)));
    float barcode = (1.-smoothstep(.005,.009,abs(q.y+.067))) * (1.-smoothstep(.058,.061,abs(q.x+.002))) * mix(.69,1.-smoothstep(.25,.44,abs(fract(q.x*116.-.155)-.5)),detail);
    s.baseColor = mix(s.baseColor,vec3(.012,.018,.028),band);
    float ink = max(max(zero,seven),max(barcode,stripe*(1.-smoothstep(.005,.009,abs(q.y-.033)))));
    s.baseColor = mix(s.baseColor,vec3(.89,.85,.7),ink*(.68+.3*fine));
    s.emissive = ink * vec3(.11,.13,.15);
}
