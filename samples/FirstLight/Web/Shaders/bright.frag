layout(location=0) out vec4 frag;
void main(){vec2 id=floor(gl_FragCoord.xy);
 vec3 result=vec3(0.);
 for(float j=0.;j<2.;j++)for(float i=0.;i<2.;i++){
  vec2 uv=vec2(id*4.+vec2(i,j)*2.+1.);
  vec3 b=vec3(texture(hdr,uv/sizePx).rgb);
  result+=clamp(b-.56,0.,1.75);
 }
 frag=(vec4(vec3(result*.25),1.));
}
