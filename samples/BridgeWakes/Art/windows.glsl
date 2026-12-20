// Facade colour carries the type, per-building seed and neighbourhood.
// Use metres on the mesh to keep window placement independent of the render origin.
void surface(inout Surface s, SurfaceInput i) {
    float kind = floor(i.color.r * 10.);
    float seed = floor(i.color.g * 256.);
    float district = floor(i.color.b * 8.);
    float timber = 1.-step(1.,kind);
    float office = step(2.,kind) * (1.-step(5.,kind));
    float rib = step(5.,kind);
    float run = abs(i.normal.x)>.98 && kind!=8. ? i.uv.y : i.uv.x;
    vec2 p = vec2(run,i.position.y+100.)/vec2(1.53+hash21(vec2(seed,7.))*1.46,3.18+office*.72+rib*.36);
    vec2 cell = floor(p);
    vec2 pitch = max(fwidth(p),vec2(.006));
    float group = hash21(floor(cell*vec2(.28,1.))+seed);
    float room = hash21(cell + vec2(seed,12.));
    float story = hash21(vec2(cell.y,seed));
    float live = smoothstep(.28,.67,room*.3+group*.4+story*.3) * (.25+.75*step(.24,room));
    vec2 window = abs(fract(p)-.5);
    vec2 extent = vec2(.327,.255) + office*vec2(.12,.117) + rib*vec2(.044,.143);
    vec2 pane = 1.-smoothstep(extent-pitch*.58,extent+pitch*.58,window);
    float outside = pane.x*pane.y;
    float glass = outside*(1.-smoothstep(.71,.91,abs(i.normal.y)));
    vec3 cool = mix(vec3(.055,.32,.73),vec3(.19,.77,.93),step(.45,story));
    vec3 hot = mix(vec3(1.44,.369,.061),vec3(1.33,.784,.37),step(.54,room));
    if (district==1.) cool = vec3(.126,.95,.79);
    if (district==3.) cool = vec3(.31,.27,.95);
    if (district==4.) hot = vec3(1.49,.135,.164);
    if (district==5.) cool = vec3(.54,.368,.99);
    float warm = .25+timber*.57+.23*(1.-office)+.16*step(4.5,district);
    vec3 glow = mix(cool,hot,step(1.-warm,hash21(vec2(group,seed+.5))));
    float blinds = 1.-smoothstep(.075,.28,pitch.y);
    float ceiling = smoothstep(.56,.72,fract(p.y));
    float mullion = smoothstep(.025,.058,abs(fract(p.x)-.55));
    float lighting = mix(.86, (.62+.73*ceiling)*(.42+.58*mullion),blinds);
    float distanceFade = 1.-smoothstep(.36,1.,max(pitch.x,pitch.y));
    float floorStrip = (1.-smoothstep(.017,.035+pitch.y*.22,abs(fract(p.y)-.954))) * step(.87,story);
    float stripe = step(3.5,kind)*(1.-smoothstep(.01,.042+pitch.x*.3,abs(fract(p.x*.25)-.5)));
    vec3 shell = mix(vec3(.034,.055,.097),vec3(.118,.083,.068),timber);
    shell *= .65+.63*hash21(vec2(1.,seed));
    s.baseColor = mix(shell,vec3(.018,.033,.06),glass);
    s.roughness = .61-.29*glass;
    s.metallic = .28+.16*glass;
    s.emissive = (glow*glass*live*lighting*(.53+.67*room)+cool*(floorStrip*.63+stripe*.28)) * distanceFade;
    // The grid goes dark by floor, then recovers on separate breakers.
    float wave=i.time-36.25-distance(i.position,vec3(144.,27.,0.))/193.-story*.09;
    float down=smoothstep(0.,.145,wave)*(1.-smoothstep(2.94,3.74,wave-group*.78));
    s.emissive*=1.-.97*down;
    float dist = length(i.position-cameraPosition());
    float low = 1.-smoothstep(-112.,-7.,i.position.y);
    vec3 haze = mix(vec3(.037,.077,.148),vec3(.38,.135,.038),low);
    float air = 1.-exp(-max(dist-58.,0.)*.0058-.82*low);
    s.emissive = mix(.78*s.emissive+vec3(.011,.028,.064)*(.48+glass*.55),haze,air);
}
