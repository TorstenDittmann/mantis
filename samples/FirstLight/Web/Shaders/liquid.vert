layout(location=0) in vec3 posIn;
layout(location=1) in vec3 normIn;
layout(location=2) in vec4 colorIn;
layout(location=3) in vec2 uvIn;
layout(location=4) in mat4 model;
layout(location=8) in vec4 tint;
uniform float k;
vec4 project(vec4 v){return vec4(v.x,-v.y,2.*v.z-v.w,v.w);}
out vec2 off;out vec4 moments;void main(){
mat4 s=model;
 float life=max(.01,s[0].w);
 float t=g.eye.w*waterRate;
 float a=fract(t/life+s[1].w);
 float age=a*life;
 float birth=t-age;
 vec3 start=s[0].xyz,v=s[1].xyz;
 float size=s[2].x,mode=s[2].z;
 // Sample the same upstream pressure wave for the fall, rebound and splash.
 vec4 inlet=tint;
 vec3 field=vec3(.042*inlet.x,.156*(birth-inlet.w),.039*inlet.z);
 vec3 surge=vec3(texture(wind,field).xyz)-.5;
 vec3 curl=vec3(texture(wind,field*3.67+.074*surge).xyz)-.5;
 float inletWave=sin(pulseFrequency*(birth-inlet.w)-phasePerMetre*inlet.x);
 float pulse=smoothstep(-.32,.35,surge.z+.46*curl.x+.145*inletWave);
 vec3 impulse=(2.69*surge+1.05*curl)*vec3(.91,.55,1.19);
 // Deflection tapers at the receiver. An impact throws an expanding,
 // aerated crown up and out, stronger as a surge reaches the ledge.
 float gain=mode==0.?1.:.64;
 float deflect=age*(1.-a*a)*gain;
 // Keep ballistic gravity constant for the crown. Stronger pulses
 // lift a larger mass past the lip and carry it farther from the jet.
 if(mode==3.)v.xz*=.68+.52*pulse;
 vec3 p=start+v*age+impulse*deflect;
 p.y-=4.905*age*age;
 v+=impulse*(1.-3.*a*a)*gain;
 v.y-=9.81*age;
 float aeration=mode>0.?.99:smoothstep(.06,1.33,age+.42*surge.x+.19*curl.x);
 // Integrate overlapping, compact volumes. Limit elongation even at
 // terminal speed so the visible edge belongs to the whole jet.
 float radius=size*(.72+.32*aeration+.17*pulse);
 if(mode==3.)radius*=(.83+.25*pulse)-.33*a;
 float stretch=mode>=2.?.009:mix(.014,.026,s[3].x);
 vec4 clip=g.vp*vec4(p,1.);
 vec4 velocity=g.vp*vec4(v,0.);
 vec2 slope=velocity.xy-clip.xy*velocity.w/max(.1,clip.w);
 mat4 rows=transpose(g.vp);
 vec2 f=vec2(length(rows[0].xyz),length(rows[1].xyz));
 vec2 major=slope/f;
 float speed=length(major);
 major=speed>.0001?major/speed:vec2(0.,1.);
 vec2 minor=vec2(-major.y,major.x);
 vec2 xy=posIn.xy*2.;
 clip.xy+=f*(minor*radius*xy.x+major*(radius+min(radius*2.25,speed*stretch))*xy.y);
 float charge=s[2].y*(.33+.46*pulse+.11*curl.x);
 if(mode==1.)charge*=.71-.17*a;
 if(mode==2.)charge*=.27;
 if(mode==3.)charge*=(.095+1.65*pulse*pulse)*(1.-smoothstep(.53,.99,a)*.76);
 charge*=mix(.61,1.03,s[3].y)*smoothstep(.0,.072,life-age);
 float depth=length(p-g.eye.xyz);
 float light=.56+.38*s[3].z+.63*surge.y+.35*curl.y;

gl_Position=project(clip);off=xy;moments=vec4(1.,depth,aeration,light)*max(.0,charge);
}
