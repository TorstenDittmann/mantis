// Apply the sleeve patch in the standing suit's coordinates so it bends with the sleeve.
void surface(inout Surface s, SurfaceInput i) {
    float x = abs(i.uv1.x);
    float y = i.uv1.y;
    float shoulder = x-.258+.309*(y-.405);
    float zone = (1.-smoothstep(.038,.042,abs(shoulder))) * (1.-smoothstep(.052,.056,abs(y-.405)));
    vec2 p = vec2(shoulder, y-.405);
    float frame = max(abs(p.x/.04),abs(p.y/.054));
    float stitch = mix(.55,.55+.4*sin((x*.92+y)*973.9),1.-smoothstep(.14,.58,length(fwidth(i.uv1))*155.))*smoothstep(.73,.81,frame)*(1.-smoothstep(.86,.93,frame));
    float stroke = abs(p.y+.57*abs(p.x)-.018);
    float emblem = (1.-smoothstep(.004,.006,min(stroke,abs(p.y+.57*abs(p.x)-.001))))*(1.-smoothstep(.02,.026,abs(p.x)));
    vec3 badge = mix(vec3(.013,.021,.029),vec3(.72,.8,.71),max(emblem,stitch*.52));
    float band = (1.-smoothstep(.019,.022,abs(p.x)))*(1.-smoothstep(.002,.004,abs(p.y+.026)));
    badge = mix(badge,vec3(.68,.04,.01),band);
    s.baseColor = mix(s.baseColor,badge,zone*.95);
    s.roughness = mix(max(.535,s.roughness),.63,zone);
    s.metallic = min(.12,s.metallic);
}
