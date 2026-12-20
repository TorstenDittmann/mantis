// Twist the actual steel in world space. Close vertices spiral into the
// core first. Those farther out are still under tension as the front moves.
void vertex(inout Vertex v, VertexInput i) {
    float q=clamp((i.time-sourcePoint.w)/(sinkPoint.w-sourcePoint.w),0.,1.);
    vec3 d=v.position-sourcePoint.xyz;
    float r=length(d);
    float delay=min(.6,.012*r);
    float u=clamp((q-delay)/.4,0.,1.);
    float h=u*u*(3.-2.*u);
    float pull=1.-h;
    float twist=1.17*h+2.62*h*h+.085*smoothstep(0.,.61,q);
    float roll=1.15*h;
    float cr=cos(roll), sr=sin(roll), c=cos(twist), s=sin(twist);
    mat3 spin=mat3(vec3(c,s,0.),vec3(-s*cr,c*cr,sr),vec3(s*sr,-c*sr,cr));
    vec3 centre=mix(sourcePoint.xyz,sinkPoint.xyz,smoothstep(0.,1.,q));
    v.position=centre+spin*d*pull*(1.+.025*smoothstep(.13,.58,q));

    // Inverse transpose of the radial stretch and the two turns. The
    // rank-one term keeps the specular highlight on the bending plates.
    float dh=r<50.?-.18*u*(1.-u):0.;
    vec3 omega=vec3(1.15,0.,0.)+(1.17+5.24*h)*vec3(0.,sr,cr);
    vec3 slope=dh*(pull*cross(omega,d)-d);
    vec3 radial=d/max(r,.0001);
    v.normal=spin*(v.normal-radial*dot(slope,v.normal)/max(.0001,pull-r*dh));
}
