layout(location=0) in vec3 posIn;
layout(location=1) in vec3 normIn;
layout(location=2) in vec4 colorIn;
layout(location=3) in vec2 uvIn;
layout(location=4) in mat4 model;
layout(location=8) in vec4 tint;
uniform float k;
vec4 project(vec4 v){return vec4(v.x,-v.y,2.*v.z-v.w,v.w);}
struct Vertex {vec3 p,n;vec4 c;vec2 uv;};
struct Inst {mat4 m;vec4 c;};
float poolWave(Vertex v,float waterTime){
 float a=waterTime*pulseFrequency;
 return dot(vec2(v.uv),vec2(sin(a),-cos(a)));
}
vec3 world(Vertex v,Inst i,float k,float t){
 vec3 p=(i.m*vec4(v.p,1.)).xyz;
 if(k==4. && p.z< -9.){
   float h=fb(p.xy*.26+p.z*.114);
   p.xz+=vec2(2.5,-1.9)*(h-.52);
   p.y+=3.21*(fb(p.xz*.33)-.49);
 }
 if(k==15.&&v.p.y>1.04){
  float offset=i.m[3].x+i.m[3].z;
  float twist=.21*sin(offset*2.+v.p.y*4.16);
  p.y+=length(i.m[1].xyz)*(.31*v.p.x+.29*v.p.z+twist);
  p.x+=length(i.m[1].xyz)*(.033*v.p.y*sin(offset+v.p.y*.41)+.007*v.p.y*sin(t*.73+offset));
 }
 if(k==16.)p.x+=v.p.y*v.p.y*.031*sin(t*1.98+p.z);
 if(k==3. && p.y<1.3)p.y-=.27*length(i.m[1].xyz)*v.p.y*v.p.y;
 if(k==3.){
  float g=t*1.45+p.x*.8+p.z*.35;
  p+=vec3(.114*sin(g)+.048*cos(t*3.1+p.z*3.),.042*sin(g*2.),.052*cos(g))*v.p.y*length(i.m[1].xyz);
 }
 if(k==20.){
  vec3 o=i.m[3].xyz;
  float a=fract(o.y+t*(.055+.046*i.c.r));
  float gust=2.86*t+o.z+i.c.b*18.;
  float twist=3.4*sin(gust*.61)+2.3*t;
  vec3 b=p-o;
  b.xy=vec2(b.x*cos(twist)+b.y*sin(twist),b.y*cos(twist)-b.x*sin(twist));
  b.yz=vec2(b.y*cos(gust)-b.z*sin(gust),b.z*cos(gust)+b.y*sin(gust));
  o.y=8.3-9.2*a+.15*cos(gust);
  p=o+b+vec3(2.8*a+.54*sin(gust*.49),0.,.41*cos(twist*.58));
 }
 if(k==21.){
  vec3 o=i.m[3].xyz,b=p-o;
  float a=abs(v.p.z),phase=t*(13.6+i.c.r*3.)+i.c.b*31.;
  float glide=smoothstep(-.46,.49,sin(t*1.73+i.c.g*18.));
  float flex=.14+.076*sin(phase*.21)+glide*.97*sin(phase-1.72*a);
  float bank=.44*sin(t*.81+o.x*.07)+.35*glide;
  b.y+=abs(b.z)*sin(flex);b.z*=cos(flex);
  b.yz=vec2(b.y*cos(bank)+b.z*sin(bank),b.z*cos(bank)-b.y*sin(bank));
  float flight=t-29.;
  b.x+=flight*(5.8+i.c.g*.63);
  b.y+=.61*flight+.61*cos(o.z+flight*.72)+.061*glide*sin(phase);
  b.z+=3.7*sin(flight*.53+o.x*.07);
  p=o+b;
 }
 if(k==19.||k==6.)t*=waterRate;
 if(k==19.)p.y+=.052*sin(t*2.14+p.x*2.+p.z*1.33)+.055*cos(p.z*2.4-t*2.6+p.x);
 if(k==6.){
   float r=v.c.w,energy=v.c.z;
   float crest=poolWave(v,t);
   float broad=sin(2.25*r-4.84*t+1.17*sin(.84*p.z+.51*p.x));
   float peak=sin(6.4*r-8.31*t+.68*p.x+.92*cos(p.z*2.));
   float chop=noise(p.xz*2.6-t*v.c.xy*1.83)-.5;
   p.y+=.061*sin(p.z*1.28+p.x-t*1.3)+.046*cos(2.*p.x-1.5*t+.42*p.z);
   p.y+=smoothstep(18.,7.,r)*(.178*broad+.086*peak)*smoothstep(.0,.51,r);
   p.y+=energy*(.73*chop+.27*peak+.33*broad-.27);
   p.y+=crest*(.31+.58*energy)*smoothstep(13.,2.,r);
 }
 return p;
}

uniform bool shadowPass;
uniform mat4 chest;
uniform sampler2D guides;
out vec3 normal;
out vec4 attr;
vec3 knot(int i){return texelFetch(guides,ivec2(i%128,i/128),0).xyz;}
void main(){
 Vertex v=Vertex(posIn,normIn,colorIn,uvIn);
 Inst i=Inst(model,tint); float t=g.eye.w,j=float(gl_InstanceID);
 if(k==13.){
  int index=gl_VertexID,x=index%49,y=index/49;
  v.p=knot(index);
  v.n=normalize(cross(knot(index+int(x<48))-knot(index-int(x>0)),knot(index+(y<45?49:0))-knot(index-(y>0?49:0))));
  i.m=chest;
 }else if(k==14.){
  int strand=gl_VertexID/48,pt=(gl_VertexID/2)%24,guide=strand/6,q=2254+guide*24+pt;
  vec3 tanV=normalize(knot(q+int(pt<23))-knot(q-int(pt>0))+vec3(0,.00001,0));
  float a=float(strand),u=float(pt)/23.,b=a*2.4+u*.61;
  vec3 axis=vec3(sin(b),0,cos(b));
  v.p=knot(q)+axis*(.0053+.007*u+.004*sin(a*2.2+u*14.-t*3.41)+(gl_VertexID%2==0?-1.:1.)*.0023*(1.-.89*u));
  v.p.x+=.009*u*sin(12.*u+float(guide)*.34-t*3.8);
  v.n=normalize(cross(axis,tanV)+vec3(0,1e-7,0));
  v.c.xyz=mat3(chest)*tanV;
  i.m=chest;
 }
#ifdef SHADOW
 gl_Position=project(g.shadow*vec4(world(v,i,k,t),1));
#else

 vec3 p=world(v,i,k,t);vec3 n=normalize(i.m[0].xyz*v.n.x/max(1e-8,dot(i.m[0].xyz,i.m[0].xyz))+i.m[1].xyz*v.n.y/max(1e-8,dot(i.m[1].xyz,i.m[1].xyz))+i.m[2].xyz*v.n.z/max(1e-8,dot(i.m[2].xyz,i.m[2].xyz)));
 vec4 uv=vec4(v.uv,i.c.rg);
 if(k>=9.&&k<=12.){
   uv.xy=vec2(v.p.x+.78*v.p.z,v.p.y-.27*v.p.z);
   if(k==12.)uv=vec4(v.p.x*.51-v.p.z,v.p.y+.27*v.p.z,v.c.r,v.p.y);
   if(k<=10.){uv.xy+=vec2(.34,.27)*v.c.b;uv.zw=vec2(v.c.rg);}
 }
 if(k==14.){
   vec3 tangent=vec3(v.c.xyz);
   uv.zw=vec2(atan(tangent.z,tangent.x),tangent.y);
 }
 if(k==6.){
   uv=vec4(v.c);
   uv.z=saturate(uv.z+(.18+.39*uv.z)*poolWave(v,t*waterRate)*smoothstep(12.,2.,uv.w));
 }
 if(k==16.||k==17.)uv.xy=v.p.xy;
 if(k==3.||k==20.||k==22.)uv.xy=vec2(v.p.x,v.p.y);
 if(k==2.){
   float a=atan(v.p.z,v.p.x);
   uv=vec4(cos(a),sin(a),v.p.y*.54,clamp(length(i.m[0].xyz),.14,2.));
 }
 if(k==16.||k==17.)uv.w=v.p.z;
 vec4 pos=g.vp*vec4(p,1.);
 if(k==7.){
  vec3 q=i.m[3].xyz;
  q+=vec3(.55*sin(t*.53+j),.38*cos(t*.69+j),sin(t*.43+j));
  pos=g.vp*vec4(q,1.);pos.xy+=vec2(v.p.xy)*min(i.m[0].x,.007*max(.1,pos.w))*vec2(1.1,2.62);
  uv.z=sin(t*2.+j)*.4+.6;
 }

 normal=n;attr=uv;gl_Position=project(pos);
#endif
}
