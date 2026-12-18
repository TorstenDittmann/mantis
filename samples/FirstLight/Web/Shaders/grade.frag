const vec3 amber=vec3(1.,.49,.151);
layout(location=0) out vec4 frag;
void main(){vec2 id=floor(gl_FragCoord.xy);
id.y=sizePx.y-1.-id.y; vec2 res=sizePx,uv=(vec2(id)+.5)/res;
 vec4 c=vec4(texture(hdr,uv));
 float coc=saturate(abs(c.w-g.lens.x)/max(c.w,.1)-.076)*g.lens.y*res.y*.018;
 vec3 glow=vec3(0.),col=c.rgb;float weight=1.;
 if(coc<.6){
  vec2 r=.64/res;
  vec3 a=vec3(texture(hdr,uv+r).rgb)+vec3(texture(hdr,uv-r).rgb);
  r.x=-r.x;
  vec3 b=vec3(texture(hdr,uv+r).rgb)+vec3(texture(hdr,uv-r).rgb);
  vec3 hood=(a+b)*.25;
  float w=.075+.32*smoothstep(.038,.32,length(hood-c.rgb));
  // At the wide end of the crane move, the tips of individual hair
  // ribbons may be narrower than a pixel. Resolve coverage locally.
  if(c.w>4.&&READ(norms,id).w==float(14.))w=max(w,.84*smoothstep(4.,8.,c.w));
  col=mix(col,hood,w);
 }
 float rand=hash(vec2(id));
 if(coc>.38)for(float i=0.;i<16.;i++){
  float a=i*2.4+rand*6.28;
  vec2 axis=vec2(sin(a),cos(a))/res;
  float r=(i+rand)/16.;
  vec4 other=vec4(texture(hdr,uv+axis*coc*sqrt(r)));
  float w=smoothstep(.48,.94,other.a/c.w);
  col+=w*other.rgb;weight+=w;
 }
 vec2 tap=2.15/res;
 glow=vec3(texture(bloom,uv).rgb);
 vec3 close=vec3(0.);
 for(float j=-1.;j<=1.;j++)for(float i=-1.;i<=1.;i++){
   vec3 b=vec3(texture(hdr,uv+tap*vec2(i,j)).rgb);
   close+=clamp(b-.56,0.,1.75);
 }
 col=col/weight+mix(glow,close/9.,.24)*(.224+.128*g.sun.w);
 vec4 sun=g.vp*vec4(g.sun.xyz,0.);
 vec2 center=sun.xy/sun.w*vec2(.5,-.5);
 if(sun.w>0.)col+=amber*g.sun.w*.064*exp(-55.*length((uv-.5+center*.69)*vec2(2.38,1.)));
 col*=vec3(.95,1.,1.03);col*=1.12-1.21*dot(uv-.5,uv-.5);
 col=(col*(2.51*col+.03))/(col*(2.43*col+.59)+.14);
 col=pow(saturate(col),vec3(.48))+.016*(rand-.5);
 frag=(vec4(saturate(col)*g.feet.w,1.));
}
