#include <metal_stdlib>
using namespace metal;
struct Globals {float4x4 vp,shadow;float4 eye,sun,feet,lens;float4x4 inv;float4 leftSole,rightSole;};
struct Vertex {packed_float3 p,n;packed_float4 c;packed_float2 uv;};
struct Inst {float4x4 m;float4 c;};
struct Out {float4 pos [[position]];float3 n;float4 uv;float k;};
struct G {half4 n [[color(0)]];half4 uv [[color(1)]];};
float hash(float2 p){
 float3 a=fract(p.xyx*float3(.1031,.1030,.0973)); a+=dot(a,a.yzx+33.33);return fract((a.x+a.y)*a.z);
}
float noise(float2 p){
 float2 i=floor(p),u=fract(p);u=u*u*(3-2*u);
 return mix(mix(hash(i),hash(i+float2(1,0)),u.x),mix(hash(i+float2(0,1)),hash(i+1),u.x),u.y);
}
float fb(float2 p){
 float sum=0,a=.51;for(int i=0;i<6;i++){sum+=a*noise(p);p=float2(1.68*p.x+1.23*p.y,1.68*p.y-1.23*p.x)+3.1;a*=.51;}return sum;
}
// Froude scaling for the apparent height of the gorge. Water, foam and
// entrained air share a clock independent of the dolly, cloth and sunlight.
constant float waterRate=.435;
// Keep in sync with the propagation delays baked by Water.cs.
constant float pulseFrequency=3.36,phasePerMetre=.43;
float poolWave(Vertex v,float waterTime){
 float a=waterTime*pulseFrequency;
 return dot(float2(v.uv),float2(sin(a),-cos(a)));
}
float3 world(Vertex v,Inst i,int k,float t){
 float3 p=(i.m*float4(v.p,1)).xyz;
 if(k==4 && p.z< -9){
   float h=fb(p.xy*.26+p.z*.114);
   p.xz+=float2(2.5,-1.9)*(h-.52);
   p.y+=3.21*(fb(p.xz*.33)-.49);
 }
 if(k==15&&v.p.y>1.04){
  float offset=i.m[3].x+i.m[3].z;
  float twist=.21*sin(offset*2.+v.p.y*4.16);
  p.y+=length(i.m[1].xyz)*(.31*v.p.x+.29*v.p.z+twist);
  p.x+=length(i.m[1].xyz)*(.033*v.p.y*sin(offset+v.p.y*.41)+.007*v.p.y*sin(t*.73+offset));
 }
 if(k==16)p.x+=v.p.y*v.p.y*.031*sin(t*1.98+p.z);
 if(k==3 && p.y<1.3)p.y-=.27*length(i.m[1].xyz)*v.p.y*v.p.y;
 if(k==3){
  float g=t*1.45+p.x*.8+p.z*.35;
  p+=float3(.114*sin(g)+.048*cos(t*3.1+p.z*3),.042*sin(g*2),.052*cos(g))*v.p.y*length(i.m[1].xyz);
 }
 if(k==20){
  float3 o=i.m[3].xyz;
  float a=fract(o.y+t*(.055+.046*i.c.r));
  float gust=2.86*t+o.z+i.c.b*18.;
  float twist=3.4*sin(gust*.61)+2.3*t;
  float3 b=p-o;
  b.xy=float2(b.x*cos(twist)+b.y*sin(twist),b.y*cos(twist)-b.x*sin(twist));
  b.yz=float2(b.y*cos(gust)-b.z*sin(gust),b.z*cos(gust)+b.y*sin(gust));
  o.y=8.3-9.2*a+.15*cos(gust);
  p=o+b+float3(2.8*a+.54*sin(gust*.49),0,.41*cos(twist*.58));
 }
 if(k==21){
  float3 o=i.m[3].xyz,b=p-o;
  float a=abs(v.p.z),phase=t*(13.6+i.c.r*3.)+i.c.b*31.;
  float glide=smoothstep(-.46,.49,sin(t*1.73+i.c.g*18));
  float flex=.14+.076*sin(phase*.21)+glide*.97*sin(phase-1.72*a);
  float bank=.44*sin(t*.81+o.x*.07)+.35*glide;
  b.y+=abs(b.z)*sin(flex);b.z*=cos(flex);
  b.yz=float2(b.y*cos(bank)+b.z*sin(bank),b.z*cos(bank)-b.y*sin(bank));
  float flight=t-29.;
  b.x+=flight*(5.8+i.c.g*.63);
  b.y+=.61*flight+.61*cos(o.z+flight*.72)+.061*glide*sin(phase);
  b.z+=3.7*sin(flight*.53+o.x*.07);
  p=o+b;
 }
 if(k==19||k==6)t*=waterRate;
 if(k==19)p.y+=.052*sin(t*2.14+p.x*2+p.z*1.33)+.055*cos(p.z*2.4-t*2.6+p.x);
 if(k==6){
   float r=v.c.w,energy=v.c.z;
   float crest=poolWave(v,t);
   float broad=sin(2.25*r-4.84*t+1.17*sin(.84*p.z+.51*p.x));
   float peak=sin(6.4*r-8.31*t+.68*p.x+.92*cos(p.z*2.));
   float chop=noise(p.xz*2.6-t*v.c.xy*1.83)-.5;
   p.y+=.061*sin(p.z*1.28+p.x-t*1.3)+.046*cos(2*p.x-1.5*t+.42*p.z);
   p.y+=smoothstep(18.,7.,r)*(.178*broad+.086*peak)*smoothstep(.0,.51,r);
   p.y+=energy*(.73*chop+.27*peak+.33*broad-.27);
   p.y+=crest*(.31+.58*energy)*smoothstep(13.,2.,r);
 }
 return p;
}
#define INPUT constant Globals &g [[buffer(0)]],device const Vertex *vs [[buffer(1)]],device const Inst *ms [[buffer(2)]],constant int &k [[buffer(3)]],device const uint *filtered [[buffer(4)]],uint id [[vertex_id]],uint j [[instance_id]]
vertex float4 cast(INPUT) {if(k==2||k==3||k==4||k==15||k==18)j=filtered[j];return g.shadow*float4(world(vs[id],ms[j],k,g.eye.w),1);}
vertex Out vertexMain(INPUT){
 if(k==2||k==3||k==4||k==15||k==18)j=filtered[j];
 Vertex v=vs[id];Inst i=ms[j];float t=g.eye.w;
 float3 p=world(v,i,k,t);float3 n=normalize(i.m[0].xyz*v.n.x/max(1e-8,dot(i.m[0].xyz,i.m[0].xyz))+i.m[1].xyz*v.n.y/max(1e-8,dot(i.m[1].xyz,i.m[1].xyz))+i.m[2].xyz*v.n.z/max(1e-8,dot(i.m[2].xyz,i.m[2].xyz)));
 float4 uv=float4(v.uv,i.c.rg);
 if(k>=9&&k<=12){
   uv.xy=float2(v.p.x+.78*v.p.z,v.p.y-.27*v.p.z);
   if(k==12)uv=float4(v.p.x*.51-v.p.z,v.p.y+.27*v.p.z,v.c.r,v.p.y);
   if(k<=10){uv.xy+=float2(.34,.27)*v.c.b;uv.zw=float2(v.c.rg);}
 }
 if(k==14){
   float3 tangent=float3(v.c.xyz);
   uv.zw=float2(atan2(tangent.z,tangent.x),tangent.y);
 }
 if(k==6){
   uv=float4(v.c);
   uv.z=saturate(uv.z+(.18+.39*uv.z)*poolWave(v,t*waterRate)*smoothstep(12.,2.,uv.w));
 }
 if(k==16||k==17)uv.xy=v.p.xy;
 if(k==3||k==20||k==22)uv.xy=float2(v.p.x,v.p.y);
 if(k==2){
   float a=atan2(v.p.z,v.p.x);
   uv=float4(cos(a),sin(a),v.p.y*.54,clamp(length(i.m[0].xyz),.14,2.));
 }
 if(k==16||k==17)uv.w=v.p.z;
 float4 pos=g.vp*float4(p,1);
 if(k==7){
  float3 q=i.m[3].xyz;
  q+=float3(.55*sin(t*.53+j),.38*cos(t*.69+j),sin(t*.43+j));
  pos=g.vp*float4(q,1);pos.xy+=float2(v.p.xy)*min(i.m[0].x,.007*max(.1,pos.w))*float2(1.1,2.62);
  uv.z=sin(t*2+j)*.4+.6;
 }
 return {pos,n,uv,float(k)};
}
fragment G gbuffer(Out s [[stage_in]]){
 if(s.k>6.5&&s.k<8.5&&length(s.uv.xy-.5)>.46)discard_fragment();
 return {half4(half3(normalize(s.n)),half(s.k)),half4(s.uv)};
}
constant float3 amber=float3(1,.49,.151);
constant float3 blue=float3(.17,.48,.84);
float3 sky(float3 d,float3 sun,float warm,float t){
 float h=max(.001,d.y),r=distance(d,sun);
 float3 col=mix(float3(.07,.166,.26),float3(1.07,.396,.085),warm);
 col=mix(col,mix(float3(.019,.064,.13),float3(.024,.087,.172),warm),1-exp(-3.98*h));
 float2 cloud=d.xz/(h+.035)*float2(.81,1.31)+t*.006;
 float edge=fb(cloud+fb(cloud*.63)*1.56);
 float3 clouds=mix(float3(.058,.097,.14),float3(.47,.195,.122),warm)*(.45+fb(cloud*4));
 clouds+=amber*warm*3*exp(-9*r)*smoothstep(.62,.47,edge);
 col=mix(col,clouds,smoothstep(.47,.69,edge)*smoothstep(0.,.18,h));
 col+=mix(blue,amber,warm)*(.37*exp(-5*r)+smoothstep(.8,.97,warm)*(1.18*exp(-11*r)+3*exp(-40*r)+float3(5,7,9)*smoothstep(.037,.033,r)));
 // Three receding ridgelines
 for(int j=0;j<3;j++){
  float az=atan2(d.x,-d.z);
  float crest=(.026+.27*smoothstep(.04,.74,abs(az)))*(.39+fb(float2(az*6,j*19.8)))+.087*fb(float2(az*26,j*51.2))-.047*j;
  if(d.y<crest)col=mix(col,mix(float3(.033,.088,.15),float3(.205,.1,.073),warm)*(.66+.68*fb(float2(az*41,d.y*13))),(.37+.21*j)*smoothstep(0.,.003,crest-d.y));
 }
 return col;
}
float vis(depth2d<float> sm,float3 q){
 constexpr sampler cmp(coord::normalized,filter::linear,address::clamp_to_edge,compare_func::less_equal);
 if(any(abs(q.xy)>1.))return 1.;
 return sm.sample_compare(cmp,q.xy*float2(.5,-.5)+.5,q.z-.00012);
}
float3 unproject(float2 uv,float z,constant Globals& g){
 float4 p=g.inv*float4(uv*float2(2,-2)+float2(-1,1),z,1);
 return p.xyz/p.w;
}
struct Finish {float3 albedo;float2 xy;float rough;};
Finish surface(texture2d_array<half> atlas,int k,float2 coord,float footprint){
 constexpr sampler linearSampler(coord::normalized,filter::linear,mip_filter::linear,address::repeat);
 float lod=clamp(log2(max(.01,footprint*2048)),0.,10.);
 float3 c=float3(atlas.sample(linearSampler,coord,k*3,level(lod)).rgb);
 float2 xy=float2(atlas.sample(linearSampler,coord,k*3+1,level(lod)).rg)*2.-1.;
 float rough=atlas.sample(linearSampler,coord,k*3+2,level(lod)).r;
 return {c*c,xy,rough};
}
float3 detail(float3 n,float2 xy,float3 tangent){
 float3 b=normalize(cross(n,tangent)+float3(.0001));
 return normalize(n+cross(b,n)*xy.x+b*xy.y);
}
// Seamless, band-limited 3D turbulence. Bake once at launch, then advect
// at different speeds through the waterfall, impact and vapour fields.
float3 cellNoise(uint3 cell,uint mask){
 uint3 b=cell&mask;
 uint k=b.x*19349663u^b.y*73856093u^b.z*83492791u;
 uint3 h=k+uint3(0x9e3779b9u,0x23494231u,0x6ac12249u);
 h=(h^(h>>16))*0x7feb352du;h=(h^(h>>15))*0x846ca68bu;
 return float3(h^(h>>16))*2.32830644e-10;
}
float3 lattice(float3 p,uint n){
 uint3 i=uint3(p*n);float3 d=fract(p*n);d=d*d*(3.-2.*d);
 float3 row[4];
 for(int j=0;j<4;j++){
   uint3 a=i+uint3(0,j&1,j>>1);
   row[j]=mix(cellNoise(a,n-1),cellNoise(a+uint3(1,0,0),n-1),d.x);
 }
 return mix(mix(row[0],row[1],d.y),mix(row[2],row[3],d.y),d.z);
}
kernel void bakeEddies(texture3d<float,access::write> dst [[texture(0)]],uint3 id [[thread_position_in_grid]]){
 float3 uv=(float3(id)+.5)/128.;
 float3 a=lattice(uv,8),b=lattice(uv,16),c=lattice(uv,32),d=lattice(uv,64);
 float3 detail=(.51*a+.278*b+.142*c+.07*d-.5)*1.47+.5;
 dst.write(float4(detail,d.z),id);
}
constexpr sampler repeatVolume(coord::normalized,filter::linear,address::repeat);
constexpr sampler bounded(coord::normalized,filter::linear,address::clamp_to_zero);
float3 space(float3 p){return (p+float3(22,36,54))/float3(56,38,36);}
// Ballistic water. Carry the launch disturbance down the arc with each
// parcel. Neighbouring launches share low frequency fluctuations in head.
struct SprayVertex { float4 pos [[position]]; float2 offset; float4 moments; };
vertex SprayVertex parcel(constant Globals &g [[buffer(0)]],device const Vertex *vs [[buffer(1)]],
 device const Inst *ms [[buffer(2)]], texture3d<half> wind [[texture(9)]],
 uint id [[vertex_id]],uint j [[instance_id]]){
 float4x4 s=ms[j].m;
 float life=max(.01,s[0].w);
 float t=g.eye.w*waterRate;
 float a=fract(t/life+s[1].w);
 float age=a*life;
 float birth=t-age;
 float3 start=s[0].xyz,v=s[1].xyz;
 float size=s[2].x,mode=s[2].z;
 // Sample the same upstream pressure wave for the fall, rebound and splash.
 float4 inlet=ms[j].c;
 float3 field=float3(.042*inlet.x,.156*(birth-inlet.w),.039*inlet.z);
 float3 surge=float3(wind.sample(repeatVolume,field,level(0)).xyz)-.5;
 float3 curl=float3(wind.sample(repeatVolume,field*3.67+.074*surge,level(0)).xyz)-.5;
 float inletWave=sin(pulseFrequency*(birth-inlet.w)-phasePerMetre*inlet.x);
 float pulse=smoothstep(-.32,.35,surge.z+.46*curl.x+.145*inletWave);
 float3 impulse=(2.69*surge+1.05*curl)*float3(.91,.55,1.19);
 // Deflection tapers at the receiver. An impact throws an expanding,
 // aerated crown up and out, stronger as a surge reaches the ledge.
 float gain=mode==0.?1.:.64;
 float deflect=age*(1.-a*a)*gain;
 // Keep ballistic gravity constant for the crown. Stronger pulses
 // lift a larger mass past the lip and carry it farther from the jet.
 if(mode==3.)v.xz*=.68+.52*pulse;
 float3 p=start+v*age+impulse*deflect;
 p.y-=4.905*age*age;
 v+=impulse*(1.-3.*a*a)*gain;
 v.y-=9.81*age;
 float aeration=mode>0.?.99:smoothstep(.06,1.33,age+.42*surge.x+.19*curl.x);
 // Integrate overlapping, compact volumes. Limit elongation even at
 // terminal speed so the visible edge belongs to the whole jet.
 float radius=size*(.72+.32*aeration+.17*pulse);
 if(mode==3.)radius*=(.83+.25*pulse)-.33*a;
 float stretch=mode>=2.?.009:mix(.014,.026,s[3].x);
 float4 clip=g.vp*float4(p,1);
 float4 velocity=g.vp*float4(v,0);
 float2 slope=velocity.xy-clip.xy*velocity.w/max(.1,clip.w);
 float4x4 rows=transpose(g.vp);
 float2 f=float2(length(rows[0].xyz),length(rows[1].xyz));
 float2 major=slope/f;
 float speed=length(major);
 major=speed>.0001?major/speed:float2(0,1);
 float2 minor=float2(-major.y,major.x);
 float2 xy=vs[id].p.xy*2.;
 clip.xy+=f*(minor*radius*xy.x+major*(radius+min(radius*2.25,speed*stretch))*xy.y);
 float charge=s[2].y*(.33+.46*pulse+.11*curl.x);
 if(mode==1.)charge*=.71-.17*a;
 if(mode==2.)charge*=.27;
 if(mode==3.)charge*=(.095+1.65*pulse*pulse)*(1.-smoothstep(.53,.99,a)*.76);
 charge*=mix(.61,1.03,s[3].y)*smoothstep(.0,.072,life-age);
 float depth=length(p-g.eye.xyz);
 float light=.56+.38*s[3].z+.63*surge.y+.35*curl.y;
 return {clip,xy,float4(1.,depth,aeration,light)*max(.0,charge)};
}
fragment half4 thickness(SprayVertex s [[stage_in]]){
 float r=saturate(1.-dot(s.offset,s.offset));
 return half4(s.moments*(r*r));
}

float3 airRay(float3 eye,float3 rd,float dist,float t,depth2d<float> sm,constant Globals& g,float jitter){
 // Integrate light along the view ray, with shadows and height-dependent spray.
 float3 origin=(g.shadow*float4(eye,1)).xyz,step=(g.shadow*float4(rd,0)).xyz;
 float scatter=0,spray=0,air=0;
 float lim=min(78.,dist);
 for(int j=0;j<20;j++){
  float d=lim*(float(j)+fract(jitter+float(j)*.618034))/20;
  float3 w=eye+rd*d;
  float l=vis(sm,origin+step*d);
  float density=exp(-max(w.y,0.)*.201)*(.43+.8*noise(w.xz*.31+float2(t*.084,w.y*.28)));
  if(w.y>-.65&&w.y<1.6&&w.z> -3.){
   float ribbon=noise(w.xz*float2(.38,.72)+float2(-.28*t,.073*t));
   float h=w.y-.47-.34*(ribbon-.5);
   density+=3.63*exp(-h*h*9.)*smoothstep(.39,.88,ribbon)*smoothstep(-.44,1.,abs(w.x));
  }
  air+=density;
  scatter+=density*l;
  if(w.y<4.&&w.y>-.8&&w.z< -40){
   float fogBank=noise(w.xz*.28+float2(-t*.24,0));
   float elev=w.y-1.44-.62*fogBank;
   spray+=.068*exp(-elev*elev)*smoothstep(.26,.76,fogBank);
  }
 }
 return float3(air,scatter,spray);
}
float3 resolveAir(texture2d<half,access::read> layer,float2 uv,float2 res,float dist,
 float3 eye,float3 rd,float t,depth2d<float> sm,constant Globals& g,float jitter){
 float2 q=uv*res*.5-.5;
 int2 origin=int2(floor(q));
 int2 limit=int2(layer.get_width(),layer.get_height())-1;
 float3 sum=0;float total=0;
 float len=min(dist,78.);
 for(int j=-1;j<=2;j++)for(int i=-1;i<=2;i++){
   int2 at=origin+int2(i,j);
   float4 tap=float4(layer.read(uint2(clamp(at,int2(0),limit))));
   float2 offset=float2(at)-q;
   float range=1.-smoothstep(.016,.11,abs(tap.w-len)/max(1.,len));
   float weight=range*max(0.,1.-.184*dot(offset,offset));
   total+=weight;
   sum+=weight*tap.xyz;
 }
 // Narrow silhouettes can be smaller than a coarse texel.
 if(total<.1)return airRay(eye,rd,dist,t,sm,g,jitter);
 return sum/total;
}
kernel void marchSpray(constant Globals &g [[buffer(0)]],depth2d<float> dep [[texture(0)]],depth2d<float> sm [[texture(1)]],
 texture2d<half,access::write> airLayer [[texture(13)]],
 texture3d<half> source [[texture(8)]], texture3d<half> wind [[texture(9)]],
 texture2d<half> fluid [[texture(12)]], texture2d<half,access::write> dst [[texture(10)]],uint2 id [[thread_position_in_grid]]){
 float2 uv=(float2(id)+.5)/float2(dst.get_width(),dst.get_height());
 float3 eye=g.eye.xyz,ray=unproject(uv,dep.read(id*2+1),g)-eye;
 float len=length(ray);ray/=len;
 float2 water=float2(fluid.read(id*2+1).xy);
 if(water.x>.03)len=mix(len,min(len,water.y/water.x),1.-exp(-water.x*1.46));
 float jitter=fract(52.9829189*fract(dot(float2(id),float2(.06711056,.00583715))));
 float3 atmosphere=airRay(eye,ray,len,g.eye.w,sm,g,jitter);
 airLayer.write(half4(half3(atmosphere),half(min(len,78.))),id);
 float3 a=(float3(-22,-36,-54)-eye)/ray,b=(float3(34,2,-18)-eye)/ray;
 float3 near=min(a,b),far=max(a,b);
 float start=max(0.,max(near.x,max(near.y,near.z)));
 float end=min(len,min(far.x,min(far.y,far.z)));
 if(end<=start){dst.write(half4(0,0,0,1),id);return;}
 float t=g.eye.w*waterRate,dawn=g.sun.w;
 float trans=1;float3 glow=0;
 float dt=(end-start)/38.;
 float3 key=mix(float3(.72,.83,1),float3(1.19,.79,.461),dawn);
 float3 skyLight=float3(.176,.263,.364);
 float seed=hash(float2(id));
 for(int i=0;i<38;i++){
  float h=start+dt*(i+.5+.81*(fract(seed+i*.618)-.5));
  float3 p=eye+ray*h;
  float3 pos=space(p);
  float4 s=float4(source.sample(bounded,pos));
  if(s.x+s.y+s.z<.002)continue;
  float3 flow=p+float3(.85,-1.49,-.96)*t;
  flow.y-=s.y*1.31*sin(1.19*t-.62*p.x+.31*p.z);
  float3 eddy=float3(wind.sample(repeatVolume,flow*.036).xyz)-.5;
  float3 swirl=float3(wind.sample(repeatVolume,(flow+p*.11+2.54*eddy+float3(.23,-.46,.21)*t)*.124).xyz)-.5;
  float puff=smoothstep(-.26,.34,eddy.x+.51*swirl.y+.13*eddy.y);
  float billow=smoothstep(-.29,.24,eddy.z+.55*swirl.x+.31*eddy.y);
  float flight=sqrt(max(.0,1.7-p.y)*.204);
  float3 streak=float3(p.x*.1,(flight-t)*.413,p.z*.069);
  float mist=float(wind.sample(repeatVolume,streak+.051*swirl).x);
  float falling=s.x*(.018+.29*mist*mist)*smoothstep(.26,1.62,flight);
  float impact=s.y*(.029+.36*puff*puff);
  float drift=s.z*(.004+.124*billow*billow);
  float density=falling+impact+drift;
  float window=smoothstep(.12,.75,.5+.33*sin(p.x*.42+p.y*.11+.16*p.z)+eddy.z*.34);
  float direct=exp(-3.22*s.w)*(.12+.48*window)*smoothstep(1.9,-3.,p.y);
  float3 inscatter=skyLight*(.57+.43*swirl.y+.54*billow)+key*(.043+.87*direct)*(.67+.63*puff);
  inscatter+=float3(.085,.133,.15)*s.y*(.54+.73*puff);
  float absorb=1.-exp(-dt*density);
  glow+=trans*absorb*inscatter;
  trans*=1.-absorb;
  if(trans<.015)break;
 }
 dst.write(half4(half3(glow),half(trans)),id);
}
// The additive buffer stores optical thickness and its first depth
// moment. Hardware depth testing protects each parcel at its own pixel.
// Test again at the receiving pixel before filtering across silhouettes.
float4 visibleWater(texture2d<half> fluid, float2 uv, float receiver){
 constexpr sampler linearClamp(coord::normalized,filter::linear,address::clamp_to_edge);
 float4 m=float4(fluid.sample(linearClamp,uv));
 return m.y<=receiver*m.x?m:float4(0.);
}
kernel void light(constant Globals &g [[buffer(0)]],texture2d<half,access::read> airLayer [[texture(13)]],depth2d<float> dep [[texture(0)]],depth2d<float> sm [[texture(1)]],texture2d<half,access::read> norms [[texture(2)]],texture2d<half,access::read> tex [[texture(3)]],texture2d<half,access::write> outp [[texture(4)]],texture2d_array<half> atlas [[texture(6)]],texture2d<half> pano [[texture(7)]],texture3d<half> source [[texture(8)]],texture3d<half> wind [[texture(9)]],texture2d<half> fogLayer [[texture(10)]],texture2d<float> heights [[texture(11)]],texture2d<half> fluid [[texture(12)]],uint2 id [[thread_position_in_grid]]){
 float2 res=float2(dep.get_width(),dep.get_height()),uv=(float2(id)+.5)/res;
 float z=dep.read(id);float3 p=unproject(uv,z,g),eye=g.eye.xyz,sun=g.sun.xyz;
 float3 rd=normalize(p-eye);float dist=distance(p,eye),warm=g.sun.w,t=g.eye.w;
 float4 nv=float4(norms.read(id)),m=float4(tex.read(id)); int k=z>=1.?0:int(nv.w+.5);
 float3 n=normalize(nv.xyz);if(dot(n,rd)>0)n=-n;
 float3 key=mix(float3(.62,.81,1),amber,warm);
 float3 haze=mix(float3(.055,.138,.23),float3(.58,.308,.161),warm);
 float3 color=0;
 float2 st=p.xz+p.y*float2(.57,.93);
 float jitter=hash(float2(id));
 if(k==0)color=sky(rd,sun,warm,t);
 else {
  float3 base=.1,extra=0;
  float f=fb(st*2.6);float texel=dist/res.y*.80;
  float3 bump=float3(noise(st*71),noise(st*59),noise(st*53))-.5;
  float ao=0;
  for(int j=0;j<9;j++){
   float a=j*2.4+jitter*6.28;
   float2 q=clamp(float2(id)+float2(cos(a),sin(a))*(1+(j+1)*res.y*.022/(1.+dist)),float2(0),res-1);
   float3 diff=unproject((floor(q)+.5)/res,dep.read(uint2(q)),g)-p;
   ao+=saturate(dot(n,normalize(diff))-.08)*saturate(1-length(diff)*2.87);
  }
  float occ=exp(-.35*ao);
  float3 sc=(g.shadow*float4(p+n*.018,1)).xyz;
  float lit=0;
  for(int j=0;j<5;j++)lit+=.2*vis(sm,sc+.00082*float3(sin(j*2.4),cos(j*2.4),0));
  if(k==1||k==4){
   float wet;
   if(k==1){
    // A trampled strip with pockets of decomposing leaves along the banks.
    float2 soil=p.xz*.53;
    float edge=abs(p.x)+.68*(f-.5)+.26*(noise(st*7.)-.5);
    float patch=smoothstep(.13,.93,edge+.18*fb(soil*2));
    Finish earth=surface(atlas,1,soil,texel*.54);
    Finish mulch=surface(atlas,7,float2(p.z+p.x*.53,p.x-p.z*.53)*.43,texel*.48);
    float mixSoil=saturate(patch*.84+.27*noise(st*1.62));
    base=mix(earth.albedo*float3(.86,.709,.54),mulch.albedo*float3(.84,1.04,.71),mixSoil)*(.63+.63*f);
    float2 xy=mix(earth.xy,float2(mulch.xy.x*.53+mulch.xy.y,mulch.xy.x-mulch.xy.y*.53),mixSoil);
    n=detail(n,xy*1.13,float3(1,0,0));
    wet=saturate(1.27-earth.rough-.31*patch+.38*noise(p.xz*4.))* .63;
   }else{
    float3 tri=pow(abs(n),float3(3.));tri/=max(.001,tri.x+tri.y+tri.z);
    float3 uvw=p*.71;
    Finish a=surface(atlas,6,uvw.zy,texel*.71);
    Finish b=surface(atlas,6,uvw.xz,texel*.71);
    Finish c=surface(atlas,6,uvw.xy,texel*.71);
    float3 rock=a.albedo*tri.x+b.albedo*tri.y+c.albedo*tri.z;
    float3 chip=float3(0,a.xy.y,a.xy.x)*tri.x+float3(b.xy.x,0,b.xy.y)*tri.y+float3(c.xy,0)*tri.z;
    float moss=smoothstep(.48,.84,f+.31*n.y+.072*noise(st*48))*smoothstep(.35,1.4,abs(p.x));
    base=rock*mix(float3(.67,.71,.75),float3(.68,.99,.41),moss)*(.32+m.z*.56);
    wet=.62-.43*moss;
    n=normalize(n+chip*1.12);
   }
   extra+=float3(.082,.131,.15)*pow(saturate(1+dot(rd,n)),4.)*wet*.48;
   extra+=key*pow(saturate(dot(reflect(rd,n),sun)),29.)*wet*1.6*lit;
   if(p.y< -18) extra+=key*.066*pow(1-abs(noise(st*3+t*.46)+noise(st*4-t*.57)-1),13.);
   if(k==1&&distance(p.xz,g.feet.xz)<1.16){
    occ*=.53+.47*smoothstep(.15,.69,length(p.xz-g.feet.xz));
    for(int foot=0;foot<2;foot++){
     float4 sole=foot?g.rightSole:g.leftSole;
     float2 axis=float2(sin(sole.w),-cos(sole.w));
     float2 delta=p.xz-sole.xz;
     float2 shoe=float2(dot(delta,float2(-axis.y,axis.x)),dot(delta,axis)-.051);
     shoe/=float2(.112,.211)+.68*sole.y;
     occ*=1.-.91*exp(-dot(shoe,shoe)*1.11-sole.y*21.);
    }
   }
  }
  if(k==2){
   float angle=atan2(m.y,m.x);
   float2 bark=float2(angle*.63662,m.z)+float2(.036,.029)*fb(p.xy+2.1*p.z);
   Finish wood=surface(atlas,0,bark,texel*.56);
   Finish cover=surface(atlas,7,st*.68,texel*.71);
   float moss=smoothstep(.49,.83,f+.3*n.y-.079*p.y+.25*cover.albedo.g+.076*noise(st*48));
   base=mix(wood.albedo*float3(.84,.77,.68),cover.albedo*float3(.51,.72,.25),moss)*(.45+.98*f);
   float crack=fb(float2(angle*14.,m.z*4.)+wood.xy*.19);
   float bloom=smoothstep(.61,.83,fb(st*4.9)+.12*noise(st*38.))*smoothstep(6.,1.,p.y);
   base=mix(base*(.46+.95*crack),float3(.21,.263,.11)*(.27+crack),bloom*.59);
   float3 axis=normalize(float3(n.z,.001,-n.x));
   n=detail(n,mix(wood.xy*1.38,cover.xy,moss),axis);
   extra=key*lit*pow(saturate(dot(sun,reflect(rd,n))),16.)*(1.-wood.rough)*.22;
   occ*=.58+.42*smoothstep(0.,1.7,p.y);
  }
  if(k==20||k==22){
   float speck=fb(m.xy*27.+m.z);
   float vein=smoothstep(.011,.001,abs(m.x));
   base=mix(float3(.087,.024,.005),float3(.43,.179,.026),m.z)*(.34+.87*speck+.21*vein);
   extra=base*(k==20?.34+.48*lit:.08);
  }
  if(k==21)base=float3(.026,.019,.014);
  if(k==15){
   float tuft=fb(p.xy*5.+p.z*.89);
   base=mix(float3(.009,.018,.016),float3(.049,.101,.038),tuft)*(.48+f);
   extra=base*(.1+.34*lit)*smoothstep(-.24,.67,n.y);
  }
  if(k==16){
   float petal=smoothstep(.73,.82,m.y);
   float angle=atan2(-m.w,m.x-.128);
   float filaments=pow(saturate(.5+.5*cos(angle*15.+m.y*9)),7.);
   float throat=smoothstep(.96,1.,m.y)*smoothstep(.07,.03,length(float2(m.x-.128,m.w)));
   float3 bell=mix(float3(.077,.058,.267),float3(.59,.534,.849),m.z*smoothstep(.77,1.,m.y));
   bell*=.82+.33*filaments+.19*cos(angle*5.);
   base=mix(float3(.048,.119,.018),mix(bell,float3(.79,.419,.063),throat),petal);
   extra=base*(.068+.11*lit)*petal;
  }
  if(k==17){
   float ring=length(float2(m.x,m.w+.094));
   float ray=atan2(m.x,m.w+.094);
   float grain=fb(st*63.);
   float band=sin(ring*145.+grain*2.+cos(ray*5.));
   float crust=smoothstep(.15,.18,m.y);
   float pores=sin(ray*69.+ring*47.);
   base=mix(float3(.64,.449,.231)*(.67+.15*pores),mix(float3(.163,.042,.007),float3(.489,.19,.042),.55+.42*band),crust)*(.57+.67*grain);
   base=mix(base,float3(.68,.512,.271),smoothstep(.309,.356,ring+.031*grain));
  }
  if(k==3){
   float2 blade=m.xy;
   float valley=abs(blade.x-.016*blade.y);
   float midrib=smoothstep(.009,.001,valley);
   float rib=abs(fract((m.y-valley*1.14+valley*valley*2.)*10.)-.5);
   float vein=midrib+.64*smoothstep(.067,.009,rib);
   float spots=noise(blade*21.+m.z*5.);
   float age=saturate(.53*m.z+.69*spots-.29);
   base=mix(float3(.013,.059,.015),float3(.112,.184,.033),age)*float3(.76+.31*m.z,m.w,.8);
   base*=.44+.23*f+.31*vein+.62*m.y;
   extra=base*key*(.42+1.06*pow(saturate(dot(rd,sun)),4.))*lit;
   extra+=.073*float3(.76,.84,.89)*pow(saturate(dot(reflect(rd,n),normalize(float3(-.33,.83,-.22)))),32.);
  }
  if(k==18){
   float3 w=pow(abs(n),float3(3.65));w/=max(.001,w.x+w.y+w.z);
   float2 bed=float2(p.x,-p.y-.108*p.x+.31*sin(.48*p.x)+.09*sin(1.2*p.x+.34*p.y));
   float2 side=float2(p.z,-p.y-.108*p.z+.31*sin(.48*p.z)+.09*sin(1.2*p.z+.34*p.y));
   float2 front=bed*float2(.053,.063);
   float2 edge=side*float2(.053,.063);
   float2 ledge=p.xz*.113;
   Finish A=surface(atlas,8,front,texel*.059);
   Finish B=surface(atlas,8,edge,texel*.06);
   Finish C=surface(atlas,6,ledge,texel*.114);
   Finish D=surface(atlas,2,float2(p.x+.71*p.z,-p.y+.17*p.x)*.21,texel*.21);
   constexpr sampler rockMap(coord::normalized,filter::linear,mip_filter::linear,address::repeat);
   float lod=max(0.,log2(texel*121.));
   float aoFront=atlas.sample(rockMap,front,27,level(lod)).r;
   float aoSide=atlas.sample(rockMap,edge,27,level(lod)).r;
   float occlusion=aoFront*w.z+aoSide*w.x+w.y;
   float3 rock=A.albedo*w.z+B.albedo*w.x+C.albedo*w.y;
   float3 micro=float3(A.xy.x,-A.xy.y,0)*w.z+float3(0,-B.xy.y,B.xy.x)*w.x+float3(C.xy.x,0,C.xy.y)*w.y;
   float3 grain=float3(wind.sample(repeatVolume,p*.043).xyz);
   float3 fleck=float3(wind.sample(repeatVolume,p*.34).xyz);
   float minerals=dot(rock,float3(.32,.51,.17));
   float rough=A.rough*w.z+B.rough*w.x+C.rough*w.y;
   float cavity=m.z>1.6?clamp(m.x,.06,1.):.58;
   float2 drainage=float2(p.x+.51*p.z,-p.y);
   float streak=fb(drainage*float2(1.44,.074)+grain.xy*.57);
   float runoff=smoothstep(.38,.82,streak+.24*grain.z+.12*f);
   float wet=saturate(.59*runoff+.62*smoothstep(1.,-28.,p.y)+.27*(1.-rough));
   float moss=smoothstep(.57,.84,.45*grain.x+.38*fleck.y+.32*n.y+.12*f+.12*runoff)*smoothstep(-31.,-5.,p.y);
   float3 shale=mix(float3(.334,.386,.405),float3(.569,.409,.289),grain.y*.76);
   float detailRock=.52+2.18*dot(D.albedo,float3(.34,.53,.13))+.16*fleck.x;
   float3 stone=shale*(.021+2.19*minerals)*detailRock;
   stone*=mix(.78,1.32,smoothstep(.31,.69,grain.z))*(1.-.68*wet);
   float3 cover=mix(float3(.009,.026,.012),float3(.084,.126,.033),fleck.x)*(.27+1.48*f);
   base=mix(stone,cover,moss);
   n=normalize(n+1.41*micro+.42*float3(D.xy,0)+.18*(fleck-.5));
   float3 bounce=reflect(rd,n);
   float skylight=saturate(.22+.73*n.y+.16*grain.y);
   float depth=smoothstep(-34.,1.,p.y);
   float rim=saturate(dot(n,normalize(float3(-.78,.48,-.15))));
   float grazing=pow(saturate(1+dot(rd,n)),4.);
   float shaft=smoothstep(.34,.76,grain.x*.48+.49*grain.z+.24*rim);
   float glow=wet*(.007+.079*grazing)*smoothstep(.24,.84,bounce.y);
   float gloss=pow(saturate(dot(bounce,normalize(float3(-.46,.73,-.51)))),44.);
   extra=base*float3(.29,.43,.56)*(.26+.82*skylight);
   extra+=base*key*rim*rim*depth*(.37+1.84*shaft*warm);
   extra+=glow*float3(.49,.72,.91)+key*wet*gloss*.18*(.31+.69*depth);
   extra+=key*pow(saturate(dot(bounce,sun)),71.)*wet*.72*lit;
   float ripple=noise(st*1.4+t*.26)+noise(st*1.57-t*.42)-1;
   extra+=float3(.23,.61,.62)*.073*pow(saturate(1-abs(ripple)),9.)*smoothstep(-29.,-34.,p.y);
   occ*=(.18+.9*cavity)*pow(saturate(occlusion),1.74);
  }
  if(k==6||k==19){
   float t=g.eye.w*waterRate;
   float2 q=p.xz;
   bool pool=k==6;
   float2 drift=pool?float2(.22,-.82):float2(-.37,-3.46);
   float2 a=q+t*drift;
   float boil=pool?m.z:0.;
   float radius=pool?m.w:0.;
   float tide=sin(2.25*radius-4.84*t+1.17*sin(.84*p.z+.51*p.x));
   if(pool){
    float phase=fract(t*.391);
    a=q+t*float2(.09,-.31)-m.xy*sin(phase*6.283)*.28;
   }
   float3 current=float3(wind.sample(repeatVolume,float3(a*.024,t*.026)).xyz)-.5;
   float3 eddies=float3(wind.sample(repeatVolume,float3(a*.107+.24*current.xy,-.051*t)).xyz)-.5;
   float2 wave=q+current.xy*.71+eddies.yz*.19;
   float2 capillary=float2(wind.sample(repeatVolume,float3(wave*float2(.46,.91)+drift*t*.38,t*.09)).xy)-.5;
   float3 normal=normalize(float3(.31*capillary.x+.18*eddies.x+.08*current.x,1,.42*capillary.y+.31*eddies.z+.12*current.z));
   if(pool){
    float2 outflow=m.xy*(tide*.29+.26*boil);
    normal=normalize(normal+float3(outflow.x,0,outflow.y)+boil*(capillary.xyx+eddies));
   }
   float3 refl=reflect(rd,normal);
   float fres=.036+.964*pow(saturate(1.+dot(normal,rd)),5.);
   float2 at=(q+float2(26,56))/64.;
   constexpr sampler basin(coord::normalized,filter::linear,address::clamp_to_edge);
   float bed=heights.sample(basin,at).r;
   float shallow=smoothstep(4.,0.,p.y-bed);
   float3 tint=float3(.001,.029,.032);
   float3 skyTone=mix(float3(.25,.57,.77),float3(.93,.62,.35),warm);
   float3 mirror=skyTone;
   float white=0.;
   if(pool){
    // Probe a broken reflection ray against the actual overhanging banks.
    float wall=0,foamLight=0;
    for(int j=1;j<=15;j++){
     float3 hit=p+refl*(.13*j*j+.28*j);
     float h=heights.sample(basin,(hit.xz+float2(26,56))/64.).r;
     foamLight=max(foamLight,float(source.sample(bounded,space(hit)).r)*(1.-wall));
     wall=max(wall,smoothstep(-.7,.13,h-hit.y));
    }
    mirror=mix(skyTone,float3(.022,.039,.034),wall);
    mirror=mix(mirror,float3(.55,.76,.87),foamLight);
    float2 moving=q+2.18*current.xy+.94*eddies.xy;
    float3 plume=float3(source.sample(bounded,space(float3(moving.x,-31.,moving.y))).rgb);
    float3 wash=float3(source.sample(bounded,space(float3(moving.x,-30.,moving.y-3.24))).rgb);
    float churn=saturate(.57*plume.x+.69*plume.y+plume.z*.43+wash.z*.39+wash.y*.25+boil);
    float phase=fract(.44*t);
    float2 curl=float2(current.y,-current.x);
    float2 flow=m.xy*5.41+curl*3.17+float2(-.39,1.41);
    float2 baseUV=q+.49*eddies.xy+current.xy*1.3;
    float3 frothy=mix(float3(wind.sample(repeatVolume,float3((baseUV-flow*phase)*.153,t*.024)).xyz),
      float3(wind.sample(repeatVolume,float3((baseUV-flow*fract(phase+.5))*.153,t*.024)).xyz),
      abs(phase*2.-1.))-.5;
    float bank=0.;
    for(int j=0;j<6;j++){
     float ang=j*1.047;
     float h=heights.sample(basin,at+float2(sin(ang),cos(ang))*(.011+.005*current.y)).r;
     bank+=smoothstep(-34.65,-33.94,h)/6.;
    }
    float network=1.-smoothstep(.003,.055,abs(frothy.x+.6*eddies.y+.21*capillary.x));
    float froth=saturate(.48+1.41*frothy.y+.36*frothy.x+.49*capillary.y+.22*tide*boil);
    white=smoothstep(.29,.93,churn*(.76+.31*eddies.y)+.53*froth+bank*.67-.27);
    white+=network*(.042+.73*churn+bank*.54)*(.47+.73*froth);
    float roller=smoothstep(.53,1.24,tide+.64*frothy.y+.31*eddies.z);
    white+=roller*(.26+.87*boil)*smoothstep(13.,4.,radius);
    white+=smoothstep(.59,.85,froth+.27*current.z+.14*capillary.y)*(.26+.57*churn);
    float depth=saturate(.48+.39*current.y+.39*churn-.75*bank+.13*shallow);
    tint=mix(float3(.001,.016,.026),float3(.004,.135,.129),depth);
    tint+=float3(.012,.079,.091)*(1.-wall)*(.74+.48*current.x);
    tint=tint*(1-.66*bank)+.071*churn;
    extra=mix(tint,mirror,.052+fres*.81);
    extra=mix(extra,float3(.48,.71,.76)*(.41+.94*froth),saturate(white));
   }else{
    float creek=smoothstep(-9.,-10.,p.y);
    float brink=max(smoothstep(.28,.0,m.y),creek);
    float foam=fb(a*1.28+eddies.xy*.48+current.xy*1.5);
    float rapids=smoothstep(.57,.83,foam+.31*eddies.z+.12*brink);
    float3 rock=mix(float3(.009,.029,.021),float3(.127,.24,.256),smoothstep(.055,.46,refl.y+.42*current.x));
    extra=rock*(.67+.51*brink)+key*warm*pow(saturate(dot(refl,sun)),148.)*.9;
    extra=mix(extra,float3(.51,.692,.725),saturate(rapids*(.39+.61*brink)+.29*brink*foam+.18*creek));
   }
   extra+=key*pow(saturate(dot(refl,sun)),388.)*2.13;
   base=0;
  }
  if(k==7)extra=float3(2.3,1.11,.32)*(.44+.56*m.z)*smoothstep(.61,.12,length(m.xy-.5));
  if(k==9||k==10){
   // Scratches are authored in plate space, never in screen/world space.
   float2 a=m.xy*2.56;
   Finish plate=surface(atlas,3,a,texel*3.5);
   float patina=fb(a*6.7+1.14*plate.albedo.r);
   float oxide=fb(a*32);
   float pits=smoothstep(.779,.908,noise(a*82+patina*2.9))*(1-smoothstep(.001,.006,texel));
   float temper=dot(plate.albedo,float3(.4,.43,.17));
   float micro=mix(noise(a*147),.5,smoothstep(.00075,.0031,texel));
   float scuff=smoothstep(.49,.77,.51*patina+.31*oxide+.29*micro);
   float edge=saturate(m.z*1.34+.37*m.w);
   float wear=smoothstep(.65,1.03,edge*.56+oxide*.46+micro*.16);
   float rust=smoothstep(.6,.76,.49*patina+.38*oxide+.21*micro+.19*m.w+.065*(1.-edge))*(1.-wear);
   float2 g=a*float2(8,12);
   float2 scar=float2(0);
   for(int l=0;l<4;l++){
    float2 h=g*float2(.54,3.7);
    float2 cell=floor(h);float2 q=fract(h)-.5;
    float k0=hash(cell+float(l)*4.);
    float d=q.y+(k0-.5)*q.x*.48+.044*(noise(a*74)-.5);
    float line=1.-smoothstep(.009,.086+min(.13,texel*17),abs(d));
    float cut=line*smoothstep(.49,.11,abs(q.x))*smoothstep(.707,.92,k0)*(.59+.47*micro);
    scar.x=max(scar.x,cut);scar.y+=sign(d)*cut;
    g=float2(dot(g,float2(.763,-.716)),dot(g,float2(.716,.763)))+8.09;
   }
   float scratches=scar.x*(1-smoothstep(.003,.011,texel));
   // A paired blade scrape with chipped edges across the right shoulder and brow.
   float gouge=0,lip=0;
   if(m.x>1.1&&k==9){
    bool brow=m.x>1.96;
    float2 q=m.xy-(brow?float2(2.04,1.62)+float2(.006,1.794):float2(1.02,.81)+float2(.389,1.489));
    float2 blade=brow?float2(.79,-.61):float2(.94,.34);
    float along=dot(q,blade);
    float across=dot(q,float2(-blade.y,blade.x))+.004*sin(19*along)+.0013*(micro-.5);
    float depth=(1-smoothstep(.028,brow?.064:.105,abs(along)))*(.73+.27*micro);
    float d=min(abs(across),.0013+abs(across-.009+.041*along));
    gouge=depth*(1-smoothstep(.001,.004,d));
    lip=depth*(1-smoothstep(.0003,.0018,abs(d-.004)));
   }
   float rough=clamp(.085+.32*plate.rough+.25*rust+.125*scuff+.21*m.w+.16*pits-.16*wear-.095*temper,.06,.73);
   n=detail(n,plate.xy*.088+float2(.021,-.026)*scar.y+.018*(micro-.5)+.065*pits+float2(.031,-.021)*(oxide-.5),float3(.8,.07,.6));
   float3 r=reflect(rd,n);
   constexpr sampler sphere(coord::normalized,filter::linear,mip_filter::linear,address::repeat);
   float2 sphereUV=float2(.5+atan2(r.x,r.z)*.1591549,.5-asin(clamp(r.y,-1.,1.))*.31831);
   float3 env=float3(pano.sample(sphere,sphereUV,level(1.48+rough*7.6)).rgb);
   env=mix(env,float3(dot(env,float3(.3,.58,.12))),.71);env=env/(env+1.64)*mix(float3(.58,.8,1.03),float3(2.15,1.31,.7),warm);
   env+=key*(7*pow(saturate(dot(sun,r)),122.)+1.36*pow(saturate(dot(r,normalize(float3(1,.63,.44)))),41.));
   float3 metal=k==10?float3(.99,.53,.16):float3(.33,.392,.438);
   float3 polished=mix(float3(.78,.91,1),float3(1,.67,.251),float(k==10));
   float3 oxidation=(k==10?float3(.029,.129,.103):float3(.162,.061,.021));
   float horizon=smoothstep(-.13,.24,r.y);
   env*=.62+.62*horizon;
   env+=mix(float3(.074,.114,.17),key*.19,warm)*smoothstep(.64,.938,r.y);
   metal=mix(metal,polished,.7*wear);
   metal=mix(metal,oxidation,rust*.84);
   float shade=(1.-.72*pits)*(1.-.32*m.w)*(1.-.36*scuff);
   extra=metal*(env*(1.01-rough)*(.78+.76*temper)+.14*pow(saturate(1-abs(dot(n,rd))),4.))*shade;
   extra*=1.-.78*gouge;
   extra+=polished*(.52*lip+.061*scratches+.057*wear)*(.4+.6*occ);
   base=metal*.14+oxidation*rust*.42;
   float rim=pow(saturate(1+dot(n,rd)),3.1);
   extra+=float3(.26,.4,.6)*rim*saturate(.34+n.y)*(.87-.64*warm);
   extra+=metal*(1.-rough)*float3(1,.77,.44)*pow(saturate(dot(r,normalize(float3(-.45,.26,-1)))),63.)*2.8;
  }
  if(k==11||k==13){
   Finish wool=surface(atlas,4,m.xy*float2(4.,5.),texel*4.);
   n=detail(n,.69*wool.xy,float3(.99,.01,.1));
   base=float3(.391,.014,.023)*(.23+1.57*wool.albedo.g)*(.65+.37*wool.rough);
   if(k==13){
    float u=min(m.x,1-m.x);
    float soil=smoothstep(.69,.99,m.y+.21*(fb(m.xy*19)-.4));
    base=mix(base,float3(.091,.044,.028),soil*.91);
    base*=.74+.38*fb(m.xy*48);
    if(abs(u-.034)<.004&&fract(m.y*117)<.68)base=float3(.64,.32,.09);
    if(abs(u-.043)<.005||abs(m.y-.967)<.006||abs(u-.02)<.003)base=float3(.84,.41,.094);
    float2 sig=(m.xy-float2(.5,.38))*float2(1,1.32);
    float r=length(sig);float a=atan2(sig.x,sig.y);
    if(abs(r-.154-.016*cos(16*a))<.003||abs(r-.165-.016*cos(16*a))<.002||abs(u-.072-.008*sin(m.y*147))<.002)base=float3(.76,.325,.047);
    if(abs(r-.122)<.004||r<.044||abs(r-.071)<.003||r<.198&&r>.08&&abs(sin(a*8))<.11*(.198-r)*10)base=float3(.93,.524,.132);
   }
   float nap=pow(saturate(1-abs(dot(n,rd))),3.);
   extra=(base*.38+float3(.039,.023,.016))*nap*(.42+.84*wool.rough);
   base*=.68+.66*fb(m.xy*38);
   if(k==13){
    float u=min(m.x,1.-m.x);
    float chain=abs(u-.057-.0075*sin(m.y*133.));
    float stitch=smoothstep(.0037,.0005,chain)*(.61+.39*sin(m.y*677.));
    extra+=float3(.39,.187,.045)*stitch;
   }
  }
  if(k==12){
   float3 r=reflect(rd,n);
   float rim=pow(saturate(1+dot(n,rd)),3.);
   if(m.z<1.5){
    // Alternating rows of tilted, interlinked rings. Fade to the coarser
    // response of the whole weave when individual links are below a pixel.
    float2 mail=m.xy*float2(95,137);
    float link=smoothstep(.008,.001,texel);
    float shine=0,occlude=0;
    for(int j=0;j<2;j++){
     float2 w=mail+float(j)*float2(.5,.5);
     float2 d=fract(w)-.5;d.y+=(j==1?.27:-.27)*d.x;
     float dst=length(d*float2(1.16,1))-.356;
     float wire=smoothstep(.109,.035,abs(dst));
     shine=mix(shine,(.028+.34*pow(saturate(.5+d.y-d.x*.54),3.))*(1.-7.*abs(dst)),wire);
     occlude=max(occlude,wire);
    }
    base=float3(.017,.013,.011)+float3(.072,.081,.092)*mix(.57,occlude,link);
    extra=float3(.57,.71,.88)*mix(.023,shine,link)*(.46+.65*saturate(.56+n.y));
   }else if(m.z<4.5||m.z>6.5){
    Finish hide=surface(atlas,5,m.xy*2.62,texel*2.62);
    float pores=fb(m.xy*107);
    float crease=fb(m.xy*float2(19.,89.)+pores*.48);
    float polish=smoothstep(.44,.77,pores*.43+.57*crease);
    float dust=smoothstep(.07,.013,m.w+.018*(pores-.5));
    n=detail(n,hide.xy*1.31+.047*(pores-.5),float3(.24,.09,1.));
    float3 stain=m.z<2.5?float3(.024,.014,.011):(m.z<3.5?float3(.43,.194,.066):float3(.137,.043,.018));
    if(m.z>6.5)stain=float3(.073,.023,.012);
    float lay=m.z<3.5?.76+.23*cos(1220*m.w):.72+.49*crease;
    base=stain*lay*(.49+3.43*hide.albedo.r)*(.79+.63*polish);
    if(m.z>2.5&&m.z<3.5){
     float wax=smoothstep(.25,.34,abs(fract(121.*m.x)-.5));
     base*=.42+.58*wax;
    }
    float spatter=smoothstep(.52,.81,noise(m.xy*99)+.21*pores)*smoothstep(.159,.014,m.w);
    base=mix(base,float3(.089,.054,.021)*(.44+.75*pores),saturate(dust*.42+spatter*.71));
    extra=base*.29+float3(.194,.156,.127)*(.3+polish)*rim;
    extra+=key*(.83-.59*hide.rough)*pow(saturate(dot(reflect(rd,n),normalize(float3(.3,.92,.25)))),19.)*.34;
   }else if(m.z<5.5){
    // Garnet enamel beneath the brass bezels.
    base=float3(.19,.002,.007);
    float flash=pow(saturate(dot(r,normalize(float3(.62,.81,.21)))),64.);
    extra=float3(.65,.012,.009)*(.04+.69*pow(saturate(-n.y+.12),3.)) + 2.*flash+rim*.17;
   }else{
    base=float3(.005,.003,.002);
    extra=rim*.022;
   }
  }
  if(k==14){
   // Dual longitudinal highlights around the moving fibre, independent of
   // the orientation of the underlying ribbon.
   float radial=sqrt(saturate(1.-m.w*m.w));
   float3 fibre=float3(cos(m.z)*radial,m.w,sin(m.z)*radial);
   float hue=fract(m.x*.618);
   float3 brown=mix(float3(.041,.012,.006),float3(.158,.054,.017),hue);
   float shaft=dot(fibre,normalize(sun-rd));
   float top=dot(fibre,normalize(float3(.38,.92,.25)-rd));
   float core=exp(-79.*(top+.19)*(top+.19));
   float secondary=exp(-56.*(shaft-.116)*(shaft-.116));
   float glint=pow(saturate(1.-abs(dot(n,rd))),3.);
   base=brown*(.62+.36*m.y);
   extra=(brown*1.08*secondary+float3(.091,.064,.044)*core)*(.33+.64*hue)*(.47+.53*lit);
   extra+=key*glint*(.057+.19*warm)*(.38+.62*lit)*hue;
  }
  float3 amb=mix(float3(.143,.246,.377),float3(.154,.15,.19),warm)*(.57+.56*n.y);
  float wrap=saturate(.14+.86*dot(n,sun));
  color=(base*(amb+key*lit*wrap*(1.22+warm*1.87))+extra)*occ;
 }
 // Reconstruct optical thickness, surface slope, shading and transmission
 // from the overlapping parcels in front of the nearest opaque surface.
 float4 fine=float4(fluid.read(id));
 float4 flux=fine;
 if(t>=17.){
  float2 d=float2(.0037,.0078);
  float2 cross=float2(-d.x,d.y);
  float2 h=float2(d.x*.65,0),v=float2(0,d.y*.51);
  float4 halo=visibleWater(fluid,uv+d,dist)+visibleWater(fluid,uv-d,dist)
     +visibleWater(fluid,uv+cross,dist)+visibleWater(fluid,uv-cross,dist);
  float4 mid=visibleWater(fluid,uv+v,dist)+visibleWater(fluid,uv-v,dist)
     +visibleWater(fluid,uv+h,dist)+visibleWater(fluid,uv-h,dist);
  flux=mix(fine,fine*.21+mid*.092+halo*.1055,smoothstep(17.,19.,t));
 }
 if(flux.x>.002){
  float depth=min(dist,flux.y/flux.x);
  float foam=saturate(flux.z/flux.x);
  float bright=flux.w/flux.x;
  float3 point=eye+depth*rd;
  float4 nearFlux;
  nearFlux.x=fluid.read(uint2(max(0.,id.x-1.),id.y)).x;
  nearFlux.y=fluid.read(uint2(min(res.x-1,id.x+1.),id.y)).x;
  nearFlux.z=fluid.read(uint2(id.x,max(0.,id.y-1.))).x;
  nearFlux.w=fluid.read(uint2(id.x,min(res.y-1,id.y+1.))).x;
  float2 slope=(nearFlux.xz-nearFlux.yw)/(.44+flux.x);
  // Carry the structure of the breakers downstream in flight-time
  // coordinates. Foam at a strike instead follows a rising, rolling eddy.
  float clock=t*waterRate;
  float3 cloud=float3(source.sample(bounded,space(point)).xyz);
  float impact=smoothstep(.14,.89,cloud.y+.44*cloud.z);
  float height=sqrt(max(.0,1.6-point.y)*.204);
  float3 path=float3(point.x*.061,(height-clock)*.23,point.z*.045);
  float3 wake=float3(wind.sample(repeatVolume,path).xyz)-.5;
  float3 roll=float3(wind.sample(repeatVolume,point*.052+float3(.019,-.127,-.08)*clock).xyz)-.5;
  wake=mix(wake,roll,impact);
  float3 along=float3(point.x*.17,(height-clock)*.89,point.z*.065);
  float3 tumble=point*.145+float3(.11,-.52,-.24)*clock;
  float3 billow=float3(wind.sample(repeatVolume,along+wake*.23).xyz)-.5;
  if(impact>0.)billow=mix(billow,float3(wind.sample(repeatVolume,tumble+wake*.23).xyz)-.5,impact);
  float3 curl=float3(wind.sample(repeatVolume,along*3.51+wake*.72+billow*.26).xyz)-.5;
  float3 froth=float3(wind.sample(repeatVolume,along*8.7+curl*.42+billow*.92).xyz)-.5;
  if(impact>0.){
   curl=mix(curl,float3(wind.sample(repeatVolume,tumble*3.51+wake*.72+billow*.26).xyz)-.5,impact);
   froth=mix(froth,float3(wind.sample(repeatVolume,tumble*8.7+curl*.42+billow*.92).xyz)-.5,impact);
  }
  float detail=.43*wake.y+.74*billow.x+.52*curl.z+.26*froth.y;
  float mass=flux.x*clamp(1.+detail*.99,.31,1.88);
  // Reconstruct thin aerated spray from neighbourhood density. One
  // isolated parcel has almost no opacity, dense columns block the sky.
  float alpha=1.-exp(-mass*(.14+1.18*smoothstep(.12,1.13,mass)));
  float3 normal=normalize(float3(slope*.72+billow.xy*.96+curl.xy*.87+froth.xy*.61,1.));
  float scatterLight=dot(normal,normalize(float3(-.54,-.77,.39)));
  float shadow=exp(-.098*mass-.52*cloud.x-.51*cloud.y);
  float occlusion=.39+.62*shadow;
  float high=smoothstep(-29.,3.,point.y);
  float3 clear=float3(.007,.062,.071)+float3(.042,.135,.153)*(.5+.5*scatterLight);
  bright+=.51*wake.x+.28*billow.y+.17*billow.z+.64*detail;
  float3 bubbles=mix(float3(.194,.321,.421),float3(.51,.69,.782),high);
  float3 flow=mix(clear,bubbles,saturate(.036+.91*foam+.56*(bright-.78)+.27*detail));
  flow*=occlusion*(.37+.68*bright+.43*scatterLight);
  flow+=key*warm*high*high*(.016+.16*shadow)*(.16+.83*foam);
  flow+=float3(.51,.77,.91)*.37*pow(saturate(scatterLight),11.);
  color=mix(color,flow,alpha);
  dist=mix(dist,depth,alpha);
  p=eye+rd*dist;
 }
 // Reconstruct the shafts independently from the material. A
 // depth mismatch must never brighten an opaque foreground silhouette.
 float lim=min(78.,dist);
 float3 atmosphere=resolveAir(airLayer,uv,res,dist,eye,rd,t,sm,g,jitter);
 float air=atmosphere.x,scatter=atmosphere.y,spray=atmosphere.z;
 float forward=pow(saturate(dot(rd,sun)),5.);
 if(rd.y<0 && t>19)haze=mix(haze,float3(.041,.104,.179),smoothstep(0.,.59,-rd.y)*.81);
 float fog=1-exp(-air*lim/20*mix(.041,.007,warm));
 if(p.y<0&&t>20)fog=mix(fog,.34,smoothstep(.0,-31.,p.y)*.39);
 if(k!=0)fog=mix(fog,.87,smoothstep(56.,112.,dist)*.84);
 color=mix(color,haze*.49,fog*(k==0?.24:(k==18?.78:k==21?.15:1.)));
 color+=key*(.19+1.3*forward)*mix(1.,.42,smoothstep(0.,16.,-p.y))*scatter*lim/20*mix(.021,.005,warm);
 color=mix(color,mix(float3(.32,.51,.63),float3(.79,.714,.62),warm),1-exp(-spray*lim*.0086));
 constexpr sampler mistSampler(coord::normalized,filter::linear,address::clamp_to_edge);
 // Half-resolution spray only exists inside the gorge. Check the
 // full-resolution ray against its bounds before upsampling any mist.
 float3 nearFog=(float3(-22,-36,-54)-eye)/rd,farFog=(float3(34,2,-18)-eye)/rd;
 float3 entry=min(nearFog,farFog),exit=max(nearFog,farFog);
 if(min(dist,min(exit.x,min(exit.y,exit.z)))>max(0.,max(entry.x,max(entry.y,entry.z)))){
  float4 foggy=float4(fogLayer.sample(mistSampler,uv));
  color=color*foggy.w+foggy.rgb;
 }
 // Backlit pockets of drifting vapour between the camera and the falls.
 if(t>=20. && t<27. && dist>12.){
   float3 nearHaze=eye+rd*min(dist*.65,28.);
   float lightZone=smoothstep(-.68,.75,sin(nearHaze.x*.39+nearHaze.y*.19+nearHaze.z*.18));
   float drift=float(wind.sample(repeatVolume,nearHaze*.025+float3(t*.021,t*-.008,0)).x);
   float opacity=smoothstep(.0,-14.,nearHaze.y)*smoothstep(12.,49.,dist);
   color=mix(color,float3(.201,.319,.408)+.36*key*lightZone,opacity*(.026+.22*drift*drift));
 }
 outp.write(half4(half3(color),half(min(dist,300.))),id);
}
// Filter highlights at quarter resolution. Wide random taps across the
// solar disc previously injected bright speckles into dark silhouettes.
kernel void highlights(texture2d<half> hdr [[texture(4)]],
 texture2d<half,access::write> outp [[texture(14)]],uint2 id [[thread_position_in_grid]]){
 constexpr sampler sp(coord::pixel,filter::linear,address::clamp_to_edge);
 float3 result=0;
 for(int j=0;j<2;j++)for(int i=0;i<2;i++){
  float2 uv=float2(id*4+uint2(i,j)*2+1);
  float3 b=float3(hdr.sample(sp,uv).rgb);
  result+=clamp(b-.56,0.,1.75);
 }
 outp.write(half4(half3(result*.25),1),id);
}
kernel void soften(texture2d<half> src [[texture(14)]],
 texture2d<half,access::write> outp [[texture(15)]],constant float2 &axis [[buffer(1)]],
 uint2 id [[thread_position_in_grid]]){
 constexpr sampler sp(coord::pixel,filter::linear,address::clamp_to_edge);
 float2 center=float2(id)+.5;
 float3 sum=float3(src.read(id).rgb);
 float weight=1.;
 for(int i=0;i<6;i++){
  float x=1.5+2.*i;
  float w=2.*exp(-x*x*.029);
  float2 offset=axis*x;
  sum+=w*float3(src.sample(sp,center+offset).rgb+src.sample(sp,center-offset).rgb);
  weight+=2.*w;
 }
 outp.write(half4(half3(sum/weight),1),id);
}
kernel void grade(constant Globals &g [[buffer(0)]],texture2d<half> bloom [[texture(14)]],texture2d<half,access::read> norms [[texture(2)]],texture2d<half> hdr [[texture(4)]],texture2d<float,access::write> outp [[texture(5)]],uint2 id [[thread_position_in_grid]]){
 constexpr sampler sp(coord::normalized,filter::linear,address::clamp_to_edge);
 float2 res=float2(outp.get_width(),outp.get_height()),uv=(float2(id)+.5)/res;
 float4 c=float4(hdr.sample(sp,uv));
 float coc=saturate(abs(c.w-g.lens.x)/max(c.w,.1)-.076)*g.lens.y*res.y*.018;
 float3 glow=0,col=c.rgb;float weight=1;
 if(coc<.6){
  float2 r=.64/res;
  float3 a=float3(hdr.sample(sp,uv+r).rgb)+float3(hdr.sample(sp,uv-r).rgb);
  r.x=-r.x;
  float3 b=float3(hdr.sample(sp,uv+r).rgb)+float3(hdr.sample(sp,uv-r).rgb);
  float3 hood=(a+b)*.25;
  float w=.14+.44*smoothstep(.038,.32,length(hood-c.rgb));
  // At the wide end of the crane move, the tips of individual hair
  // ribbons may be narrower than a pixel. Resolve coverage locally.
  if(c.w>4.&&norms.read(id).w==half(14))w=max(w,.84*smoothstep(4.,8.,c.w));
  col=mix(col,hood,w);
 }
 float rand=hash(float2(id));
 if(coc>.38)for(int i=0;i<16;i++){
  float a=i*2.4+rand*6.28;
  float2 axis=float2(sin(a),cos(a))/res;
  float r=(i+rand)/16.;
  float4 other=float4(hdr.sample(sp,uv+axis*coc*sqrt(r)));
  float w=smoothstep(.48,.94,other.a/c.w);
  col+=w*other.rgb;weight+=w;
 }
 float2 tap=2.15/res;
 glow=float3(bloom.sample(sp,uv).rgb);
 float3 close=0;
 for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){
   float3 b=float3(hdr.sample(sp,uv+tap*float2(i,j)).rgb);
   close+=clamp(b-.56,0.,1.75);
 }
 col=col/weight+mix(glow,close/9.,.24)*(.224+.128*g.sun.w);
 float4 sun=g.vp*float4(g.sun.xyz,0);
 float2 center=sun.xy/sun.w*float2(.5,-.5);
 if(sun.w>0)col+=amber*g.sun.w*.064*exp(-55*length((uv-.5+center*.69)*float2(2.38,1)));
 col*=float3(.95,1,1.03);col*=1.12-1.21*dot(uv-.5,uv-.5);
 col=(col*(2.51*col+.03))/(col*(2.43*col+.59)+.14);
 col=pow(saturate(col),float3(.48))+.024*(rand-.5);
 outp.write(float4(saturate(col)*g.feet.w,1),id);
}
