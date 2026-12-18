"""Generate explicit Sculta loft profiles. Coordinates in metres, facing +Y."""
import math as m, random, subprocess, os,json,shlex
from pathlib import Path
from math import sin,cos,tau
random.seed(428)
lines=[]
def num(n):return str(round(n,6))
def vec(*a):return '('+','.join(map(num,a))+')'
def part(name,expr):
 lines.append(name+' = '+expr+' | smooth(48) | pivot("origin")')
def loft(name,rows,n=40,flute=0,facets=12):
 rings=[]
 for z,w,d,*offset in rows:
  x,y=offset or (0,0)
  def pt(t):
   f=1+flute*cos(t*facets)
   return vec(x+w*cos(t)*f,y+d*sin(t)*f)
  rings.append('('+num(z)+',['+','.join(pt(tau*i/n) for i in range(n))+'])')
 part(name,'loft(['+',\n'.join(rings)+'],exact=true)')
def ball(name,x,y,z,a,b,c):
 part(name,'sphere(1,segs=32,rings=18) | scale'+vec(a,b,c)+' | move'+vec(x,y,z))
def cord(name,pts,r):part(name,'tube(['+','.join(vec(*p) for p in pts)+'],r='+num(r)+')')
def save(name):
 path='Art/'+name+'.sculta'
 Path(path).write_text('\n'.join(lines)+'\n')
 lines.clear()
 subprocess.run(shlex.split(os.environ.get('SCULTA','npx --yes sculta-3d@0.4.7'))+['eval',path,'--scene','--strict','--out','Assets/'+name+'.glb'],check=True)
# Sallet, bevor and brass-edged, fluted field harness
loft('skull',[(1.57,.085,.10),(1.72,.115,.137),(1.78,.11,.12),(1.84,.04,.05)])
# Raised visor, swept cheek plates and a pair of chased feather fans
loft('helm',[(1.685,.13,.154,0,-.028),(1.719,.138,.179,0,-.018),(1.727,.14,.186,0,-.019),(1.733,.136,.177,0,-.015),(1.76,.131,.149),(1.793,.121,.137),(1.825,.104,.121),(1.85,.073,.095),(1.864,.042,.067),(1.871,.012,.027)],112,.006)
loft('goldbrow',[(1.713,.139,.183,0,-.016),(1.719,.143,.187,0,-.016),(1.724,.144,.19,0,-.016),(1.729,.139,.186,0,-.016)],96)
loft('mask',[(1.534,.061,.061,0,.06),(1.55,.082,.086,0,.059),(1.603,.113,.132,0,.044),(1.657,.129,.179,0,.032),(1.671,.132,.184,0,.029),(1.685,.135,.174,0,.018),(1.69,.135,.166,0,.013)],96,.009)
loft('goldbeak',[(1.662,.132,.184,0,.029),(1.666,.134,.187,0,.029),(1.67,.133,.185,0,.029)],96,.009)
cord('goldkeel',[(0,.123,1.535),(0,.177,1.604),(0,.218,1.667),(0,.169,1.73),(0,.129,1.818),(0,.084,1.859),(0,.033,1.877),(0,-.066,1.866),(0,-.161,1.754)],.006)
for s in [-1,1]:
 k='L' if s<0 else 'R'
 for j in range(7):
  height=.264-j*.026
  def feather(u):
   return (s*(.13+.039*u+.012*sin(u*3)+j*.003),-.007-.014*j-(.19+j*.012)*u**1.62,1.671+height*u)
  rows=[]
  for l in range(16):
   u=l/15
   x,y,z=feather(u)
   rows.append((z,.0011+.009*sin(u*3.14159)**.59,.002+.036*sin(u*3.14159)**.6,x,y))
  loft('goldwing'+k+str(j),rows,16,.07,4)
  cord('helmquill'+k+str(j),[(feather(l/13)[0]+s*.009,feather(l/13)[1],feather(l/13)[2]) for l in range(2,13)],.002)
  for g in range(4):
   u=.43+g*.1
   x,y,z=feather(u)
   cord('helmbarb'+k+str(j)+'n'+str(g),[(x+.009*s,y,z),(x+.012*s,y-.045,z+.012)],.0011)
 for j,(r,dx,tag) in enumerate([(.047,.141,'gold'),(.039,.148,'helm'),(.031,.153,'gold'),(.022,.16,'ruby')]):
  ball(tag+'pin'+k+str(j),dx*s,-.009,1.69,.009,r,r)
 for j in range(12):
  a=tau*j/12
  ball('goldpinseed'+k+str(j),.156*s,-.009+.035*sin(a),1.69+.035*cos(a),.004,.004,.004)
 for j in range(8):
  a=.256+j*.127
  cord('slit'+k+str(j),[(s*.113*sin(a),.134*cos(a)+.045,1.605+j*.002),(s*.131*sin(a),.181*cos(a)+.033,1.653)],.0034)
 for j in range(3):
  a=.4+j*.53
  cord('goldwflute'+k+str(j),[(s*w*sin(a),y+d*cos(a),z) for z,w,d,y in [(1.73,.14,.185,-.019),(1.76,.133,.151,0),(1.793,.123,.139,0),(1.825,.106,.123,0),(1.85,.074,.097,0),(1.864,.044,.069,0),(1.872,.013,.029,0)]],.0023)
# Recessed sight band and rolled upper and lower lips follow the visor curve.
for j,(z,w,d,y,r,material) in enumerate([(1.699,.134,.174,.008,.012,'slit'),(1.688,.136,.17,.016,.003,'helm'),(1.709,.138,.179,.001,.002,'goldw')]):
 cord(material+'sight',[(w*sin(t/20),d*cos(t/20)+y,z+.004*cos(t/12)) for t in range(-25,26)],r)
for j in range(15):
 a=(j-7)*.193
 ball('goldbrowstud'+str(j),.139*sin(a),.184*cos(a)-.014,1.72,.0036,.0042,.0038)
loft('mailneck',[(1.38,.11,.105),(1.66,.093,.093)])
loft('cuirass',[(1.102,.165,.131),(1.122,.168,.134),(1.18,.194,.146),(1.30,.244,.193),(1.36,.236,.186),(1.45,.188,.132),(1.5,.123,.108)],96,.024,20)
# Short floating waist lames clear the hips even at full stride.
loft('mailwaist',[(.819,.184,.12),(.986,.176,.135),(1.137,.156,.116)])
for j in range(2):
 z=1.065-j*.056
 w=.186+.013*j
 loft('fauld'+str(j),[(z-.049,w+.015,.16+.009*j),(z-.04,w+.016,.166+.009*j),(z,w,.143+.009*j)],64,.016)
 loft('goldrim'+str(j),[(z-.05,w+.016,.161+.009*j),(z-.045,w+.018,.166+.009*j)],64,.016)
# Rolled breastplate border, chevrons and chased brass belt hardware.
for side in (-1,1):
 for j in range(3):
  cord('goldchevron'+str(side+1)+'n'+str(j),[(side*.006,.189,1.286-j*.022),(side*.049,.19,1.311-j*.021),(side*.102,.175,1.343-j*.021),(side*.156,.141,1.368-j*.021)],.0026)
cord('goldstudbuckle',[(-.038,.17,.998),(-.038,.17,1.036),(.038,.17,1.036),(.038,.17,.998),(-.024,.17,.998)],.005)
loft('leatherbelt',[(.98,.205,.167),(1.05,.196,.156)])
for j in range(15):
 a=j*tau/15
 ball('goldstud'+str(j),.201*sin(a),.163*cos(a),1.015,.009,.009,.009)
# Folded wool mantle. The deep rear hem encloses the cape seam.
for j in range(5):
 rings=[]
 for i in range(11):
  u=i/10
  z=1.35+j*.035+u*.083
  def fold(a):
   wave=.012*sin(a*3+u*1.4-j*.49)+.004*cos(a*9+j)+.003*sin(a*17+u*2)
   bulge=.035*sin(u*m.pi)**.66
   w=.195-j*.018+bulge
   front=.147-j*.014+bulge
   back=.192+(.043 if j in (2,3) else 0)+bulge
   d=front if sin(a)>0 else back
   return vec(cos(a)*(w+wave),sin(a)*(d+wave))
  rings.append('('+num(z)+',['+','.join(fold(tau*l/96) for l in range(96))+'])')
 part('redcowl'+str(j),'loft(['+','.join(rings)+'],exact=true)')
for s in [-1,1]:
 k='L' if s<0 else 'R'
 cord('goldvine'+k,[(s*.024,.15,1.14),(s*.07,.185,1.31),(s*.174,.119,1.39)],.006)
 ball('goldclasp'+k,s*.162,.139,1.417,.039,.019,.039)
 ball('ruby'+k,s*.162,.156,1.417,.025,.011,.025)
 # Padded arming doublet and flexible gussets bridge the articulated seams.
 # Continuously taper from the trapezius to the rear armhole under the steel.
 loft('mailshoulder'+k,[(z,w,d,s*c,y) for z,w,d,c,y in [
  (1.21,.027,.054,.206,.004),(1.244,.049,.071,.213,0),
  (1.283,.064,.095,.218,0),(1.35,.078,.114,.222,-.004),
  (1.408,.08,.108,.213,-.006),(1.438,.071,.087,.193,-.009),
  (1.463,.054,.071,.168,-.014),(1.478,.038,.058,.138,-.014)]],56,.016,14)
 # Cloth yoke bridges the shoulder seam, with a diagonal fold over the clavicle.
 for j in range(3):
  rings=[]
  for l in range(13):
   u=l/12
   z=1.376+.019*j+.087*u
   def drape(a):
    reach=.084+.033*sin(m.pi*u)-.012*j
    x=.189-.055*u-.01*j+reach*cos(a)
    d=(.115+.026*sin(m.pi*u)-.006*j)*(1+.037*sin(5*a+u*4+j))
    return vec(s*x,d*sin(a)-.01)
   ring=[drape(tau*l/64) for l in range(64)]
   if s<0:ring.reverse()
   rings.append('('+num(z)+',['+','.join(ring)+'])')
  part('redcowlbridge'+k+str(j),'loft(['+','.join(rings)+'],exact=true)')
 x=s*.286
 loft('arm'+k+'mailpad',[(1.113,.064,.067,x,0),(1.307,.091,.109,x,0),(1.425,.108,.145,x,0),(1.497,.086,.099,x,0)],36)
 ball('wrist'+k+'strapjoint',x,0,1.018,.078,.074,.116)
 ball('arm'+k+'mail',x,0,1.235,.093,.101,.226)
 # Sliding articulated lames under one large fluted spaulder
 for j in range(3):
  z=1.232+j*.051
  t=.106+j*.015
  loft('arm'+k+'shell'+str(j),[(z,t,t*1.18,x,0),(z+.013,t*1.035,t*1.20,x,0),(z+.033,t*.97,t*1.14,x,0),(z+.043,t*.93,t*1.09,x,0)],72,.017,12)
  loft('arm'+k+'gold'+str(j),[(z-.002,t*1.014,t*1.19,x,0),(z+.006,t*1.035,t*1.21,x,0)],72,.017,12)
  for h in range(9):
   a=(h-4)*.36
   ball('arm'+k+'goldboss'+str(j)+'p'+str(h),x+s*t*1.026*cos(a),t*1.2*sin(a),z+.014,.004,.004,.004)
 rows=[(1.385,.151,.176),(1.398,.16,.188),(1.43,.159,.187),(1.463,.151,.18),(1.49,.137,.168),(1.525,.109,.142),(1.548,.077,.099),(1.562,.044,.062),(1.569,.014,.032)]
 loft('arm'+k+'mantle',[(z,w,d,x,0) for z,w,d in rows],112,.022,16)
 for j in range(3):
  z=1.387+j*.009
  w=[.155,.161,.164][j]
  loft('arm'+k+'goldrail'+str(j),[(z,w,w*1.18,x,0),(z+.004,w+.001,w*1.18+.001,x,0)],96,.018,16)
 for j in range(9):
  a=(j-4)*m.pi/8
  cord('arm'+k+'goldrib'+str(j),[(x+s*w*1.024*cos(a),1.024*d*sin(a),z) for z,w,d in rows[1:]],.0027)
 # Enamel solar badges, rays and granulation
 for j,(r,dx,tag) in enumerate([(.064,.152,'gold'),(.056,.161,'black'),(.037,.169,'gold'),(.024,.177,'ruby')]):
  ball('arm'+k+tag+'sun'+str(j),x+s*dx,0,1.458,.013,r,r)
 for j in range(16):
  a=tau*j/16
  cord('arm'+k+'goldray'+str(j),[(x+s*.175,.03*sin(a),1.458+.03*cos(a)),(x+s*.17,.054*sin(a+.14),1.458+.054*cos(a+.14))],.002)
  ball('arm'+k+'goldpearl'+str(j),x+s*.163,.06*sin(a),1.458+.06*cos(a),.003,.003,.003)
 for j in range(2):
  z=1.151+.042*j
  loft('arm'+k+'strap'+str(j),[(z,.094,.102,x,0),(z+.022,.099,.105,x,0)],40)
  ball('arm'+k+'goldbuckle'+str(j),x+s*.098,0,z+.014,.007,.023,.012)
 ball('wrist'+k+'elbow',x,0,1.084,.093,.087,.069)
 loft('wrist'+k+'bracer',[(.786,.068,.066,x,0),(.93,.08,.083,x,0),(1.008,.084,.082,x,0)],48,.045)
 for j in range(2):
  z=.949+.047*j
  loft('wrist'+k+'goldrail'+str(j),[(z,.086,.085,x,0),(z+.006,.087,.086,x,0)],48,.031)
 for j in range(4):
  z=.786+j*.026
  loft('wrist'+k+'goldring'+str(j),[(z,.076,.071,x,0),(z+.01,.077,.074,x,0)])
 ball('wrist'+k+'mail',x,.012,.725,.06,.073,.085)
 for j in range(4):
  ball('wrist'+k+'finger'+str(j),x+s*.036,.059-.034*j,.69,.031,.019,.047)
 # Chased couter, knuckle scales and a hinged thumb.
 for j,(dx,r,tag) in enumerate([(.081,.069,'guard'),(.093,.055,'goldedge'),(.098,.049,'boss'),(.106,.019,'goldstud')]):
  ball('wrist'+k+tag+str(j),x+s*dx,0,1.083,.016,r,.94*r)
 for j in range(8):
  a=tau*j/8
  cord('wrist'+k+'goldpetal'+str(j),[(x+s*.113,.013*cos(a),1.083+.013*sin(a)),(x+s*.105,.051*cos(a+.16),1.083+.051*sin(a+.16))],.0025)
 for j in range(3):
  z=.706+.022*j
  loft('wrist'+k+'fingerplate'+str(j),[(z,.041,.069,x+.026*s,.01),(z+.007,.044,.074,x+.026*s,.01),(z+.016,.039,.07,x+.026*s,.01)],32,.022,6)
 for j in range(4):
  y=.059-.034*j
  for i in range(2):
   z=.676+i*.018
   loft('wrist'+k+'fingerjoint'+str(j)+'n'+str(i),[(z,.017,.014,x+.055*s,y),(z+.004,.02,.016,x+.055*s,y),(z+.015,.019,.015,x+.055*s,y)],20)
  ball('wrist'+k+'fingergoldpin'+str(j),x+.072*s,y,.702,.0034,.0034,.0034)
 ball('wrist'+k+'fingerthumb',x-.035*s,.065,.709,.028,.042,.051)
 for j in range(3):
  a=(j-1)*.64
  cord('wrist'+k+'goldchase'+str(j),[(x+s*w*cos(a),d*sin(a),z) for z,w,d in [(.854,.073,.074),(.93,.083,.086),(1.004,.088,.086)]],.0017)
 x=s*.118
 # Independent flared tassets, cuisses and poleyn over flexible mail.
 loft('hip'+k+'mail',[(.466,.073,.067,x,0),(.69,.091,.088,x,0),(.923,.097,.091,x,0)])
 loft('hip'+k+'thigh',[(.599,.081,.082,x,0),(.639,.089,.091,x,0),(.733,.095,.097,x,0)],48,.021)
 for j in range(2):
  z=.741+j*.051
  w=.108-j*.003
  loft('hip'+k+'tasset'+str(j),[(z,w,.127,x,.011),(z+.012,w,.125,x,.011),(z+.043,w-.007,.108,x,.003)],64,.014)
  loft('hip'+k+'goldwelt'+str(j),[(z,w+.001,.129,x,.011),(z+.005,w+.002,.128,x,.011)],64,.014)
 ball('knee'+k+'mail',x,0,.485,.081,.086,.149)
 # A ridged poleyn cups the front of the joint. The rear stays open.
 rows=[(.416,.058,.032,.045),(.428,.075,.043,.043),(.451,.084,.06,.048),(.483,.089,.072,.055),(.495,.091,.075,.054),(.512,.088,.062,.051),(.552,.079,.039,.043),(.566,.066,.03,.038)]
 loft('knee'+k+'cop',[(z,w,d,x,y) for z,w,d,y in rows],48,.009,8)
 cord('knee'+k+'copgoldridge',[(x,y+d+.001,z) for z,w,d,y in rows],.0028)
 for i,(z,w,d,y) in enumerate((rows[1],rows[-2])):
  cord('knee'+k+'copgoldedge'+str(i),[(x+w*sin(a*.16),y+d*cos(a*.16),z) for a in range(-10,11)],.0028)
 ball('knee'+k+'copgoldpin',x+.086*s,.036,.492,.008,.016,.016)
 # Greave with a shaped calf, a narrow ankle, raised keel and rolled edges.
 calf=[(.196,.058,.059,-.006),(.202,.059,.062,-.004),(.211,.058,.064,-.003),(.222,.057,.067,-.002),(.265,.063,.076,-.009),(.309,.074,.09,-.013),(.348,.078,.095,-.012),(.377,.074,.083,-.007),(.392,.072,.081,-.004)]
 prefix='knee'+k
 loft(prefix+'shin',[(z,w,d,x,y) for z,w,d,y in calf],64,.009,8)
 for j,(z,w,d,y) in enumerate([calf[1],calf[-2]]):
  loft(prefix+'goldgreave'+str(j),[(z+b,w+r,d+r,x,y) for b,r in [(-.005,.001),(-.002,.003),(.002,.003),(.004,.001)]],48)
 for j in (-1,1):
  cord(prefix+'goldflute'+str(j+1),[(x+j*w*.29,y+d*.98,z) for z,w,d,y in calf[1:-1]],.0019)
 for i in (3,5,7):
  z,w,d,y=calf[i]
  ball(prefix+'goldrivet'+str(i),x+s*w,y,z,.0038,.005,.005)
 # The boot is lofted along the foot, using an asymmetric last. All rows are
 # (fore/aft station, half breadth, underside, crown, signed lateral shift).
 def last(name,stations,power=.71):
  rr=[]
  for y,w,b,h,shift in stations:
   def section(a):
    dx=m.copysign(abs(cos(a))**power,cos(a))
    dz=m.copysign(abs(sin(a))**power,sin(a))
    return vec(x+s*shift+w*dx*(1+.058*dz),-(b+h)*.5+(h-b)*.5*dz)
   rr.append('('+num(y)+',['+','.join(section(tau*i/40) for i in range(40))+'])')
  part(prefix+name,'loft(['+','.join(rr)+'],exact=true) | rot(-90,0,0)')
 sole=[(-.092,.021,.017,.036,0),(-.088,.039,.015,.037,0),(-.074,.052,.015,.037,0),(-.048,.058,.015,.038,0),(-.012,.057,.015,.039,.001),(.003,.054,.018,.042,.002),(.027,.052,.021,.041,.003),(.049,.054,.014,.035,.004),(.074,.062,.005,.028,.004),(.094,.067,.001,.024,.003),(.121,.071,0,.024,.002),(.147,.071,0,.024,0),(.173,.068,.002,.026,-.002),(.192,.063,.006,.029,-.004),(.209,.053,.012,.033,-.006),(.221,.038,.018,.037,-.008),(.227,.017,.024,.038,-.009)]
 last('toesole',sole,.37)
 last('toeheel',[(-.089,.025,.005,.02,0),(-.083,.044,0,.022,0),(-.068,.053,0,.022,0),(-.032,.055,0,.022,0),(-.013,.054,0,.022,0),(-.006,.05,.002,.023,0)],.33)
 last('toewelt',[(y,w+.001,h-.006,h+.002,dx) for y,w,b,h,dx in sole],.51)
 last('leather',[(-.087,.019,.034,.09,0),(-.08,.043,.032,.116,0),(-.06,.053,.033,.143,0),(-.03,.054,.032,.16,0),(-.006,.054,.034,.165,0),(.022,.051,.036,.158,.002),(.047,.05,.031,.142,.004),(.068,.056,.024,.123,.004),(.092,.061,.02,.099,.003),(.118,.065,.019,.078,.002),(.15,.066,.02,.067,0),(.187,.055,.023,.064,-.004),(.21,.045,.027,.053,-.006),(.222,.018,.033,.043,-.009)],.76)
 loft(prefix+'strapboot',[(z,w,d,x,y) for z,w,d,y in [(.089,.05,.065,-.004),(.124,.057,.073,-.003),(.134,.059,.071,0),(.14,.055,.069,.002),(.148,.058,.074,0),(.161,.055,.065,0),(.185,.059,.062,-.001),(.191,.056,.064,0),(.213,.054,.058,0)]],48,.019,6)
 # Waxed leather heel counter and instep strap with edge stitching.
 last('toecounter',[(-.092,.018,.038,.077,0),(-.084,.04,.037,.097,0),(-.066,.055,.036,.104,0),(-.041,.056,.037,.099,0),(-.016,.055,.038,.074,.001),(-.005,.054,.041,.061,.001)],.67)
 last('toestrap',[(.041,.052,.036,.148,.004),(.045,.054,.035,.149,.004),(.062,.058,.031,.136,.004),(.065,.057,.03,.133,.004)],.71)
 for j in range(2):
  y=.043+.019*j
  cord(prefix+'toethread'+str(j),[(x+.004+(.054+j*.004)*m.copysign(abs(cos(a))**.71,cos(a)),y,.092-j*.008+(.058-j*.004)*sin(a)**.71) for a in [m.pi*i/18 for i in range(19)]],.0012)
 bx=x+.004+s*.056
 cord(prefix+'toegoldbuckle',[(bx,.039,.077),(bx,.039,.105),(bx,.065,.105),(bx,.065,.077),(bx,.047,.077)],.0028)
 cord(prefix+'toegoldtongue',[(bx,.038,.09),(bx+.003*s,.065,.09)],.0017)
 # Boot quarter seam and paired rows of waxed saddle stitches.
 for j in range(2):
  off=.006*j
  cord(prefix+'toethreadheel'+str(j),[(x+s*w,y,z-off) for w,y,z in [(.043,-.081,.084),(.055,-.065,.09),(.056,-.043,.086),(.057,-.023,.073),(.056,-.007,.052),(.055,.004,.043)]],.00115)
 loft(prefix+'strapcuff',[(z,w,d,x,y) for z,w,d,y in [(.151,.058,.075,-.001),(.155,.061,.075,0),(.169,.061,.07,0),(.173,.06,.068,0)]],48)
 ball(prefix+'goldanklepin',x+s*.06,.004,.162,.0035,.006,.006)
 # Shallow overlapping sabaton lames. Each lip rolls back down toward the welt.
 for j,(y,w,h,b,dx) in enumerate([(.074,.061,.124,.029,.004),(.097,.066,.103,.025,.003),(.12,.068,.088,.024,.002)]):
  last('toe'+str(j),[(y,w,b+.003,h-.003,dx),(y+.003,w+.002,b,h+.002,dx),(y+.008,w+.002,b,h,dx),(y+.022,w+.003,b,h-.014,dx),(y+.026,w+.002,b,h-.018,dx)])
  ball(prefix+'toegoldstud'+str(j),x+dx+s*(w+.001),y+.011,b+.024,.004,.004,.004)
 last('toe3',[(.142,.069,.025,.076,0),(.146,.071,.025,.078,0),(.163,.07,.025,.075,-.001),(.19,.065,.028,.069,-.004),(.21,.054,.032,.062,-.006),(.223,.037,.036,.056,-.008),(.228,.014,.038,.049,-.009)])
 cord(prefix+'toegoldrim',[(x+.071*m.copysign(abs(cos(a))**.71,cos(a)),.147,.052+.027*sin(a)**.71) for a in [m.pi*i/22 for i in range(23)]],.0018)
# Long scabbard, chased crossguard, wire-wound grip
def sword(name,shape):
 part(name,shape+' | rot(-48,0,0) | move(0.206,0.021,0.975)')
sword('leathersheath','cyl(0.03,0.715,segs=32) | scale(1,1.34,1) | move(0,0,-0.3575)')
# Chape is elliptical like the sheath, with a stepped ferrule and matching throat.
sword('goldshoe','loft(['+','.join('('+num(z)+',['+','.join(vec(w*cos(i*tau/40),1.34*w*sin(i*tau/40)) for i in range(40))+'])' for z,w in [(-.768,.008),(-.762,.015),(-.753,.015),(-.727,.026),(-.714,.032),(-.701,.032),(-.698,.034),(-.694,.034),(-.69,.031)])+'],exact=true)')
for i,z in enumerate([-.683,-.161,-.143,-.037,-.024]):
 sword('goldgripband'+str(i),'cyl(0.032,0.006,segs=36) | scale(1,1.34,1) | move'+vec(0,0,z))
for side in (-1,1):
 sword('goldgripinlay'+str(side+1),'tube(['+','.join(vec(.0301*cos(a),.0403*sin(a),-.68+l*.508/38) for l in range(39) for a in [side*(.31+.22*sin(l*.5))])+'],r=0.0014)')
sword('leatherhandle','cyl(0.022,0.236,segs=36) | move(0,0,0.143)')
sword('goldguard','tube([(0,-0.16,-0.04),(0,-0.11,0.012),(0,0,0.036),(0,0.11,0.012),(0,0.16,-0.04)],r=0.014)')
for j in range(13):
 sword('goldgrip'+str(j),'torus(0.022,0.002,segs=24) | move(0,0,'+num(.065+.014*j)+')')
sword('goldpommel','sphere(0.042,segs=24) | scale(0.71,1,1) | move(0,0,0.282)')
cord('leatherbaldric',[(.14,.107,1.032),(.211,.075,1.019),(.282,.05,.963),(.29,-.025,.932),(.206,-.113,.996)],.019)
save('pilgrim')
# Twisted and buttressed cedar, columnar basalt, curved broadleaf, twig
rings=[]
for i in range(77):
 z=(i/76)**1.35*18
 def pt(a):
  r=(.89-.044*z+1.07*m.exp(-z*1.85)+.061*sin(1.4*z+3*a)+.036*cos(4*z-7*a))*(1+(.112+.21*m.exp(-z))*sin(a*8+z*.32)+.036*cos(a*23-z*.38)+.03*sin(a*14+z*.6))
  return vec(r*(1+.041*sin(a*42+z*1.7))*cos(a)+.21*sin(z*.58),r*sin(a)+.019*z)
 rings.append('('+num(z)+',['+','.join(pt(tau*j/144) for j in range(144))+'])')
part('cedar','loft(['+','.join(rings)+'],exact=true)')
loft('bough',[(0,.21,.21),(.7,.19,.17,.06,0),(1.43,.141,.131,.19,.095),(2.1,.127,.117,.1,.21),(3,.081,.087,.3,.06),(3.75,.043,.04,.43,.17),(4.3,.007,.007,.74,.23)],16,.08,6)
loft('root',[(0,.34,.24),(.36,.308,.20,.062,-.06),(.81,.265,.19,.17,-.15),(1.21,.21,.15,.15,-.218),(1.76,.18,.14,.281,-.27),(2.14,.12,.096,.478,-.34),(2.6,.076,.08,.54,-.45),(2.84,.058,.069,.64,-.46),(3.4,.024,.017,.78,-.48)],36,.093,7)
# Cupped, recurved blade. Keep a low tessellation for the deeper canopy.
loft('leaf',[(0,.006,.003),(.16,.083,.011,0,-.009),(.39,.165,.021,.003,-.026),(.62,.161,.021,.008,-.04),(.84,.09,.014,.014,-.027),(1,.002,.001,.02,.008)],5)
# Ribbed near leaves with a serrated margin and turned-down tip.
rings=[]
for j in range(20):
 u=j/19
 w=.003+.163*sin(m.pi*u)**.82*(1+.072*(-1)**j)
 mid=.049*sin(u*3.93)
 rings.append('('+num(u)+',['+','.join(vec(w*cos(a)+.027*u*u,mid+.24*w*abs(cos(a))+.004*sin(a)+.011*cos(a)*sin(7*u)) for a in [i*tau/10 for i in range(10)])+'])')
part('sorrel','loft(['+','.join(rings)+'],exact=true)')
rings=[]
for j in range(19):
 z=j/18
 def pt(a):
  r=(1-.42*abs(2*z-1)**5)*(1+.12*sin(4*a+.7*z)+.092*sin(7*a+z)+.07*random.random()+.04*sin(35*z+a))
  return vec(r*cos(a)+z*.22,r*sin(a))
 rings.append('('+num(z)+',['+','.join(pt(tau*i/32) for i in range(32))+'])')
part('crag','loft(['+','.join(rings)+'],exact=true)')
rows=[(0,.095,.095)]
for i in range(10):
 z=.92+i*.48
 w=(1-i*.087)*(.76+.22*random.random())
 rows.extend([(z,w,w*.95),(z+.085,w*.91,w*.85),(z+.455,w*.22,w*.2)])
rows.append((6.12,.008,.008))
# Broken branch tiers. Small shifts in the axis keep their silhouettes asymmetric.
rings=[]
for j,(z,w,d) in enumerate(rows):
 if j%3==2:continue
 def branch(a):
  f=1+.33*sin(8*a+z*4.8)+.19*cos(4*a+z*.67)+.18*sin(a*11-z)
  return vec(f*w*cos(a)+.115*sin(.81*z),f*d*sin(a)+.034*z)
 rings.append('('+num(z)+',['+','.join(branch(tau*i/19) for i in range(19))+'])')
part('fir','loft(['+','.join(rings)+'],exact=true)')
# Open branch fans, swept upward at the tips. These break up the outer crowns.
loft('frond',[(0,.019,.021),(.23,.084,.096,.009,-.043),(.41,.149,.142,.019,-.079),(.62,.171,.104,.039,-.097),(.81,.094,.091,.071,-.094),(1,.014,.007,.112,-.041)],7,.28,3)
loft('shale',[(0,.6,.56),(.54,.96,.85),(.78,1,1),(.94,.65,.73),(.993,.4,.52)],9,.135,4)
loft('sapling',[(0,1.77,1.5),(.66,1.11,1.04),(1.8,.85,.8),(3.5,.73,.71,.13,.03),(6,.61,.62,.24,.12),(9,.53,.5,.15,-.27),(16,.29,.26,.26,.16),(19,.06,.05,.84,.61)],29,.096,7)
# Campanula with five scalloped lobes, a recessed throat and a curved stalk.
rings=[]
for z,w,c,pinch in [(0,.009,0,0),(.38,.008,.002,0),(.68,.007,.037,0),(.74,.014,.061,0),(.77,.041,.074,.07),(.84,.061,.09,.09),(.89,.067,.108,.14),(.93,.09,.119,.24),(.953,.106,.127,.32),(.966,.112,.128,.44),(.98,.096,.128,.58),(.992,.073,.128,.74),(1,.052,.128,.88)]:
 def lobe(a):
  r=w*(1-pinch*.5*(1+cos(a*5+.12*z)))
  return vec(c+r*cos(a),r*sin(a))
 rings.append('('+num(z)+',['+','.join(lobe(i*tau/40) for i in range(40))+'])')
part('bell','loft(['+','.join(rings)+'],exact=true)')
# Layered, off-centre bracket fungus. Bark cuts into the narrow back.
rings=[]
for z,w,d,c in [(0,.054,.07,0),(.081,.16,.12,.03),(.14,.31,.26,.085),(.159,.344,.281,.101),(.173,.349,.28,.104),(.189,.345,.276,.105),(.202,.326,.251,.094),(.232,.274,.2,.081),(.256,.23,.164,.068),(.273,.168,.108,.037),(.282,.093,.06,.013)]:
 def edge(a):
  r=1+.088*sin(3*a+z)+.043*sin(9*a+3*z)+.025*cos(19*a-z)
  return vec(w*r*cos(a),d*r*sin(a)-c)
 rings.append('('+num(z)+',['+','.join(edge(i*tau/48) for i in range(48))+'])')
part('shelf','loft(['+','.join(rings)+'],exact=true)')
loft('rush',[(0,.01,.004),(.26,.033,.009,.003,.023),(.59,.031,.008,.017,.098),(.81,.024,.006,.063,.237),(.98,.004,.003,.12,.46)],6)
loft('twig',[(0,.038,.036),(.32,.029,.028,.013,.038),(.62,.027,.022,.031,.021),(.85,.019,.019,.068,.08),(1,.009,.011,.086,.07)],7,.08,4)
loft('blade',[(0,.023,.002),(.36,.046,.004,.025,.033),(.74,.023,.003,.033,.157),(1,.001,.001,.037,.38)],4)
loft('vine',[(0,.014,.013),(.34,.016,.016,.04,0),(.71,.019,.017,-.016,.02),(1.09,.013,.014,-.044,-.038),(1.55,.025,.019,.041,.02),(2,.026,.023,.008,0)],7)
# Two chipped rock profiles for the canyon shelves and talus.
for name,n,levels in [('ledge',23,[0,.09,.22,.29,.32,.45,.55,.67,.73,.75,.84,.95,1]),('rubble',13,[0,.21,.53,.76,.88,1])]:
 rings=[]
 for z in levels:
  def corner(a):
   r=(1+.131*sin(5*a+z*.86)+.067*sin(8*a+z*3)+.063*random.random())*(1-.26*abs(z*2-1)**7+.064*cos(z*27))
   return vec(r*m.copysign(abs(cos(a))**.71,cos(a))+.17*z,r*m.copysign(abs(sin(a))**.69,sin(a))-.07*z)
  rings.append('('+num(z)+',['+','.join(corner(tau*i/n) for i in range(n))+'])')
 part(name,'loft(['+','.join(rings)+'],exact=true)')
save('wild')
Path('Assets/manifest.json').write_text(json.dumps({'scenes':{a:a+'.glb' for a in ['wild','pilgrim']}}))
