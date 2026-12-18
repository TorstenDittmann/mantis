in vec2 off;in vec4 moments;out vec4 frag;
void main(){float r=saturate(1.-dot(off,off));frag=moments*r*r;}
