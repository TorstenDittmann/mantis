// The face is divided into integer bays and floors by the modeller. View
// rays enter a box behind each pane. The side walls, back wall and ceiling
// move in parallax when a vehicle passes, while the mullions stay put.
void surface(inout Surface s, SurfaceInput i) {
    vec2 coord=vec2(i.uv.x,-i.uv.y);
    vec2 cell=floor(coord);
    vec2 q=fract(coord);
    vec2 aa=clamp(fwidth(coord)*.69,vec2(.003),vec2(.34));
    float fine=1.-smoothstep(.014,.097,max(aa.x,aa.y));
    float seed=floor(i.color.g*255.);
    float tenant=hash21(cell+seed);
    float curtain=hash21(cell+vec2(seed,41.));
    float level=hash21(vec2(cell.y,seed));
    float office=step(.5,i.color.r);
    float lateral=hash21(cell+vec2(13.,seed));
    vec2 opening=vec2(.403,.328)+office*vec2(.057,.082);
    vec2 inset=opening-abs(q-.5);
    vec2 pane=smoothstep(-aa,aa,inset);
    float glass=pane.x*pane.y;
    vec3 axis=vec3(-i.normal.z,0.,i.normal.x);
    vec2 ray=-vec2(dot(axis,i.view),i.view.y)/max(.055,abs(dot(i.normal,i.view)));
    vec2 pos=(q-.5)/opening;
    vec2 len=(1.-pos*sign(ray))/(abs(ray)+.0001);
    float z=clamp(min(len.x,len.y),0.,1.62);
    vec2 hit=pos+z*ray;
    float back=smoothstep(1.58,1.62,z);
    float ceiling=smoothstep(.96,1.,hit.y);
    float side=smoothstep(.94,1.,abs(hit.x));
    float wall=(.27+.46*back+.15*side)*(.76+.36*hit.y);
    vec2 door=abs(hit-vec2(.54-lateral,-.37));
    wall*=1.-.76*back*(1.-smoothstep(.21,.255,door.x))*(1.-smoothstep(.55,.59,door.y));
    float lamp=ceiling*exp(-8.*abs(hit.x+.4-lateral)-3.*abs(z-.86));
    vec2 shelf=pos+ray*.41;
    float furniture=(1.-smoothstep(-.56,-.5,shelf.y))*(1.-smoothstep(.82,.94,abs(shelf.x-.31+tenant)));
    float room=(wall+ceiling*.4+lamp*3.8)*(1.-.85*furniture);
    float divider=abs(fract(q.x*3.)-.5);
    float seam=smoothstep(.403-aa.x*2.,.49+aa.x,divider);
    float shade=smoothstep(.48+curtain*.58-aa.y,.48+curtain*.58+aa.y,q.y);
    float fabric=.58+.23*cos(39.*q.x+.17*sin(q.y*5.))*fine;
    float drape=step(.49,curtain)*(1.-smoothstep(.16,.21,q.x*tenant));
    room=mix(room,fabric,drape);
    room=mix(room,.15+.079*fine*sin(139.*q.y),shade);
    room=mix(.43,room,.3+.7*fine)*(1.-.72*seam);
    float live=smoothstep(.29,.54,.56*tenant+.27*level+.17*lateral);
    vec3 practical=mix(vec3(1.45,.48,.13),vec3(1.23,.79,.44),tenant);
    vec3 blue=mix(vec3(.095,.36,.57),vec3(.34,.79,.93),lateral);
    vec3 light=mix(practical,blue,step(.53-.31*office,curtain));
    // A narrow reflection of the neighbouring tower crosses dark glazing.
    float band=abs(fract(.69*i.view.x+.41*i.view.z+i.color.b)-.5);
    vec3 sky=vec3(.036,.081,.147)+exp(-34.*band)*vec3(.29,.051,.079);
    float sill=smoothstep(.025,.076,inset.y);
    float grain=noise2(coord*vec2(4.,1.3));
    float streak=noise2(vec2(34.*coord.x,.73*coord.y));
    vec3 mortar=mix(vec3(.067,.081,.092),vec3(.23,.16,.12),i.color.b);
    mortar*=(.49+.38*grain+.26*streak)*(.73+.27*sill);
    vec3 roomLight=light*room*live*(.57+.91*lateral);
    float wave=i.time-36.25-distance(i.position,vec3(144.,27.,0.))/193.-level*.09;
    float down=smoothstep(0.,.145,wave)*(1.-smoothstep(2.94,3.74,wave-tenant*.78));
    roomLight*=1.-.97*down;
    float dist=length(i.position-cameraPosition());
    float haze=1.-exp(-.005*max(0.,dist-49.));
    s.baseColor=mix(mortar,vec3(.018,.033,.059),glass);
    s.emissive=mix(glass*(sky+roomLight)+mortar*.11,vec3(.037,.076,.146),haze);
    s.metallic=.13+.43*glass;
    s.roughness=mix(.81,.18+.13*streak,glass);
    s.alpha=1.;
}
