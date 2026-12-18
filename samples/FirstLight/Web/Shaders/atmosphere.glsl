const vec3 amber=vec3(1.,.49,.151);
const vec3 blue=vec3(.17,.48,.84);
vec3 sky(vec3 d,vec3 sun,float warm,float t){
 float h=max(.001,d.y),r=distance(d,sun);
 vec3 col=mix(vec3(.07,.166,.26),vec3(1.07,.396,.085),warm);
 col=mix(col,mix(vec3(.019,.064,.13),vec3(.024,.087,.172),warm),1.-exp(-3.98*h));
 vec2 cloud=d.xz/(h+.035)*vec2(.81,1.31)+t*.006;
 float edge=fb(cloud+fb(cloud*.63)*1.56);
 vec3 clouds=mix(vec3(.058,.097,.14),vec3(.47,.195,.122),warm)*(.45+fb(cloud*4.));
 clouds+=amber*warm*3.*exp(-9.*r)*smoothstep(.62,.47,edge);
 col=mix(col,clouds,smoothstep(.47,.69,edge)*smoothstep(0.,.18,h));
 col+=mix(blue,amber,warm)*(.37*exp(-5.*r)+smoothstep(.8,.97,warm)*(1.18*exp(-11.*r)+3.*exp(-40.*r)+vec3(5.,7.,9.)*smoothstep(.037,.033,r)));
 // The six octave noise weights sum to less than 1.03, so all
 // three ridge tests are false above this conservative envelope.
 float maxCrest=(.026+.27*smoothstep(.04,.74,abs(atan(d.x,-d.z))))*1.43+.092;
 if(d.y>maxCrest)return col;
 // Three receding ridgelines
 for(float j=0.;j<3.;j++){
  float az=atan(d.x,-d.z);
  float crest=(.026+.27*smoothstep(.04,.74,abs(az)))*(.39+fb(vec2(az*6.,j*19.8)))+.087*fb(vec2(az*26.,j*51.2))-.047*j;
  if(d.y<crest)col=mix(col,mix(vec3(.033,.088,.15),vec3(.205,.1,.073),warm)*(.66+.68*fb(vec2(az*41.,d.y*13.))),(.37+.21*j)*smoothstep(0.,.003,crest-d.y));
 }
 return col;
}
float vis(sampler2DShadow sm,vec3 q){

 if(any(greaterThan(abs(q.xy),vec2(1.))))return 1.;
 return texture(sm,vec3(q.xy*vec2(.5,-.5)+.5,q.z-.00012));
}
vec3 unproject(vec2 uv,float z,Globals g){
 vec4 p=g.inv*vec4(uv*vec2(2.,-2.)+vec2(-1.,1.),z,1.);
 return p.xyz/p.w;
}
struct Finish {vec3 albedo;vec2 xy;float rough;};
Finish surface(sampler2DArray atlas,float k,vec2 coord,float footprint){

 float lod=clamp(log2(max(.01,footprint*2048.)),0.,10.);
 vec3 c=vec3(textureLod(atlas,vec3(coord,k*3.),lod-1.).rgb);
 vec2 xy=vec2(textureLod(atlas,vec3(coord,k*3.+1.),lod-1.).rg)*2.-1.;
 float rough=textureLod(atlas,vec3(coord,k*3.+2.),lod-1.).r;
 return Finish(c*c,xy,rough);
}
vec3 detail(vec3 n,vec2 xy,vec3 tangent){
 vec3 b=normalize(cross(n,tangent)+vec3(.0001));
 return normalize(n+cross(b,n)*xy.x+b*xy.y);
}
vec3 space(vec3 p){return (p+vec3(22.,36.,54.))/vec3(56.,38.,36.);}
uniform sampler2D lattice;
float airNoise(vec2 p){
 vec2 i=floor(p);
 if(any(greaterThan(abs(i),vec2(127.))))return noise(p);
 vec4 h=texelFetch(lattice,ivec2(i)+128,0);
 vec2 u=fract(p);u=u*u*(3.-2.*u);
 return mix(mix(h.x,h.y,u.x),mix(h.z,h.w,u.x),u.y);
}
vec3 airRay(vec3 eye,vec3 rd,float dist,float t,sampler2DShadow sm,Globals g,float jitter){
 // Integrate light along the view ray, with shadows and height-dependent spray.
 vec3 origin=(g.shadow*vec4(eye,1.)).xyz,step=(g.shadow*vec4(rd,0.)).xyz;
 float scatter=0.,spray=0.,air=0.;
 float lim=min(78.,dist);
 for(float j=0.;j<20.;j++){
  float d=lim*(float(j)+fract(jitter+float(j)*.618034))/20.;
  vec3 w=eye+rd*d;
  float l=vis(sm,origin+step*d);
  float density=exp(-max(w.y,0.)*.201)*(.43+.8*airNoise(w.xz*.31+vec2(t*.084,w.y*.28)));
  if(w.y>-.65&&w.y<1.6&&w.z> -3.){
   float ribbon=airNoise(w.xz*vec2(.38,.72)+vec2(-.28*t,.073*t));
   float h=w.y-.47-.34*(ribbon-.5);
   density+=3.63*exp(-h*h*9.)*smoothstep(.39,.88,ribbon)*smoothstep(-.44,1.,abs(w.x));
  }
  air+=density;
  scatter+=density*l;
  if(w.y<4.&&w.y>-.8&&w.z< -40.){
   float fogBank=airNoise(w.xz*.28+vec2(-t*.24,0.));
   float elev=w.y-1.44-.62*fogBank;
   spray+=.068*exp(-elev*elev)*smoothstep(.26,.76,fogBank);
  }
 }
 return vec3(air,scatter,spray);
}
vec3 resolveAir(sampler2D layer,vec2 uv,vec2 res,float dist,
 vec3 eye,vec3 rd,float t,sampler2DShadow sm,Globals g,float jitter){
 vec2 q=uv*res*.5-.5;
 vec2 origin=vec2(floor(q));
 vec2 limit=sizePx*.5-1.;
 vec3 sum=vec3(0.);float total=0.;
 float len=min(dist,78.);
 for(float j=-1.;j<=2.;j++)for(float i=-1.;i<=2.;i++){
   vec2 at=origin+vec2(i,j);
   vec4 tap=vec4(READ(layer,vec2(clamp(at,vec2(0.),limit))));
   vec2 offset=vec2(at)-q;
   float range=1.-smoothstep(.016,.11,abs(tap.w-len)/max(1.,len));
   float weight=range*max(0.,1.-.184*dot(offset,offset));
   total+=weight;
   sum+=weight*tap.xyz;
 }
 // Narrow silhouettes can be smaller than a coarse texel.
 if(total<.1)return airRay(eye,rd,dist,t,sm,g,jitter);
 return sum/total;
}
layout(location=0) out vec4 frag;
