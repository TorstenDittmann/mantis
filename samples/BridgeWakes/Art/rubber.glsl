// Paired channels, a mold seam and softened edges in tire coordinates.
void surface(inout Surface s, SurfaceInput i) {
    float across = sin(6.283185*i.uv.y);
    float side = abs(across);
    float forward = cos(6.283185*i.uv.y);
    float u = i.uv.x*16.;
    float turn = u - .61*side*side - .09*side + .25*step(.0,across);
    float dist = abs(fract(turn)-.5);
    float mask = smoothstep(.05,.23,side)*(1.-smoothstep(.73,.94,side))*smoothstep(.0,.31,forward);
    float groove = (1.-smoothstep(.022,.078,dist))*mask;
    float inner = (1.-smoothstep(.027,.061,abs(side-.037)))*smoothstep(.3,.77,forward);
    groove = max(inner*.79,groove);
    float lip = (1.-smoothstep(.006,.024,abs(dist-.058)))*mask;
    float shoulder = 1.-smoothstep(.016,.042,abs(forward-.13));
    float rim = 1.-smoothstep(.025,.059,abs(forward+.33));
    float speckle = noise2(vec2(u*8.,across*24.));
    s.baseColor = vec3(.029,.034,.042)*(.74+.43*speckle+.42*lip+.6*shoulder+.44*rim-.43*groove);
    s.roughness = .59+.14*groove-.094*lip+.047*speckle;
    s.normal = normalize(s.normal + (lip*.046 - groove*.084)*vec3(.1,.5,sign(across)));
}
