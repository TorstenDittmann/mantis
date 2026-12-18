#version 300 es
precision highp float;
precision highp int;
precision highp sampler2DShadow;
precision highp sampler2DArray;
precision highp sampler2D;
precision highp sampler3D;
#define saturate(x) clamp(x,0.,1.)
#define READ(t,p) texelFetch(t,ivec2(p),0)
#define DEP(p) READ(dep,p).r
uniform vec2 sizePx;
uniform sampler2D dep,norms,tex,pano,fogLayer,heights,fluid,airLayer,hdr,bloom,src;
uniform sampler2DArray atlas;
uniform sampler3D wind,source;
uniform sampler2DShadow sm;
struct Globals {mat4 vp,shadow;vec4 eye,sun,feet,lens;mat4 inv;vec4 leftSole,rightSole;};
layout(std140) uniform Scene { Globals g; };
float hash(vec2 p){
 vec3 a=fract(p.xyx*vec3(.1031,.1030,.0973)); a+=dot(a,a.yzx+33.33);return fract((a.x+a.y)*a.z);
}
float noise(vec2 p){
 vec2 i=floor(p),u=fract(p);u=u*u*(3.-2.*u);
 return mix(mix(hash(i),hash(i+vec2(1.,0.)),u.x),mix(hash(i+vec2(0.,1.)),hash(i+1.),u.x),u.y);
}
float fb(vec2 p){
 float sum=0.,a=.51;for(float i=0.;i<6.;i++){sum+=a*noise(p);p=vec2(1.68*p.x+1.23*p.y,1.68*p.y-1.23*p.x)+3.1;a*=.51;}return sum;
}
// Froude scaling for the apparent height of the gorge. Water, foam and
// entrained air share a clock independent of the dolly, cloth and sunlight.
const float waterRate=.435;
// Keep in sync with the propagation delays baked by Water.cs.
const float pulseFrequency=3.36,phasePerMetre=.43;
