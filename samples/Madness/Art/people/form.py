"""The head of a man, from numbers alone. faces.py says which numbers make whom.

A net of points lies around a skull of rings (ROWS) and opens at the eyes and at the mouth. features() lays brow, cheeks, nose, lips and jaw on it,
own() makes his skull another than the middle one, and shapes() says what his face can do. Metres, Z up, and he faces -Y.
"""
import math
import numpy as np


def ease(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)

def g(x,w): return np.exp(-(x/w)**2)
# rows: yF zF | W yC zS | yB zB | squareness of the front
ROWS=np.array([
 [-.088,1.532, .101,-.030,1.534, .034,1.540, 1.00],
 [-.088,1.545, .084,-.030,1.548, .027,1.553, 1.00],
 [-.090,1.557, .0725,-.031,1.563, .0235,1.570, 1.00],
 [-.099,1.569, .0668,-.036,1.580, .0205,1.590, 1.02],
 [-.122,1.5735,.0650,-.046,1.596, .0200,1.607, 1.10],
 [-.143,1.5765,.0655,-.054,1.608, .0215,1.621, 1.16],
 [-.1560,1.5855,.0665,-.056,1.619, .0250,1.633, 1.16],
 [-.1550,1.6010,.0668,-.056,1.632, .0300,1.645, 1.08],
 [-.1575,1.6205,.0685,-.055,1.646, .0350,1.657, 1.05],
 [-.1585,1.6385,.0700,-.054,1.659, .0390,1.668, 1.02],
 [-.1575,1.6560,.0718,-.053,1.671, .0420,1.680, .97],
 [-.1555,1.6750,.0735,-.053,1.684, .0445,1.692, .90],
 [-.1550,1.6930,.0750,-.053,1.698, .0462,1.704, .85],
 [-.1590,1.7090,.0762,-.053,1.712, .0470,1.716, .87],
 [-.1605,1.7270,.0772,-.053,1.728, .0465,1.730, .90],
 [-.1580,1.7460,.0768,-.053,1.745, .0440,1.745, .91],
 [-.1505,1.7660,.0735,-.052,1.762, .0380,1.760, .93],
 [-.1370,1.7840,.0660,-.051,1.778, .0280,1.775, .98],
 [-.1160,1.7985,.0530,-.050,1.793, .0120,1.790, 1.0],
 [-.0880,1.8080,.0340,-.049,1.8045,-.0100,1.803, 1.0],
 [-.0630,1.8118,.0140,-.048,1.8110,-.0330,1.8105,1.0]])

def spline(T,h):
    n=len(T); k=np.clip(np.floor(h).astype(int),0,n-2); t=(h-k)[...,None]; p0=T[np.maximum(k-1,0)]; p1=T[k]; p2=T[k+1]; p3=T[np.minimum(k+2,n-1)]
    return .5*((2*p1)+(p2-p0)*t+(2*p0-5*p1+4*p2-p3)*t*t+(3*p1-p0-3*p2+p3)*t**3)

def base(a,h):
    r=spline(ROWS,h); yF,zF,W,yC,zS,yB,zB,e=[r[...,i] for i in range(8)]
    s,c=np.sin(a),np.cos(a); front=c>0; e=np.where(front,e,.95)
    x=W*np.sign(s)*np.abs(s)**e; k=np.abs(c)**e; y=np.where(front,yC+(yF-yC)*k,yC+(yB-yC)*k)
    # The heights go over from the front to the side as the jaw does, and not evenly.
    w=np.abs(c)**1.35; z=np.where(front,zS+(zF-zS)*w,zS+(zB-zS)*w); return np.stack([x,y,z],-1)

EYE=np.array([.0305,-.1345,1.6930]); BALL=.0153

def seam(x,lw):
    """Where the lips meet: down a little in the middle, up beside it, and down to the corners."""
    a=np.abs(x); return 1.6206-.0003*g(x,.0060)+.0007*g(a-.0110,.0060)-.0011*np.minimum(a/lw,1.15)**2.4

class Man:
    """Who he is, against the middle of all men."""
    nose=1.; noseW=1.; noseL=0.; hump=0.; brow=1.; cheek=1.; hollow=1.; jaw=1.; chin=1.; lips=1.; lipsW=1.; socket=1.; age=.6; fat=0.; tilt=0.; open=1.; bent=0.; root=1.
    wide=0.; jaww=0.; long=0.; high=0.; ear=.90; wing=17.; square=0.; back=0.; slope=0.; cleft=0.; seed=0; neck=0.
    def __init__(s,**k):
        for n,v in k.items(): assert hasattr(s,n),n; setattr(s,n,v)

def own(p,m):
    """What makes his skull another than the middle one. Eyes and teeth stay where they are."""
    q=p.copy(); x,y,z=p[...,0],p[...,1],p[...,2]; low=ease(1.640,1.600,z)*ease(1.545,1.575,z); side=ease(.036,.070,np.abs(x))
    q[...,0]=x*(1+m.wide*ease(1.53,1.56,z)*side+m.jaww*low*ease(.012,.05,np.abs(x))+m.neck*ease(1.60,1.55,z)+m.square*ease(1.735,1.795,z)*ease(.085,.03,np.abs(x))); q[...,2]=z-m.long*ease(1.612,1.585,z)*ease(-.02,-.09,y)*ease(1.548,1.566,z)+m.high*ease(1.715,1.80,z)
    q[...,1]=y+m.back*ease(-.045,.035,y)*ease(1.60,1.68,z)+m.slope*ease(1.715,1.795,z)*ease(-.03,-.12,y)
    r=np.random.default_rng(900+m.seed); f=ease(-.05,-.10,y)
    if m.seed:
        for k in range(26): c=np.array([r.uniform(-.06,.06),r.uniform(1.575,1.76)]); w=r.uniform(.010,.022); q[...,1]+=f*r.normal(0,.00055)*np.exp(-((x-c[0])**2+(z-c[1])**2)/w**2)*ease(.0,.006,np.hypot(np.abs(x)-EYE[0],z-EYE[2])-.012)
    q[...,0]+=f*m.bent*np.exp(-((z-1.660)/.013)**2)*np.exp(-(x/.022)**4); return q

def features(p,m):
    x,y,z=p[...,0],p[...,1],p[...,2]; a=np.abs(x); f=ease(-.075,-.115,y); d=np.zeros_like(x); s=np.zeros_like(x)
    # d goes ahead (-Y), and s to the side
    # Sockets, deeper on the side of the nose, and the ridge of the brow above them
    d-=f*m.socket*(.0088*g(a-.0215,.0120)*g(z-1.6945,.0095)+.0030*g(a-.039,.0125)*g(z-1.690,.0105))
    arc=1.7065+.0030*g(a-.034,.013)-.0045*ease(.040,.058,a); heavy=.95+.45*(m.brow-1); d+=f*heavy*(.0066*g(z-arc-.0008,.0072)*ease(-.004,.024,a)*ease(.066,.042,a)); d+=f*.0036*heavy*g(z-1.7105,.0085)*g(a,.014)
    s+=-np.sign(x)*.0045*g(z-1.712,.017)*g(y+.098,.026)  # temples
    # Cheekbones, the hollow below them, and the muscle that shuts the jaw
    d+=f*m.cheek*.0050*g(a-.046,.016)*g(z-1.6695,.0105); s+=np.sign(x)*m.cheek*.0022*g(z-1.673,.020)*g(y+.103,.030)
    d-=f*m.hollow*.0036*g(a-.043,.013)*g(z-1.638,.014); s-=np.sign(x)*m.hollow*.0016*g(z-1.640,.022)*g(y+.105,.026); s+=np.sign(x)*(.0014*m.jaw*g(z-1.613,.020)*g(y+.066,.028)+.004*m.fat*g(z-1.625,.025)*g(y+.09,.04))
    # Fat over the bones: the apple of the cheek, the bed below the eye, the two bumps of the forehead and the pad over the brow
    d+=f*(.0030+.0018*m.fat)*g(a-.0345,.0135)*g(z-1.6615,.0115); d-=f*(.0010+.0008*m.age)*g((z-1.6815)+.42*(a-.024),.0036)*ease(.012,.018,a)*ease(.042,.032,a)
    d+=f*.0014*g(a-.026,.017)*g(z-1.7380,.0120); d+=f*.0014*g(a,.020)*g(z-1.7270,.010); d+=f*.0014*g(a-.045,.010)*g(z-1.7035,.0058)
    d-=f*.0012*g(a-.052,.010)*g(z-1.6490,.012); d+=f*.0016*g(a-.034,.010)*g(z-1.6120,.011); s+=np.sign(x)*(.0012+.002*m.fat)*g(z-1.630,.014)*g(y+.112,.020)
    d-=f*m.root*.0014*g(a,.0100)*g(z-1.6990,.0060)
    # The round of the mouth: teeth stand behind it
    d+=f*.0018*g(a,.024)*g(z-1.6215,.016); d+=f*.0006*g(a-.0080,.0045)*g(z-1.6345,.006); d-=f*.0006*g(a,.0034)*g(z-1.6330,.0065)  # philtrum
    lw=.0284*m.lipsW; t=np.clip(a/lw,0,1.3); bow=.0080*np.clip(1-t*t,0,1)**.72*(1-.12*g(a,.0040)); low=.0120*np.clip(1-t*t,0,1)**.62
    zz=z-seam(x,lw); upper=np.clip(zz/np.maximum(bow,1e-4),0,3); lower=np.clip(-zz/np.maximum(low,1e-4),0,3); inn=ease(1.20,.62,t)
    d+=f*m.lips*inn*np.where(zz>=0,.0043*np.exp(-((upper-.36)/.64)**2)*(1-.05*g(a,.0040)),.0058*np.exp(-((lower-.42)/.60)**2)*(1-.10*g(a,.003))); d-=f*(.0020*np.exp(-(np.abs(zz)/.0014)**1.3)+.0010*np.exp(-(zz/.0034)**2)*(.3+1.3*t))*ease(1.30,.95,t)
    d-=f*.0014*g(a-lw*1.04,.0060)*g(zz+.001,.0050); d-=f*.0030*g(a,.018)*g(z-1.6035,.0052); d-=f*.0016*m.cleft*g(a,.0030)*g(z-1.587,.007)
    d+=f*m.chin*(.0042*g(a,.0145)*g(z-1.5885,.0095)); d+=f*.0012*g(a-.012,.007)*g(z-1.587,.007)
    # The nose: the bridge is a ridge, the rest are round forms that melt into the face
    zt=1.6518+m.noseL; q=np.clip((1.6985-z)/(1.6985-zt),0,1.25); ridge=(.0042+.0162*q**.92+.0020*m.hump*g(q-.42,.2))*m.nose; w=(.0072+.0062*q+.0012*g(q-.42,.2))*m.noseW
    d+=f*ridge*np.exp(-(a/(w*1.12))**1.8)*ease(1.706,1.688,z)*ease(1.6425,1.6515,z)
    d-=f*.0014*g(a-.0215*m.noseW,.0045)*g(z-1.6530,.0085)
    # The edge of the jaw from the chin up to the ear, and the hollow under it
    zj=1.5860+.0340*ease(-.118,-.052,y); on=ease(-.135,-.115,y)*ease(-.036,-.052,y)*ease(.018,.034,a); s+=np.sign(x)*on*(.0020*m.jaw*g(z-zj-.0060,.0105)-.0042*(1-.45*m.fat)*g(z-zj+.0100,.0085))
    # From the wings of the nose down past the mouth, and beside the chin
    fold=.0215+.50*(1.6520-z)-6.*np.clip(1.6420-z,0,.04)**2; d-=f*(.25+m.age)*.0011*g(a-fold,.0046)*ease(1.655,1.645,z)*ease(1.606,1.622,z); d+=f*(.0004+.0016*m.age)*g(a-fold-.008,.0075)*ease(1.660,1.645,z)*ease(1.600,1.622,z)
    # The neck: the two cords from behind the ears to the breastbone, and the apple
    d+=.0050*g(a,.0085)*g(z-1.5600,.0085)*ease(-.06,-.08,y); s+=np.sign(x)*.0030*g(z-1.575+.35*(y+.03),.010)*ease(-.09,-.05,y)*ease(.02,-.02,y)*ease(1.60,1.585,z)
    out=p.copy(); out[...,1]-=d; out[...,0]+=s
    n=m.nose; W=m.noseW
    for (cx,cy,cz),(rx,ry,rz),k in (((0,-.1655,zt+.0008),(.0118*W,.0140*n,.0098),.0034),((.0045*W,-.1650,zt-.0004),(.0082*W,.0122*n,.0076),.0030),((.0126*W,-.1550,1.6506),(.0070*W,.0140,.0082),.0026),((0,-.1628,1.6446),(.0042,.0085,.0046),.0024)): b=ball(out[...,1],a-cx,z-cz,cy,rx,ry,rz,k); w=ease(-.128,-.138,y); out[...,1]=b*w+out[...,1]*(1-w)
    return out

def ball(y,dx,dz,cy,rx,ry,rz,k):
    """Melts a round form into the face."""
    e=1-(dx/rx)**2-(dz/rz)**2; v=cy-ry*np.sqrt(np.clip(e,0,None))+np.clip(-e,0,4)*ry*1.6; return -np.logaddexp(-y/k,-v/k)*k

def nostrils(p,m):
    a=np.abs(p[...,0]); k=np.exp(-(((a-.0070*m.noseW)/.0033)**2+((p[...,2]-1.6432)/.0026)**2)**1.5)*(p[...,1]<-.15); q=p.copy(); q[...,2]+=.0036*k; q[...,1]+=.0040*k; return q

# ---- The net of points. Its columns run from the crown down the face, its rows around the head, and it opens at the eyes and at the mouth.

def knots(parts):
    out=[]
    for (a,b,n) in parts: out+=list(np.linspace(a,b,n,endpoint=False))
    return np.array(out+[parts[-1][1]])

def net(m,fine=1):
    n=lambda k:max(2,int(round(k*fine)))
    half=knots([(0,.10,n(6)),(.10,.72,n(30)),(.72,1.35,n(14)),(1.35,1.75,n(8)),(1.75,math.pi,n(16))]); A=np.concatenate([-half[::-1][:-1],half])
    H=knots([(0,4,n(9)),(4,6,n(9)),(6,7.3,n(8)),(7.3,8.0,n(11))]); low=len(H)-1; H=np.concatenate([H,knots([(8.0,8.7,n(11)),(8.7,10.6,n(20)),(10.6,12.0,n(20))])[1:]]); mid=len(H)-1; H=np.concatenate([H,knots([(12.0,13.3,n(18)),(13.3,16,n(14)),(16,20,n(12))])[1:]])
    return A,H,low,mid

def make(m,fine=1):
    A,H,JM,JE=net(m,fine); nA,nH=len(A),len(H); a,h=np.meshgrid(A,H); P0=base(a,h); X=P0[...,0]; Z=P0[...,2]
    return A,H,JM,JE,a,h

EW=.0142; LUP=.0041; LLO=.0047

def lids(x,m):
    """Line between the corners of the eye, and how far the lids stand from it."""
    a=np.abs(x); t=(a-EYE[0])/EW; k=np.clip(1-t*t,0,1); c=1.6927+.0011*t; peak=1-.16*np.clip(t,-1,1); return t,c+m.tilt*.0022*np.clip(t,-1.4,1.4),LUP*m.open*k**.78*peak,LLO*m.open**.4*k**.86*(1+.18*np.clip(t,-1,1))

def surface(X0,Y0,Z0,m,JM,JE,side,lift=(1.,1.,1.,1.)):
    """Puts the net on the face: first its lines run along lids and lips, then the forms are laid on."""
    p=np.stack([X0,Y0,Z0],-1); zE=Z0[JE][None]; zM=Z0[JM][None]; f=ease(-.085,-.120,Y0)
    t,c,U0,L0=lids(X0,m); left=X0>0; U=U0*np.where(left,lift[0],lift[1])-L0*np.where(left,1-lift[0],1-lift[1])*.80*(np.where(left,lift[0],lift[1])<1); L=L0*np.where(left,lift[2],lift[3]); near=np.exp(-((t/1.7)**6)); dz=Z0-zE; up=side>0
    z=Z0+(c-zE)*near*g(dz,.018)*f+np.where(up,U*np.exp(-np.abs(dz)/.0085),-L*np.exp(-np.abs(dz)/.0085))*f*(np.abs(t)<1)
    lw=.0284*m.lipsW; tm=np.clip(np.abs(X0)/lw,0,1.6); line=seam(X0,lw); dm=Z0-zM; z=z+(line-zM)*g(dm,.010)*np.exp(-(tm/1.5)**6)*f
    p[...,2]=z; q=nostrils(features(p,m),m)
    # The lids lie on the ball of the eye
    dx=np.abs(q[...,0])-EYE[0]; dzz=q[...,2]-EYE[2]; r=BALL+.0017; far=np.hypot(dx,dzz); flat=.0135; h2=.0260**2-far**2; yb=EYE[1]-np.where(far<flat,np.sqrt(np.clip(r*r-far**2,0,None)),math.sqrt(r*r-flat**2)-flat/math.sqrt(r*r-flat**2)*(far-flat)-60*(far-flat)**2); k=.0014+.0022*ease(.6,1.3,np.abs(t))
    d=(q[...,1]-yb); soft=yb+(-(np.logaddexp(-d/k,0)*k)); ok=(h2>0)&(q[...,1]<-.1); lid=np.where(dzz>0,dzz-U0,-dzz-L0); w=ease(0,.00015,h2)*ok*ease(.0130,.0060,lid)*ease(1.65,1.05,np.abs(t)); q[...,1]=q[...,1]*(1-w)+np.minimum(q[...,1],soft)*w
    # The crease of the upper lid with the fold that hangs over it, and the fine line below the lower one
    still=np.clip(np.where(left,lift[0],lift[1]),0,1); on=f*ease(1.28,.80,np.abs(t))*(.25+.75*still); above=dzz-c+EYE[2]-U; q[...,1]+=on*(.0015*g(above-.0034,.0012)*(1-.45*ease(.2,1.,t))-.0019*g(above-.0066,.0028)*(.7+.3*ease(-.6,.6,t))-.0010*g(above-.0092,.003)*ease(-.2,.9,t)); under=-dzz+c-EYE[2]-L; q[...,1]+=on*(.0003*g(under-.0052,.0014)-.0003*g(under-.0017,.0014)-.0004*g(under-.0085,.003))
    return own(q,m)

def build(m,fine=1,lift=(1.,1.,1.,1.)):
    A,H,JM,JE,a,h=make(m,fine); P0=base(a,h); nH,nA=a.shape
    # Two rows on each slit: one belongs to what is above, one to what is below.
    rows=[]; 
    for j in range(nH):
        rows.append((j,-1 if j<=JE else 1))
        if j==JE or j==JM: rows.append((j,1))
    G=np.array([P0[j] for j,_ in rows]); side=np.array([s for _,s in rows])[:,None]*np.ones(nA); je=[i for i,(j,_) in enumerate(rows) if j==JE]; jm=[i for i,(j,_) in enumerate(rows) if j==JM]
    P=surface(G[...,0],G[...,1],G[...,2],m,jm[0],je[0],side,lift)
    V=list(P.reshape(-1,3)); uv=atlas(A,H,rows); low=[1 if j<=jm[0] else 0 for j in range(len(rows)) for i in range(nA)]; idx=lambda j,i:j*nA+i; F=[]; merge={}
    x0=G[je[0],:,0]; opE=[i for i in range(nA) if abs(abs(x0[i])-EYE[0])<EW*.999 and P0[JE,i,1]<-.05]; xm=G[jm[0],:,0]; opM=[i for i in range(nA) if abs(xm[i])<.0240 and P0[JM,i,1]<-.05]
    for (lo,hi),op in ((je,opE),(jm,opM)):
        for i in range(nA):
            if i not in op: merge[idx(hi,i)]=idx(lo,i); 
    r=lambda k:merge.get(k,k)
    for j in range(len(rows)-1):
        if j==je[0] or j==jm[0]: continue
        for i in range(nA-1):
            q=[r(idx(j,i)),r(idx(j,i+1)),r(idx(j+1,i+1)),r(idx(j+1,i))]; F.append(q)
    # What turns in at the slits: the rim of the lid and its inner side, the red of the lip and the inner side of the cheek.
    def turn(line,ops,rings):
        runs=[]; 
        for i in ops:
            if runs and runs[-1][-1]==i-1: runs[-1].append(i)
            else: runs.append([i])
        for run in runs:
            run=[run[0]-1]+run+[run[-1]+1]; prev=[r(idx(line,i)) for i in run]; rows_=[prev]
            for fn in rings:
                cur=[]
                for k in prev: V.append(fn(np.array(V[k]))); low.append(low[k]); uv.append((uv[k][0]+fn.step*(1 if fn.up else -1),uv[k][1]) if fn.bag is None else (.10+.03*fn.bag,(.30 if fn.up else .10)+.004*len(cur))); cur.append(len(V)-1)
                # The bag of the mouth has a place of its own in the picture, so it begins with points of its own.
                if fn.bag==0: prev=cur; rows_.append(cur); continue
                for n in range(len(run)-1):
                    q=[prev[n],prev[n+1],cur[n+1],cur[n]]; F.append(q[::-1] if fn.up else q)
                rows_.append(cur); prev=cur
        return rows_
    def onball(v,rad,dz):
        c=np.array([np.sign(v[0])*EYE[0],EYE[1],EYE[2]]); d=v-c; d=d+np.array([0,0,dz]); return c+d/np.linalg.norm(d)*rad
    class Ring:
        def __init__(s,f,up,bag=None,step=.00045): s.f=f; s.up=up; s.bag=bag; s.step=step
        def __call__(s,v): return s.f(v)
    for line,up in ((je[1],1),(je[0],-1)):
        turn(line,opE,[Ring(lambda v:onball(v,BALL+(.0007 if up>0 else .0010),.0003 if up>0 else .0001),up>0),Ring(lambda v:onball(v,BALL-.0002,.0006*up),up>0),Ring(lambda v:onball(v,BALL+.0003,.0025*up),up>0),Ring(lambda v:onball(v,BALL+.0006,.0050*up),up>0)])
    bag=[]
    for line,up in ((jm[1],1),(jm[0],-1)):
        bag.append(turn(line,opM,[Ring(lambda v:v+[0,.0022,-.0004*up],up>0),Ring(lambda v:v+[0,.0025,.0008*up],up>0),Ring(lambda v:v+[0,.0010,.0070*up],up>0),Ring(lambda v:v*1.,up>0,0)]+[Ring(lambda v,k=k:np.array([v[0]*(1.10,1.10,1.06,1.,.95,.85)[k-1],v[1]+.006 if k<4 else .45*v[1]-.55*(.098,.092,.087)[k-4],v[2]+(.0040 if k<3 else 0 if k<5 else -.0052)*up]),up>0,k) for k in range(1,7)]))
    # The two halves of the bag are sewn together at the corners of the mouth and at the end.
    over,under=bag; quads=[[over[n][e],over[n+1][e],under[n+1][e],under[n][e]] for n in range(len(over)-1) if n!=3 for e in (0,-1)]+[[over[-1][i],over[-1][i+1],under[-1][i+1],under[-1][i]] for i in range(len(over[-1])-1)]
    for q in quads:
        p=np.array([V[k] for k in q]); n=np.cross(p[2]-p[0],p[3]-p[1])
        F.append(q if n@(np.array([0,-.125,1.6205])-p.mean(0))>0 else q[::-1])
    # The crown is closed with one point.
    V.append(own(np.array([[0,-.0480,1.8121]]),m)[0]); uv.append(crown); low.append(0); top=(len(rows)-1)*nA
    for i in range(nA-1): F.append([r(idx(len(rows)-1,i)),r(idx(len(rows)-1,i+1)),len(V)-1])
    # The last column is the first one again, with a place of its own in the picture.
    same=np.arange(len(V))
    for j in range(len(rows)): same[idx(j,nA-1)]=r(idx(j,0)); same[r(idx(j,nA-1))]=r(idx(j,0))
    return np.array(V),F,np.array(uv),np.array(low),same

X0,X1,Y0,Y1=.63574,1.,.16992,.85596; crown=(X0+.861*(X1-X0),1-(Y0+Y1)/2)

def atlas(A,H,rows):
    """The head lies on its side in the picture: up to the right, around from bottom to top. The face takes more room than the back."""
    a=np.abs(A); dense=np.where(a<1.3,1.,np.where(a<1.75,.6,.30)); mid=lambda q:(q[1:]+q[:-1])/2; s=np.concatenate([[0],np.cumsum(np.diff(A)*mid(dense))]); s/=s[-1]
    P=base(np.zeros(len(H)),H); d=np.linalg.norm(np.diff(P,axis=0),axis=1); d=np.maximum(d,.0004); z=H[:-1]; d*=np.where((z>4.5)&(z<15),1.,.5); t=np.concatenate([[0],np.cumsum(d)]); t/=t[-1]
    return [(X0+(.012+.843*t[rows[j][0]]+(.0010 if rows[j][1]>0 and j and rows[j-1][0]==rows[j][0] else 0))*(X1-X0),1-(Y0+(.012+.976*s[i])*(Y1-Y0))) for j in range(len(rows)) for i in range(len(A))]


def ear(m,n=72,rings=26):
    """An ear: a leaf with a rolled rim, a fork inside it and the bowl that leads in."""
    b=math.radians(m.wing); eb=np.array([math.sin(b),math.cos(b),0]); en=np.array([math.cos(b),-math.sin(b),0]); ev=np.array([0,.14,1.]); ev/=np.linalg.norm(ev); C=np.array([.0782+.0735*m.wide*.9,-.0475,1.6815])
    T=np.linspace(0,2*math.pi,n,endpoint=False); V=[]; F=[]
    def leaf(t,r):
        s,c=math.sin(t),math.cos(t); # c: back, s: up
        W=.0158*(1+.20*s) if c>0 else .0150*(1+.10*s); Hh=.0300 if s>0 else .0290; u=W*c*r; v=Hh*s*r
        back=float(ease(-1.0,-.35,c)); low=float(ease(-.45,-.85,s)); G=lambda x,w: math.exp(-(x/w)**2)
        rim=max(back,float(ease(.1,.6,s)))*(1-.75*low); h=.0036*rim*G(r-.93,.10)-.0030*rim*G(r-.76,.085)
        fold=float(ease(-.75,-.1,s))*float(ease(-.2,.4,c)) ; h+=.0036*fold*G(r-.56,.12); h+=.0030*G(v+.0095,.0035)*G(u-.0030,.0040)
        h-=.0085*math.exp(-(((u+.0025)/.0085)**2+((v+.0010)/.0105)**2)**1.4); h-=.0024*G(u-.001,.006)*G(v-.0165,.0045)
        h+=.0062*G(u+.0112,.0032)*G(v+.0035,.0048); h+=.0022*G(v-.0045-.35*u,.0022)*G(u+.0050,.0060); h+=.0012*low*G(r-.6,.4)
        return u,v,h
    V.append(C+0*eb+en*leaf(0,0)[2]); R=list(np.linspace(0,1,rings)[1:])
    for r in R:
        for t in T: u,v,h=leaf(t,r); V.append(C+eb*u+ev*v+en*h)
    # Over the rim and back to the head
    for k,(o,dn) in enumerate(((1.035,.0012),(1.03,.0032),(.96,.0048),(.80,.0062),(.62,.0100),(.55,.0190))):
        for t in T:
            u,v,h=leaf(t,1.); V.append(C+eb*u*o+ev*v*o+en*(h*(1 if k<2 else .4)-dn))
    N=rings-1+6
    for i in range(n): F.append([0,1+(i+1)%n,1+i])
    for j in range(N-1):
        for i in range(n): F.append([1+j*n+i,1+j*n+(i+1)%n,1+(j+1)*n+(i+1)%n,1+(j+1)*n+i])
    V=np.array(V); V=C+(V-C)*m.ear; uv=[]
    # Its place in the picture is beside the crown, each ear in a half of its own.
    def at(u,v): return np.array([.931+.052*u,.25+.115*v])
    uv.append(at(0,0)); radii=R+[1.06,1.10,1.14,1.18,1.22,1.26]
    for q in radii:
        for t in T: uv.append(at(math.cos(t)*q,math.sin(t)*q))
    return V,F,np.array(uv)

def tear(m):
    """The small red body in the inner corner of an eye."""
    V=[]; F=[]; uv=[]; N,R=10,6; c=np.array([.0176,-.1440,1.6924-m.tilt*.0022]); q=np.array([.0034,.0026,.0021])
    for i in range(R+1):
        for j in range(N): t=math.pi*(i+.02)/(R+.04); b=j/N*math.tau; V.append(c+q*np.array([math.sin(t)*math.cos(b),-math.cos(t),math.sin(t)*math.sin(b)])); uv.append((.931+.05*math.sin(t)*math.cos(b)*(i<=R//2),.478+.012*math.sin(t)*math.sin(b)))
        if i: F+=[[(i-1)*N+j,i*N+j,i*N+(j+1)%N,(i-1)*N+(j+1)%N][::-1] for j in range(N)]
    return np.array(V),F,np.array(uv)

def place(uv,right): return np.stack([X0+uv[:,0]*(X1-X0),1-(Y0+(uv[:,1]+(.5 if right else 0))*(Y1-Y0))],1)


# ---- What a face can do. Each shape says where the points go, from where they are.

def side_(x,s): return ease(-.005,.005,x*s)

CORNER=np.array([.0245,1.6205])

def jaw(p,low):
    """How far each point belongs to the lower jaw."""
    x,y,z=p.T; t=np.clip(1-(x/.0246)**2,0,1)**.5*ease(-.075,-.120,y); dz=np.abs(z-1.6205); w=ease(1.652,1.592,z); w=np.where(low>0,w+(1-w)*t*np.exp(-dz/.030),w*(1-t*np.exp(-dz/.018))); behind=ease(-.028,-.075,y)
    # The bag behind the teeth hangs between both jaws, or it would gape at its end.
    inside=ease(-.132,-.108,y)*(np.abs(x)<.040)*(np.abs(z-1.6205)<.017); w=w+(.45-w)*inside
    return w*behind*ease(1.556,1.592,z-.30*(y+.03)-.004)

def opened(p,w,angle=.235):
    hinge=np.array([-.058,1.650]); y,z=p[:,1]-hinge[0],p[:,2]-hinge[1]; a=angle*w; c,s=np.cos(a),np.sin(a); d=np.zeros_like(p); d[:,1]=y*c-z*s-y; d[:,2]=y*s+z*c-z; return d

def shapes(m,fine,V,low,extra,elow):
    """All of them, for the head followed by further points such as those of the ears."""
    P=np.concatenate([V,extra]); L=np.concatenate([low,elow]); x,y,z=P.T; a=np.abs(x); front=ease(-.075,-.115,y); n0=len(V); out={}
    def lid(ul,ur,ll,lr):
        d=np.zeros_like(P); d[:n0]=build(m,fine,(ul,ur,ll,lr))[0]-V; return d
    def push(cx,cz,w,to,s=1,h=None): return (np.exp(-((x*s-cx)/w)**2-((z-cz)/(h or w))**2)*front)[:,None]*np.array([to[0]*s,to[1],to[2]])
    up,down=(1-L)*1.,L*1.; lipx=lambda w=.024: np.exp(-(a/w)**4); near=lambda w: np.exp(-np.abs(z-1.6205)/w)
    def lips(k,w,to): return (k*lipx()*near(w)*front)[:,None]*np.array(to)
    out['jawOpen']=opened(P,jaw(P,L)); W=jaw(P,L)
    def pucker(k,ahead):
        q=np.exp(-(a/.036)**4)*np.exp(-((z-1.6205)/.021)**2)*front; d=np.zeros_like(P); d[:,0]=-x*k*q; d[:,1]=-ahead*np.exp(-(a/.019)**2)*np.exp(-((z-1.6205)/.013)**2)*front; return d
    out['mouthPucker']=pucker(.40,.0085)+lips(up,.006,(0,0,.0010))+lips(down,.006,(0,0,-.0010)); out['mouthFunnel']=pucker(.30,.0070)+lips(up,.008,(0,0,.0040))+lips(down,.008,(0,0,-.0050))
    out['mouthClose']=-out['jawOpen']*(near(.010)*lipx(.028)*down*front)[:,None]*.80+lips(up,.010,(0,.0005,-.0022))
    out['mouthRollLower']=lips(down,.007,(0,.0035,.0016)); out['mouthShrugLower']=lips(down,.014,(0,-.0012,.0034))+push(0,1.592,.016,(0,0,.0030)); out['browInnerUp']=push(.013,1.7085,.013,(-.0008,-.0006,.0072))+push(.013,1.7085,.013,(-.0008,-.0006,.0072),-1)+push(0,1.735,.03,(0,-.0006,.0030),1,.014)
    out['cheekPuff']=sum(push(.044,1.632,.017,(.0062,-.0055,0),s) for s in (1,-1))+push(0,1.632,.03,(0,-.0012,0),1,.008)
    for name,s in (('Left',1),('Right',-1)):
        own_=side_(x,s)[:,None]; l=lambda u,d_: (lid(u,1,d_,1) if s>0 else lid(1,u,1,d_)); cx,cz=CORNER; one=lambda *q: push(*q[:4],s,*q[4:])
        out['eyeBlink'+name]=l(0.,.80)+one(.031,1.7075,.012,(0,0,-.0012)); out['eyeWide'+name]=l(1.34,1.14)+one(.031,1.7080,.013,(0,0,.0016)); out['eyeLookDown'+name]=l(.52,.80); out['eyeLookUp'+name]=l(1.16,.93)
        out['eyeSquint'+name]=l(.72,.38)+one(.034,1.6760,.012,(0,-.0008,.0022)); out['cheekSquint'+name]=l(1,.72)+one(.036,1.6690,.015,(.0004,-.0022,.0048))
        out['browDown'+name]=one(.014,1.7085,.012,(-.0026,-.0014,-.0052))+one(.036,1.7085,.014,(-.0008,-.0006,-.0032)); out['browOuterUp'+name]=one(.043,1.7095,.014,(0,-.0004,.0068))+one(.040,1.730,.02,(0,0,.0022))
        out['noseSneer'+name]=one(.0125,1.6535,.0085,(.0012,-.0006,.0040))+one(.017,1.6640,.009,(0,-.0014,.0026))+one(.011,1.7050,.009,(-.0014,-.0006,-.0030))+own_*lips(up,.006,(0,0,.0016))
        out['mouthSmile'+name]=one(cx,cz,.0145,(.0062,.0052,.0062))+one(.037,1.646,.015,(.0016,-.0032,.0030))+own_*lips(np.ones(len(P)),.006,(0,.0012,0)); out['mouthFrown'+name]=one(cx,cz,.0125,(.0010,.0010,-.0062)); out['mouthStretch'+name]=one(cx,cz,.0150,(.0072,.0046,-.0022)); out['mouthDimple'+name]=one(cx,cz,.0095,(.0024,.0042,.0004))
        out['mouthPress'+name]=own_*(lips(up,.0055,(0,.0012,-.0012))+lips(down,.0055,(0,.0012,.0015))); out['mouthUpperUp'+name]=own_*lips(up,.009,(0,-.0006,.0050)); out['mouthLowerDown'+name]=own_*lips(down,.009,(0,-.0004,-.0050))
    return out
