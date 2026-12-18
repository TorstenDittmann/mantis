layout(location=0) out vec4 frag;
uniform vec2 axis;void main(){vec2 id=floor(gl_FragCoord.xy);
 vec2 center=vec2(id)+.5;
 vec3 sum=vec3(READ(src,id).rgb);
 float weight=1.;
 for(float i=0.;i<6.;i++){
  float x=1.5+2.*i;
  float w=2.*exp(-x*x*.029);
  vec2 offset=axis*x;
  sum+=w*vec3(texture(src,(center+offset)/sizePx).rgb+texture(src,(center-offset)/sizePx).rgb);
  weight+=2.*w;
 }
 frag=(vec4(vec3(sum/weight),1.));
}
