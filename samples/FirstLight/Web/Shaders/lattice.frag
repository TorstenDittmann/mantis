layout(location=0) out vec4 corners;
void main(){
 vec2 i=floor(gl_FragCoord.xy)-128.;
 corners=vec4(hash(i),hash(i+vec2(1.,0.)),hash(i+vec2(0.,1.)),hash(i+1.));
}
