vec4 visibleWater(sampler2D fluid, vec2 uv, float receiver){

 vec4 m=vec4(texture(fluid,uv));
 return m.y<=receiver*m.x?m:vec4(0.);
}
void main(){vec2 id=floor(gl_FragCoord.xy);
 vec2 res=sizePx,uv=(vec2(id)+.5)/res;
 float z=DEP(id);vec3 p=unproject(uv,z,g),eye=g.eye.xyz,sun=g.sun.xyz;
#ifdef DRY
 vec3 rd=normalize(p-eye);float dist=distance(p,eye),warm=0.,t=g.eye.w;
#else
 vec3 rd=normalize(p-eye);float dist=distance(p,eye),warm=g.sun.w,t=g.eye.w;
#endif
 vec4 nv=vec4(READ(norms,id)),m=vec4(READ(tex,id)); float k=z>=1.?0.:floor(nv.w+.5);
 vec3 n=normalize(nv.xyz);if(dot(n,rd)>0.)n=-n;
 vec3 key=mix(vec3(.62,.81,1.),amber,warm);
 vec3 haze=mix(vec3(.055,.138,.23),vec3(.58,.308,.161),warm);
 vec3 color=vec3(0.);
 vec2 st=p.xz+p.y*vec2(.57,.93);
 float jitter=hash(vec2(id));
 if(k==0.)color=sky(rd,sun,warm,t);
 else {
  vec3 base=vec3(.1),extra=vec3(0.);
  float f=0.;if(k<=4.||k==15.||k==18.)f=fb(st*2.6);float texel=dist/res.y*.80;
  vec3 bump=vec3(noise(st*71.),noise(st*59.),noise(st*53.))-.5;
  float ao=0.;
  for(float j=0.;j<9.;j++){
   float a=j*2.4+jitter*6.28;
   vec2 q=clamp(vec2(id)+vec2(cos(a),sin(a))*(1.+(j+1.)*res.y*.022/(1.+dist)),vec2(0.),res-1.);
   vec3 diff=unproject((floor(q)+.5)/res,DEP(vec2(q)),g)-p;
   ao+=saturate(dot(n,normalize(diff))-.08)*saturate(1.-length(diff)*2.87);
  }
  float occ=exp(-.35*ao);
  vec3 sc=(g.shadow*vec4(p+n*.018,1.)).xyz;
  float lit=0.;
  for(float j=0.;j<5.;j++)lit+=.2*vis(sm,sc+.00082*vec3(sin(j*2.4),cos(j*2.4),0.));
  if(k==1.||k==4.){
   float wet;
   if(k==1.){
    // A trampled strip with pockets of decomposing leaves along the banks.
    vec2 soil=p.xz*.53;
    float edge=abs(p.x)+.68*(f-.5)+.26*(noise(st*7.)-.5);
    float soilPatch=smoothstep(.13,.93,edge+.18*fb(soil*2.));
    Finish earth=surface(atlas,1.,soil,texel*.54);
    Finish mulch=surface(atlas,7.,vec2(p.z+p.x*.53,p.x-p.z*.53)*.43,texel*.48);
    float mixSoil=saturate(soilPatch*.84+.27*noise(st*1.62));
    base=mix(earth.albedo*vec3(.86,.709,.54),mulch.albedo*vec3(.84,1.04,.71),mixSoil)*(.63+.63*f);
    vec2 xy=mix(earth.xy,vec2(mulch.xy.x*.53+mulch.xy.y,mulch.xy.x-mulch.xy.y*.53),mixSoil);
    n=detail(n,xy*1.13,vec3(1.,0.,0.));
    wet=saturate(1.27-earth.rough-.31*soilPatch+.38*noise(p.xz*4.))* .63;
   }else{
    vec3 tri=pow(abs(n),vec3(3.));tri/=max(.001,tri.x+tri.y+tri.z);
    vec3 uvw=p*.71;
    Finish a=surface(atlas,6.,uvw.zy,texel*.71);
    Finish b=surface(atlas,6.,uvw.xz,texel*.71);
    Finish c=surface(atlas,6.,uvw.xy,texel*.71);
    vec3 rock=a.albedo*tri.x+b.albedo*tri.y+c.albedo*tri.z;
    vec3 chip=vec3(0.,a.xy.y,a.xy.x)*tri.x+vec3(b.xy.x,0.,b.xy.y)*tri.y+vec3(c.xy,0.)*tri.z;
    float moss=smoothstep(.48,.84,f+.31*n.y+.072*noise(st*48.))*smoothstep(.35,1.4,abs(p.x));
    base=rock*mix(vec3(.67,.71,.75),vec3(.68,.99,.41),moss)*(.32+m.z*.56);
    wet=.62-.43*moss;
    n=normalize(n+chip*1.12);
   }
   extra+=vec3(.082,.131,.15)*pow(saturate(1.+dot(rd,n)),4.)*wet*.48;
   extra+=key*pow(saturate(dot(reflect(rd,n),sun)),29.)*wet*1.6*lit;
   if(p.y< -18.) extra+=key*.066*pow(1.-abs(noise(st*3.+t*.46)+noise(st*4.-t*.57)-1.),13.);
   if(k==1.&&distance(p.xz,g.feet.xz)<1.16){
    occ*=.53+.47*smoothstep(.15,.69,length(p.xz-g.feet.xz));
    for(float foot=0.;foot<2.;foot++){
     vec4 sole=foot>0.?g.rightSole:g.leftSole;
     vec2 axis=vec2(sin(sole.w),-cos(sole.w));
     vec2 delta=p.xz-sole.xz;
     vec2 shoe=vec2(dot(delta,vec2(-axis.y,axis.x)),dot(delta,axis)-.051);
     shoe/=vec2(.112,.211)+.68*sole.y;
     occ*=1.-.91*exp(-dot(shoe,shoe)*1.11-sole.y*21.);
    }
   }
  }
  if(k==2.){
   float angle=atan(m.y,m.x);
   vec2 bark=vec2(angle*.63662,m.z)+vec2(.036,.029)*fb(p.xy+2.1*p.z);
   Finish wood=surface(atlas,0.,bark,texel*.56);
   Finish cover=surface(atlas,7.,st*.68,texel*.71);
   float moss=smoothstep(.49,.83,f+.3*n.y-.079*p.y+.25*cover.albedo.g+.076*noise(st*48.));
   base=mix(wood.albedo*vec3(.84,.77,.68),cover.albedo*vec3(.51,.72,.25),moss)*(.45+.98*f);
   float crack=fb(vec2(angle*14.,m.z*4.)+wood.xy*.19);
   float bloom=smoothstep(.61,.83,fb(st*4.9)+.12*noise(st*38.))*smoothstep(6.,1.,p.y);
   base=mix(base*(.46+.95*crack),vec3(.21,.263,.11)*(.27+crack),bloom*.59);
   vec3 axis=normalize(vec3(n.z,.001,-n.x));
   n=detail(n,mix(wood.xy*1.38,cover.xy,moss),axis);
   extra=key*lit*pow(saturate(dot(sun,reflect(rd,n))),16.)*(1.-wood.rough)*.22;
   occ*=.58+.42*smoothstep(0.,1.7,p.y);
  }
  if(k==20.||k==22.){
   float speck=fb(m.xy*27.+m.z);
   float vein=smoothstep(.011,.001,abs(m.x));
   base=mix(vec3(.087,.024,.005),vec3(.43,.179,.026),m.z)*(.34+.87*speck+.21*vein);
   extra=base*(k==20.?.34+.48*lit:.08);
  }
  if(k==21.)base=vec3(.026,.019,.014);
  if(k==15.){
   float tuft=fb(p.xy*5.+p.z*.89);
   base=mix(vec3(.009,.018,.016),vec3(.049,.101,.038),tuft)*(.48+f);
   extra=base*(.1+.34*lit)*smoothstep(-.24,.67,n.y);
  }
  if(k==16.){
   float petal=smoothstep(.73,.82,m.y);
   float angle=atan(-m.w,m.x-.128);
   float filaments=pow(saturate(.5+.5*cos(angle*15.+m.y*9.)),7.);
   float throat=smoothstep(.96,1.,m.y)*smoothstep(.07,.03,length(vec2(m.x-.128,m.w)));
   vec3 bell=mix(vec3(.077,.058,.267),vec3(.59,.534,.849),m.z*smoothstep(.77,1.,m.y));
   bell*=.82+.33*filaments+.19*cos(angle*5.);
   base=mix(vec3(.048,.119,.018),mix(bell,vec3(.79,.419,.063),throat),petal);
   extra=base*(.068+.11*lit)*petal;
  }
  if(k==17.){
   float ring=length(vec2(m.x,m.w+.094));
   float ray=atan(m.x,m.w+.094);
   float grain=fb(st*63.);
   float band=sin(ring*145.+grain*2.+cos(ray*5.));
   float crust=smoothstep(.15,.18,m.y);
   float pores=sin(ray*69.+ring*47.);
   base=mix(vec3(.64,.449,.231)*(.67+.15*pores),mix(vec3(.163,.042,.007),vec3(.489,.19,.042),.55+.42*band),crust)*(.57+.67*grain);
   base=mix(base,vec3(.68,.512,.271),smoothstep(.309,.356,ring+.031*grain));
  }
  if(k==3.){
   vec2 blade=m.xy;
   float valley=abs(blade.x-.016*blade.y);
   float midrib=smoothstep(.009,.001,valley);
   float rib=abs(fract((m.y-valley*1.14+valley*valley*2.)*10.)-.5);
   float vein=midrib+.64*smoothstep(.067,.009,rib);
   float spots=noise(blade*21.+m.z*5.);
   float age=saturate(.53*m.z+.69*spots-.29);
   base=mix(vec3(.013,.059,.015),vec3(.112,.184,.033),age)*vec3(.76+.31*m.z,m.w,.8);
   base*=.44+.23*f+.31*vein+.62*m.y;
   extra=base*key*(.42+1.06*pow(saturate(dot(rd,sun)),4.))*lit;
   extra+=.073*vec3(.76,.84,.89)*pow(saturate(dot(reflect(rd,n),normalize(vec3(-.33,.83,-.22)))),32.);
  }
  if(k==18.){
   vec3 w=pow(abs(n),vec3(3.65));w/=max(.001,w.x+w.y+w.z);
   vec2 bed=vec2(p.x,-p.y-.108*p.x+.31*sin(.48*p.x)+.09*sin(1.2*p.x+.34*p.y));
   vec2 side=vec2(p.z,-p.y-.108*p.z+.31*sin(.48*p.z)+.09*sin(1.2*p.z+.34*p.y));
   vec2 front=bed*vec2(.053,.063);
   vec2 edge=side*vec2(.053,.063);
   vec2 ledge=p.xz*.113;
   Finish A=surface(atlas,8.,front,texel*.059);
   Finish B=surface(atlas,8.,edge,texel*.06);
   Finish C=surface(atlas,6.,ledge,texel*.114);
   Finish D=surface(atlas,2.,vec2(p.x+.71*p.z,-p.y+.17*p.x)*.21,texel*.21);

   float lod=max(0.,log2(texel*121.));
   float aoFront=textureLod(atlas,vec3(front,27.),lod-1.).r;
   float aoSide=textureLod(atlas,vec3(edge,27.),lod-1.).r;
   float occlusion=aoFront*w.z+aoSide*w.x+w.y;
   vec3 rock=A.albedo*w.z+B.albedo*w.x+C.albedo*w.y;
   vec3 micro=vec3(A.xy.x,-A.xy.y,0.)*w.z+vec3(0.,-B.xy.y,B.xy.x)*w.x+vec3(C.xy.x,0.,C.xy.y)*w.y;
   vec3 grain=vec3(texture(wind,p*.043).xyz);
   vec3 fleck=vec3(texture(wind,p*.34).xyz);
   float minerals=dot(rock,vec3(.32,.51,.17));
   float rough=A.rough*w.z+B.rough*w.x+C.rough*w.y;
   float cavity=m.z>1.6?clamp(m.x,.06,1.):.58;
   vec2 drainage=vec2(p.x+.51*p.z,-p.y);
   float streak=fb(drainage*vec2(1.44,.074)+grain.xy*.57);
   float runoff=smoothstep(.38,.82,streak+.24*grain.z+.12*f);
   float wet=saturate(.59*runoff+.62*smoothstep(1.,-28.,p.y)+.27*(1.-rough));
   float moss=smoothstep(.57,.84,.45*grain.x+.38*fleck.y+.32*n.y+.12*f+.12*runoff)*smoothstep(-31.,-5.,p.y);
   vec3 shale=mix(vec3(.334,.386,.405),vec3(.569,.409,.289),grain.y*.76);
   float detailRock=.52+2.18*dot(D.albedo,vec3(.34,.53,.13))+.16*fleck.x;
   vec3 stone=shale*(.021+2.19*minerals)*detailRock;
   stone*=mix(.78,1.32,smoothstep(.31,.69,grain.z))*(1.-.68*wet);
   vec3 cover=mix(vec3(.009,.026,.012),vec3(.084,.126,.033),fleck.x)*(.27+1.48*f);
   base=mix(stone,cover,moss);
   n=normalize(n+1.41*micro+.42*vec3(D.xy,0.)+.18*(fleck-.5));
   vec3 bounce=reflect(rd,n);
   float skylight=saturate(.22+.73*n.y+.16*grain.y);
   float depth=smoothstep(-34.,1.,p.y);
   float rim=saturate(dot(n,normalize(vec3(-.78,.48,-.15))));
   float grazing=pow(saturate(1.+dot(rd,n)),4.);
   float shaft=smoothstep(.34,.76,grain.x*.48+.49*grain.z+.24*rim);
   float glow=wet*(.007+.079*grazing)*smoothstep(.24,.84,bounce.y);
   float gloss=pow(saturate(dot(bounce,normalize(vec3(-.46,.73,-.51)))),44.);
   extra=base*vec3(.29,.43,.56)*(.26+.82*skylight);
   extra+=base*key*rim*rim*depth*(.37+1.84*shaft*warm);
   extra+=glow*vec3(.49,.72,.91)+key*wet*gloss*.18*(.31+.69*depth);
   extra+=key*pow(saturate(dot(bounce,sun)),71.)*wet*.72*lit;
   float ripple=noise(st*1.4+t*.26)+noise(st*1.57-t*.42)-1.;
   extra+=vec3(.23,.61,.62)*.073*pow(saturate(1.-abs(ripple)),9.)*smoothstep(-29.,-34.,p.y);
   occ*=(.18+.9*cavity)*pow(saturate(occlusion),1.74);
  }
  if(k==6.||k==19.){
   float t=g.eye.w*waterRate;
   vec2 q=p.xz;
   bool pool=k==6.;
   vec2 drift=pool?vec2(.22,-.82):vec2(-.37,-3.46);
   vec2 a=q+t*drift;
   float boil=pool?m.z:0.;
   float radius=pool?m.w:0.;
   float tide=sin(2.25*radius-4.84*t+1.17*sin(.84*p.z+.51*p.x));
   if(pool){
    float phase=fract(t*.391);
    a=q+t*vec2(.09,-.31)-m.xy*sin(phase*6.283)*.28;
   }
   vec3 current=vec3(texture(wind,vec3(a*.024,t*.026)).xyz)-.5;
   vec3 eddies=vec3(texture(wind,vec3(a*.107+.24*current.xy,-.051*t)).xyz)-.5;
   vec2 wave=q+current.xy*.71+eddies.yz*.19;
   vec2 capillary=vec2(texture(wind,vec3(wave*vec2(.46,.91)+drift*t*.38,t*.09)).xy)-.5;
   vec3 normal=normalize(vec3(.31*capillary.x+.18*eddies.x+.08*current.x,1.,.42*capillary.y+.31*eddies.z+.12*current.z));
   if(pool){
    vec2 outflow=m.xy*(tide*.29+.26*boil);
    normal=normalize(normal+vec3(outflow.x,0.,outflow.y)+boil*(capillary.xyx+eddies));
   }
   vec3 refl=reflect(rd,normal);
   float fres=.036+.964*pow(saturate(1.+dot(normal,rd)),5.);
   vec2 at=(q+vec2(26.,56.))/64.;

   float bed=texture(heights,at).r;
   float shallow=smoothstep(4.,0.,p.y-bed);
   vec3 tint=vec3(.001,.029,.032);
   vec3 skyTone=mix(vec3(.25,.57,.77),vec3(.93,.62,.35),warm);
   vec3 mirror=skyTone;
   float white=0.;
   if(pool){
    // Probe a broken reflection ray against the actual overhanging banks.
    float wall=0.,foamLight=0.;
    for(float j=1.;j<=15.;j++){
     vec3 hit=p+refl*(.13*j*j+.28*j);
     float h=texture(heights,(hit.xz+vec2(26.,56.))/64.).r;
     foamLight=max(foamLight,float(texture(source,space(hit)).r)*(1.-wall));
     wall=max(wall,smoothstep(-.7,.13,h-hit.y));if(wall==1.)break;
    }
    mirror=mix(skyTone,vec3(.022,.039,.034),wall);
    mirror=mix(mirror,vec3(.55,.76,.87),foamLight);
    vec2 moving=q+2.18*current.xy+.94*eddies.xy;
    vec3 plume=vec3(texture(source,space(vec3(moving.x,-31.,moving.y))).rgb);
    vec3 wash=vec3(texture(source,space(vec3(moving.x,-30.,moving.y-3.24))).rgb);
    float churn=saturate(.57*plume.x+.69*plume.y+plume.z*.43+wash.z*.39+wash.y*.25+boil);
    float phase=fract(.44*t);
    vec2 curl=vec2(current.y,-current.x);
    vec2 flow=m.xy*5.41+curl*3.17+vec2(-.39,1.41);
    vec2 baseUV=q+.49*eddies.xy+current.xy*1.3;
    vec3 frothy=mix(vec3(texture(wind,vec3((baseUV-flow*phase)*.153,t*.024)).xyz),
      vec3(texture(wind,vec3((baseUV-flow*fract(phase+.5))*.153,t*.024)).xyz),
      abs(phase*2.-1.))-.5;
    float bank=0.;
    for(float j=0.;j<6.;j++){
     float ang=j*1.047;
     float h=texture(heights,at+vec2(sin(ang),cos(ang))*(.011+.005*current.y)).r;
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
    tint=mix(vec3(.001,.016,.026),vec3(.004,.135,.129),depth);
    tint+=vec3(.012,.079,.091)*(1.-wall)*(.74+.48*current.x);
    tint=tint*(1.-.66*bank)+.071*churn;
    extra=mix(tint,mirror,.052+fres*.81);
    extra=mix(extra,vec3(.48,.71,.76)*(.41+.94*froth),saturate(white));
   }else{
    float creek=smoothstep(-9.,-10.,p.y);
    float brink=max(smoothstep(.28,.0,m.y),creek);
    float foam=fb(a*1.28+eddies.xy*.48+current.xy*1.5);
    float rapids=smoothstep(.57,.83,foam+.31*eddies.z+.12*brink);
    vec3 rock=mix(vec3(.009,.029,.021),vec3(.127,.24,.256),smoothstep(.055,.46,refl.y+.42*current.x));
    extra=rock*(.67+.51*brink)+key*warm*pow(saturate(dot(refl,sun)),148.)*.9;
    extra=mix(extra,vec3(.51,.692,.725),saturate(rapids*(.39+.61*brink)+.29*brink*foam+.18*creek));
   }
   extra+=key*pow(saturate(dot(refl,sun)),388.)*2.13;
   base=vec3(0.);
  }
  if(k==7.)extra=vec3(2.3,1.11,.32)*(.44+.56*m.z)*smoothstep(.61,.12,length(m.xy-.5));
  if(k==9.||k==10.){
   // Scratches are authored in plate space, never in screen/world space.
   vec2 a=m.xy*2.56;
   Finish plate=surface(atlas,3.,a,texel*3.5);
   float patina=fb(a*6.7+1.14*plate.albedo.r);
   float oxide=fb(a*32.);
   float pits=smoothstep(.779,.908,noise(a*82.+patina*2.9))*(1.-smoothstep(.001,.006,texel));
   float temper=dot(plate.albedo,vec3(.4,.43,.17));
   float micro=mix(noise(a*147.),.5,smoothstep(.00075,.0031,texel));
   float scuff=smoothstep(.49,.77,.51*patina+.31*oxide+.29*micro);
   float edge=saturate(m.z*1.34+.37*m.w);
   float wear=smoothstep(.65,1.03,edge*.56+oxide*.46+micro*.16);
   float rust=smoothstep(.6,.76,.49*patina+.38*oxide+.21*micro+.19*m.w+.065*(1.-edge))*(1.-wear);
   vec2 g=a*vec2(8.,12.);
   vec2 scar=vec2(0.);
   for(float l=0.;l<4.;l++){
    vec2 h=g*vec2(.54,3.7);
    vec2 cell=floor(h);vec2 q=fract(h)-.5;
    float k0=hash(cell+float(l)*4.);
    float d=q.y+(k0-.5)*q.x*.48+.044*(noise(a*74.)-.5);
    float line=1.-smoothstep(.009,.086+min(.13,texel*17.),abs(d));
    float cut=line*smoothstep(.49,.11,abs(q.x))*smoothstep(.707,.92,k0)*(.59+.47*micro);
    scar.x=max(scar.x,cut);scar.y+=sign(d)*cut;
    g=vec2(dot(g,vec2(.763,-.716)),dot(g,vec2(.716,.763)))+8.09;
   }
   float scratches=scar.x*(1.-smoothstep(.003,.011,texel));
   // A paired blade scrape with chipped edges across the right shoulder and brow.
   float gouge=0.,lip=0.;
   if(m.x>1.1&&k==9.){
    bool brow=m.x>1.96;
    vec2 q=m.xy-(brow?vec2(2.04,1.62)+vec2(.006,1.794):vec2(1.02,.81)+vec2(.389,1.489));
    vec2 blade=brow?vec2(.79,-.61):vec2(.94,.34);
    float along=dot(q,blade);
    float across=dot(q,vec2(-blade.y,blade.x))+.004*sin(19.*along)+.0013*(micro-.5);
    float depth=(1.-smoothstep(.028,brow?.064:.105,abs(along)))*(.73+.27*micro);
    float d=min(abs(across),.0013+abs(across-.009+.041*along));
    gouge=depth*(1.-smoothstep(.001,.004,d));
    lip=depth*(1.-smoothstep(.0003,.0018,abs(d-.004)));
   }
   float rough=clamp(.085+.32*plate.rough+.25*rust+.125*scuff+.21*m.w+.16*pits-.16*wear-.095*temper,.06,.73);
   n=detail(n,plate.xy*.088+vec2(.021,-.026)*scar.y+.018*(micro-.5)+.065*pits+vec2(.031,-.021)*(oxide-.5),vec3(.8,.07,.6));
   vec3 r=reflect(rd,n);

   vec2 sphereUV=vec2(.5+atan(r.x,r.z)*.1591549,.5-asin(clamp(r.y,-1.,1.))*.31831);
   vec3 env=vec3(textureLod(pano,sphereUV,.48+rough*7.6).rgb);
   env=mix(env,vec3(dot(env,vec3(.3,.58,.12))),.71);env=env/(env+1.64)*mix(vec3(.58,.8,1.03),vec3(2.15,1.31,.7),warm);
   env+=key*(7.*pow(saturate(dot(sun,r)),122.)+1.36*pow(saturate(dot(r,normalize(vec3(1.,.63,.44)))),41.));
   vec3 metal=k==10.?vec3(.99,.53,.16):vec3(.33,.392,.438);
   vec3 polished=mix(vec3(.78,.91,1.),vec3(1.,.67,.251),float(k==10.));
   vec3 oxidation=(k==10.?vec3(.029,.129,.103):vec3(.162,.061,.021));
   float horizon=smoothstep(-.13,.24,r.y);
   env*=.62+.62*horizon;
   env+=mix(vec3(.074,.114,.17),key*.19,warm)*smoothstep(.64,.938,r.y);
   metal=mix(metal,polished,.7*wear);
   metal=mix(metal,oxidation,rust*.84);
   float shade=(1.-.72*pits)*(1.-.32*m.w)*(1.-.36*scuff);
   extra=metal*(env*(1.01-rough)*(.78+.76*temper)+.14*pow(saturate(1.-abs(dot(n,rd))),4.))*shade;
   extra*=1.-.78*gouge;
   extra+=polished*(.52*lip+.061*scratches+.057*wear)*(.4+.6*occ);
   base=metal*.14+oxidation*rust*.42;
   float rim=pow(saturate(1.+dot(n,rd)),3.1);
   extra+=vec3(.26,.4,.6)*rim*saturate(.34+n.y)*(.87-.64*warm);
   extra+=metal*(1.-rough)*vec3(1.,.77,.44)*pow(saturate(dot(r,normalize(vec3(-.45,.26,-1.)))),63.)*2.8;
  }
  if(k==11.||k==13.){
   Finish wool=surface(atlas,4.,m.xy*vec2(4.,5.),texel*4.);
   n=detail(n,.69*wool.xy,vec3(.99,.01,.1));
   base=vec3(.391,.014,.023)*(.23+1.57*wool.albedo.g)*(.65+.37*wool.rough);
   if(k==13.){
    float u=min(m.x,1.-m.x);
    float soil=smoothstep(.69,.99,m.y+.21*(fb(m.xy*19.)-.4));
    base=mix(base,vec3(.091,.044,.028),soil*.91);
    base*=.74+.38*fb(m.xy*48.);
    if(abs(u-.034)<.004&&fract(m.y*117.)<.68)base=vec3(.64,.32,.09);
    if(abs(u-.043)<.005||abs(m.y-.967)<.006||abs(u-.02)<.003)base=vec3(.84,.41,.094);
    vec2 sig=(m.xy-vec2(.5,.38))*vec2(1.,1.32);
    float r=length(sig);float a=atan(sig.x,sig.y);
    if(abs(r-.154-.016*cos(16.*a))<.003||abs(r-.165-.016*cos(16.*a))<.002||abs(u-.072-.008*sin(m.y*147.))<.002)base=vec3(.76,.325,.047);
    if(abs(r-.122)<.004||r<.044||abs(r-.071)<.003||r<.198&&r>.08&&abs(sin(a*8.))<.11*(.198-r)*10.)base=vec3(.93,.524,.132);
   }
   float nap=pow(saturate(1.-abs(dot(n,rd))),3.);
   extra=(base*.38+vec3(.039,.023,.016))*nap*(.42+.84*wool.rough);
   base*=.68+.66*fb(m.xy*38.);
   if(k==13.){
    float u=min(m.x,1.-m.x);
    float chain=abs(u-.057-.0075*sin(m.y*133.));
    float stitch=smoothstep(.0037,.0005,chain)*(.61+.39*sin(m.y*677.));
    extra+=vec3(.39,.187,.045)*stitch;
   }
  }
  if(k==12.){
   vec3 r=reflect(rd,n);
   float rim=pow(saturate(1.+dot(n,rd)),3.);
   if(m.z<1.5){
    // Alternating rows of tilted, interlinked rings. Fade to the coarser
    // response of the whole weave when individual links are below a pixel.
    vec2 mail=m.xy*vec2(95.,137.);
    float link=smoothstep(.008,.001,texel);
    float shine=0.,occlude=0.;
    for(float j=0.;j<2.;j++){
     vec2 w=mail+float(j)*vec2(.5,.5);
     vec2 d=fract(w)-.5;d.y+=(j==1.?.27:-.27)*d.x;
     float dst=length(d*vec2(1.16,1.))-.356;
     float wire=smoothstep(.109,.035,abs(dst));
     shine=mix(shine,(.028+.34*pow(saturate(.5+d.y-d.x*.54),3.))*(1.-7.*abs(dst)),wire);
     occlude=max(occlude,wire);
    }
    base=vec3(.017,.013,.011)+vec3(.072,.081,.092)*mix(.57,occlude,link);
    extra=vec3(.57,.71,.88)*mix(.023,shine,link)*(.46+.65*saturate(.56+n.y));
   }else if(m.z<4.5||m.z>6.5){
    Finish hide=surface(atlas,5.,m.xy*2.62,texel*2.62);
    float pores=fb(m.xy*107.);
    float crease=fb(m.xy*vec2(19.,89.)+pores*.48);
    float polish=smoothstep(.44,.77,pores*.43+.57*crease);
    float dust=smoothstep(.07,.013,m.w+.018*(pores-.5));
    n=detail(n,hide.xy*1.31+.047*(pores-.5),vec3(.24,.09,1.));
    vec3 stain=m.z<2.5?vec3(.024,.014,.011):(m.z<3.5?vec3(.43,.194,.066):vec3(.137,.043,.018));
    if(m.z>6.5)stain=vec3(.073,.023,.012);
    float lay=m.z<3.5?.76+.23*cos(1220.*m.w):.72+.49*crease;
    base=stain*lay*(.49+3.43*hide.albedo.r)*(.79+.63*polish);
    if(m.z>2.5&&m.z<3.5){
     float wax=smoothstep(.25,.34,abs(fract(121.*m.x)-.5));
     base*=.42+.58*wax;
    }
    float spatter=smoothstep(.52,.81,noise(m.xy*99.)+.21*pores)*smoothstep(.159,.014,m.w);
    base=mix(base,vec3(.089,.054,.021)*(.44+.75*pores),saturate(dust*.42+spatter*.71));
    extra=base*.29+vec3(.194,.156,.127)*(.3+polish)*rim;
    extra+=key*(.83-.59*hide.rough)*pow(saturate(dot(reflect(rd,n),normalize(vec3(.3,.92,.25)))),19.)*.34;
   }else if(m.z<5.5){
    // Garnet enamel beneath the brass bezels.
    base=vec3(.19,.002,.007);
    float flash=pow(saturate(dot(r,normalize(vec3(.62,.81,.21)))),64.);
    extra=vec3(.65,.012,.009)*(.04+.69*pow(saturate(-n.y+.12),3.)) + 2.*flash+rim*.17;
   }else{
    base=vec3(.005,.003,.002);
    extra=vec3(rim*.022);
   }
  }
  if(k==14.){
   // Dual longitudinal highlights around the moving fibre, independent of
   // the orientation of the underlying ribbon.
   float radial=sqrt(saturate(1.-m.w*m.w));
   vec3 fibre=vec3(cos(m.z)*radial,m.w,sin(m.z)*radial);
   float hue=fract(m.x*.618);
   vec3 brown=mix(vec3(.041,.012,.006),vec3(.158,.054,.017),hue);
   float shaft=dot(fibre,normalize(sun-rd));
   float top=dot(fibre,normalize(vec3(.38,.92,.25)-rd));
   float core=exp(-79.*(top+.19)*(top+.19));
   float secondary=exp(-56.*(shaft-.116)*(shaft-.116));
   float glint=pow(saturate(1.-abs(dot(n,rd))),3.);
   base=brown*(.62+.36*m.y);
   extra=(brown*1.08*secondary+vec3(.091,.064,.044)*core)*(.33+.64*hue)*(.47+.53*lit);
   extra+=key*glint*(.057+.19*warm)*(.38+.62*lit)*hue;
  }
  vec3 amb=mix(vec3(.143,.246,.377),vec3(.154,.15,.19),warm)*(.57+.56*n.y);
  float wrap=saturate(.14+.86*dot(n,sun));
  color=(base*(amb+key*lit*wrap*(1.22+warm*1.87))+extra)*occ;
 }
#ifndef DRY
 // Reconstruct optical thickness, surface slope, shading and transmission
 // from the overlapping parcels in front of the nearest opaque surface.
 vec4 fine=vec4(READ(fluid,id));
 vec4 flux=fine;
 if(t>=17.){
  vec2 d=vec2(.0037,.0078);
  vec2 cross=vec2(-d.x,d.y);
  vec2 h=vec2(d.x*.65,0.),v=vec2(0.,d.y*.51);
  vec4 halo=visibleWater(fluid,uv+d,dist)+visibleWater(fluid,uv-d,dist)
     +visibleWater(fluid,uv+cross,dist)+visibleWater(fluid,uv-cross,dist);
  vec4 mid=visibleWater(fluid,uv+v,dist)+visibleWater(fluid,uv-v,dist)
     +visibleWater(fluid,uv+h,dist)+visibleWater(fluid,uv-h,dist);
  flux=mix(fine,fine*.21+mid*.092+halo*.1055,smoothstep(17.,19.,t));
 }
 if(flux.x>.002){
  float depth=min(dist,flux.y/flux.x);
  float foam=saturate(flux.z/flux.x);
  float bright=flux.w/flux.x;
  vec3 point=eye+depth*rd;
  vec4 nearFlux;
  nearFlux.x=READ(fluid,vec2(max(0.,id.x-1.),id.y)).x;
  nearFlux.y=READ(fluid,vec2(min(res.x-1.,id.x+1.),id.y)).x;
  nearFlux.z=READ(fluid,vec2(id.x,max(0.,id.y-1.))).x;
  nearFlux.w=READ(fluid,vec2(id.x,min(res.y-1.,id.y+1.))).x;
  vec2 slope=(nearFlux.xz-nearFlux.yw)/(.44+flux.x);
  // Carry the structure of the breakers downstream in flight-time
  // coordinates. Foam at a strike instead follows a rising, rolling eddy.
  float clock=t*waterRate;
  vec3 cloud=vec3(texture(source,space(point)).xyz);
  float impact=smoothstep(.14,.89,cloud.y+.44*cloud.z);
  float height=sqrt(max(.0,1.6-point.y)*.204);
  vec3 path=vec3(point.x*.061,(height-clock)*.23,point.z*.045);
  vec3 wake=vec3(texture(wind,path).xyz)-.5;
  vec3 roll=vec3(texture(wind,point*.052+vec3(.019,-.127,-.08)*clock).xyz)-.5;
  wake=mix(wake,roll,impact);
  vec3 along=vec3(point.x*.17,(height-clock)*.89,point.z*.065);
  vec3 tumble=point*.145+vec3(.11,-.52,-.24)*clock;
  vec3 billow=vec3(texture(wind,along+wake*.23).xyz)-.5;
  if(impact>0.)billow=mix(billow,vec3(texture(wind,tumble+wake*.23).xyz)-.5,impact);
  vec3 curl=vec3(texture(wind,along*3.51+wake*.72+billow*.26).xyz)-.5;
  vec3 froth=vec3(texture(wind,along*8.7+curl*.42+billow*.92).xyz)-.5;
  if(impact>0.){
   curl=mix(curl,vec3(texture(wind,tumble*3.51+wake*.72+billow*.26).xyz)-.5,impact);
   froth=mix(froth,vec3(texture(wind,tumble*8.7+curl*.42+billow*.92).xyz)-.5,impact);
  }
  float detail=.43*wake.y+.74*billow.x+.52*curl.z+.26*froth.y;
  float mass=flux.x*clamp(1.+detail*.99,.31,1.88);
  // Reconstruct thin aerated spray from neighbourhood density. One
  // isolated parcel has almost no opacity, dense columns block the sky.
  float alpha=1.-exp(-mass*(.14+1.18*smoothstep(.12,1.13,mass)));
  vec3 normal=normalize(vec3(slope*.72+billow.xy*.96+curl.xy*.87+froth.xy*.61,1.));
  float scatterLight=dot(normal,normalize(vec3(-.54,-.77,.39)));
  float shadow=exp(-.098*mass-.52*cloud.x-.51*cloud.y);
  float occlusion=.39+.62*shadow;
  float high=smoothstep(-29.,3.,point.y);
  vec3 clear=vec3(.007,.062,.071)+vec3(.042,.135,.153)*(.5+.5*scatterLight);
  bright+=.51*wake.x+.28*billow.y+.17*billow.z+.64*detail;
  vec3 bubbles=mix(vec3(.194,.321,.421),vec3(.51,.69,.782),high);
  vec3 flow=mix(clear,bubbles,saturate(.036+.91*foam+.56*(bright-.78)+.27*detail));
  flow*=occlusion*(.37+.68*bright+.43*scatterLight);
  flow+=key*warm*high*high*(.016+.16*shadow)*(.16+.83*foam);
  flow+=vec3(.51,.77,.91)*.37*pow(saturate(scatterLight),11.);
  color=mix(color,flow,alpha);
  dist=mix(dist,depth,alpha);
  p=eye+rd*dist;
 }
#endif
 // Reconstruct the shafts independently from the material. A
 // depth mismatch must never brighten an opaque foreground silhouette.
 float lim=min(78.,dist);
 vec3 atmosphere=resolveAir(airLayer,uv,res,dist,eye,rd,t,sm,g,jitter);
 float air=atmosphere.x,scatter=atmosphere.y,spray=atmosphere.z;
 float forward=pow(saturate(dot(rd,sun)),5.);
#ifndef DRY
 if(rd.y<0. && t>19.)haze=mix(haze,vec3(.041,.104,.179),smoothstep(0.,.59,-rd.y)*.81);
#endif
 float fog=1.-exp(-air*lim/20.*mix(.041,.007,warm));
#ifndef DRY
 if(p.y<0.&&t>20.)fog=mix(fog,.34,smoothstep(.0,-31.,p.y)*.39);
#endif
 if(k!=0.)fog=mix(fog,.87,smoothstep(56.,112.,dist)*.84);
 color=mix(color,haze*.49,fog*(k==0.?.24:(k==18.?.78:k==21.?.15:1.)));
 color+=key*(.19+1.3*forward)*mix(1.,.42,smoothstep(0.,16.,-p.y))*scatter*lim/20.*mix(.021,.005,warm);
 color=mix(color,mix(vec3(.32,.51,.63),vec3(.79,.714,.62),warm),1.-exp(-spray*lim*.0086));

 // Half-resolution spray only exists inside the gorge. Check the
 // full-resolution ray against its bounds before upsampling any mist.
 vec3 nearFog=(vec3(-22.,-36.,-54.)-eye)/rd,farFog=(vec3(34.,2.,-18.)-eye)/rd;
 vec3 entry=min(nearFog,farFog),exit=max(nearFog,farFog);
 if(min(dist,min(exit.x,min(exit.y,exit.z)))>max(0.,max(entry.x,max(entry.y,entry.z)))){
  vec4 foggy=vec4(texture(fogLayer,uv));
  color=color*foggy.w+foggy.rgb;
 }
#ifndef DRY
 // Backlit pockets of drifting vapour between the camera and the falls.
 if(t>=20. && t<27. && dist>12.){
   vec3 nearHaze=eye+rd*min(dist*.65,28.);
   float lightZone=smoothstep(-.68,.75,sin(nearHaze.x*.39+nearHaze.y*.19+nearHaze.z*.18));
   float drift=float(texture(wind,nearHaze*.025+vec3(t*.021,t*-.008,0.)).x);
   float opacity=smoothstep(.0,-14.,nearHaze.y)*smoothstep(12.,49.,dist);
   color=mix(color,vec3(.201,.319,.408)+.36*key*lightZone,opacity*(.026+.22*drift*drift));
 }
#endif
 frag=(vec4(vec3(color),float(min(dist,300.))));
}
