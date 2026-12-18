uniform float k;
in vec4 attr;in vec3 normal;
layout(location=0) out vec4 normsOut;
layout(location=1) out vec4 uvOut;
void main(){
#ifdef MOTES
 if(k==7.&&length(attr.xy-.5)>.46)discard;
#endif
 normsOut=vec4(normalize(normal),k);uvOut=attr;
}
