layout(location=1) out vec4 fogOut;
void main(){vec2 id=floor(gl_FragCoord.xy);
 vec2 uv=(vec2(id)+.5)/sizePx;
 vec3 eye=g.eye.xyz,ray=unproject(uv,DEP(id*2.+1.),g)-eye;
 float len=length(ray);ray/=len;
#ifndef DRY
 vec2 water=vec2(READ(fluid,id*2.+1.).xy);
 if(water.x>.03)len=mix(len,min(len,water.y/water.x),1.-exp(-water.x*1.46));
#endif
 float jitter=fract(52.9829189*fract(dot(vec2(id),vec2(.06711056,.00583715))));
 vec3 atmosphere=airRay(eye,ray,len,g.eye.w,sm,g,jitter);
 fogOut=(vec4(vec3(atmosphere),float(min(len,78.))));
 vec3 a=(vec3(-22.,-36.,-54.)-eye)/ray,b=(vec3(34.,2.,-18.)-eye)/ray;
 vec3 near=min(a,b),far=max(a,b);
 float start=max(0.,max(near.x,max(near.y,near.z)));
 float end=min(len,min(far.x,min(far.y,far.z)));
 if(end<=start){frag=(vec4(0.,0.,0.,1.));return;}
#ifdef DRY
 float t=g.eye.w*waterRate,dawn=0.;
#else
 float t=g.eye.w*waterRate,dawn=g.sun.w;
#endif
 float trans=1.;vec3 glow=vec3(0.);
 float dt=(end-start)/38.;
 vec3 key=mix(vec3(.72,.83,1.),vec3(1.19,.79,.461),dawn);
 vec3 skyLight=vec3(.176,.263,.364);
 float seed=hash(vec2(id));
 for(float i=0.;i<38.;i++){
  float h=start+dt*(i+.5+.81*(fract(seed+i*.618)-.5));
  vec3 p=eye+ray*h;
  vec3 pos=space(p);
  vec4 s=vec4(texture(source,pos));
  if(s.x+s.y+s.z<.002)continue;
  vec3 flow=p+vec3(.85,-1.49,-.96)*t;
  flow.y-=s.y*1.31*sin(1.19*t-.62*p.x+.31*p.z);
  vec3 eddy=vec3(texture(wind,flow*.036).xyz)-.5;
  vec3 swirl=vec3(texture(wind,(flow+p*.11+2.54*eddy+vec3(.23,-.46,.21)*t)*.124).xyz)-.5;
  float puff=smoothstep(-.26,.34,eddy.x+.51*swirl.y+.13*eddy.y);
  float billow=smoothstep(-.29,.24,eddy.z+.55*swirl.x+.31*eddy.y);
  float flight=sqrt(max(.0,1.7-p.y)*.204);
  vec3 streak=vec3(p.x*.1,(flight-t)*.413,p.z*.069);
  float mist=float(texture(wind,streak+.051*swirl).x);
  float falling=s.x*(.018+.29*mist*mist)*smoothstep(.26,1.62,flight);
  float impact=s.y*(.029+.36*puff*puff);
  float drift=s.z*(.004+.124*billow*billow);
  float density=falling+impact+drift;
  float window=smoothstep(.12,.75,.5+.33*sin(p.x*.42+p.y*.11+.16*p.z)+eddy.z*.34);
  float direct=exp(-3.22*s.w)*(.12+.48*window)*smoothstep(1.9,-3.,p.y);
  vec3 inscatter=skyLight*(.57+.43*swirl.y+.54*billow)+key*(.043+.87*direct)*(.67+.63*puff);
  inscatter+=vec3(.085,.133,.15)*s.y*(.54+.73*puff);
  float absorb=1.-exp(-dt*density);
  glow+=trans*absorb*inscatter;
  trans*=1.-absorb;
  if(trans<.015)break;
 }
 frag=(vec4(vec3(glow),float(trans)));
}
