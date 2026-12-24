"""Makes the mage's spell book: SpellBook.partmesh (covers, clasps, ribbons and the thick block of pages) and SpellPage.partmesh (one loose sheet,
lying flat; MageView.cs bends it). What is written on the sheets comes from spellpages.py.

    pip install numpy
    python3 spellbook.py
"""
import math, os, struct, numpy as np
here=os.path.dirname(os.path.abspath(__file__)); out=os.environ.get('OUT') or os.path.join(here,'..','..','Assets','_Project','Art','Models')
C=lambda h:np.array([h>>16&255,h>>8&255,h&255])/255
PAPER,OLD,SCORCH=(C(0xF7E3BC),C(0xB58F8E)),(C(0xE3BC86),C(0x96706F)),(C(0x8A5230),C(0x542F3A))
LEATHER,WORN,GOLD,GEM,VIOLET=(C(0x7A4630),C(0x43233A)),(C(0xA0653F),C(0x5E3440)),(C(0xFFD070),C(0xB87448)),(C(0x5FE8D2),C(0x2A93A8)),(C(0x7B52C8),C(0x41308A))
TILT=.16; c,s=math.cos(math.asin(TILT)),TILT
W,D=.160,.113        # a sheet: from the spine outwards, and half its height
START=(0.,-.008)     # where the sheets are sewn in

# The way a sheet runs when the book lies open: steep out of the spine, then almost flat. Must match Resting() in MageView.cs
def angle(u): return 8+58*math.exp(-u/.020)
def rest(n=65):
    p=[START]; 
    for i in range(n-1): a=math.radians(angle((i+.5)/(n-1)*W)); p.append((p[-1][0]+math.cos(a)*W/(n-1),p[-1][1]+math.sin(a)*W/(n-1)))
    return np.array(p)
REST=rest()
def top(u): t=np.clip(u/W,0,1.2)*(len(REST)-1); i=int(min(t,len(REST)-2)); return REST[i]+(REST[i+1]-REST[i])*(t-i)
def board(u,h): return np.array([u*c-h*s,u*s+h*c-.0215]) # a place on the cover: outwards from the spine, and up from its inner face
class Noise:
    def __init__(s,seed): s.v=np.random.RandomState(seed).rand(512)*2-1
    def __call__(s,x): i=math.floor(x); f=x-i; f=f*f*(3-2*f); return s.v[i%512]*(1-f)+s.v[(i+1)%512]*f

V,N,A,T,UV,M=[],[],[],[],[],[]
def clear(): [x.clear() for x in(V,N,A,T,UV,M)]
def grid(P,colour,flip=False,uv=None,mask=0):
    "A sheet of points, rows by columns, with its own smooth normals"
    P=np.asarray(P,float); r,k=P.shape[:2]; du,dv=np.gradient(P,axis=0),np.gradient(P,axis=1); n=np.cross(du,dv); n/=np.maximum(np.linalg.norm(n,axis=2,keepdims=True),1e-9); n*=-1 if flip else 1; b=len(V)
    for i in range(r):
        for j in range(k): V.append(P[i,j]); N.append(n[i,j]); L=colour(i,j) if callable(colour) else colour; A.append(np.concatenate(L)); UV.append(uv[i][j] if uv is not None else (0,0)); M.append(mask)
    for i in range(r-1):
        for j in range(k-1):
            a=b+i*k+j; T.extend([(a,a+k,a+1),(a+1,a+k,a+k+1)])
def solid(rings,colour,caps=True):
    "Rings of points joined into a skin, each facet flat"
    R=[np.asarray(r,float) for r in rings]; k=len(R[0]); mid=np.mean([r.mean(0) for r in R],axis=0)
    def face(q,ref):
        n=np.cross(q[1]-q[0],q[2]-q[0]); l=np.linalg.norm(n)
        if l<1e-12: return
        n/=l
        if np.dot(n,q.mean(0)-ref)<0: q=q[::-1]; n=-n
        b=len(V); L=np.concatenate(colour)
        for p in q: V.append(p);N.append(n);A.append(L);UV.append((0,0));M.append(0)
        T.extend([(b,b+i,b+i+1) for i in range(1,len(q)-1)])
    for a,b in zip(R,R[1:]):
        for i in range(k): j=(i+1)%k; face(np.array([a[i],a[j],b[j],b[i]]),(a.mean(0)+b.mean(0))/2)
    if caps: face(R[0],mid); face(R[-1],mid)
def slab(corners,h0,h1,bevel,colour,side):
    "A flat plate on a cover. corners = outline as (outwards, along)"
    q=np.array(corners,float); m=q.mean(0); inn=m+(q-m)*(1-bevel/np.maximum(np.linalg.norm(q-m,axis=1,keepdims=True),1e-6)); at=lambda P,h:[(lambda b:(side*b[0],b[1],z))(board(u,h)) for u,z in P]
    solid([at(inn,h0),at(q,h0+bevel*(1 if h1>h0 else -1)),at(q,h1-bevel*(1 if h1>h0 else -1)),at(inn,h1)],colour)
def plate(outline,h0,h1,colour,side):
    "The same for an outline that bends inwards, as long as its first corner sees all the others"
    at=lambda h:np.array([(lambda b:(side*b[0],b[1],z))(board(u,h)) for u,z in outline]); L,H=at(h0),at(h1); up=np.array([-side*s,c,0]); k=len(outline)
    def face(q,n):
        n=np.asarray(n,float); n/=np.linalg.norm(n); b=len(V)
        for p in q: V.append(p);N.append(n);A.append(np.concatenate(colour));UV.append((0,0));M.append(0)
        T.extend([(b,b+i,b+i+1) for i in range(1,len(q)-1)])
    for i in range(1,k-1): face([H[0],H[i],H[i+1]],up); face([L[0],L[i],L[i+1]],-up)
    turn=sum((outline[i][0]*outline[(i+1)%k][1]-outline[(i+1)%k][0]*outline[i][1]) for i in range(k))
    for i in range(k):
        j=(i+1)%k; du,dz=outline[j][0]-outline[i][0],outline[j][1]-outline[i][1]
        if abs(du)+abs(dz)<1e-6: continue
        o=(dz,-du) if turn>0 else (-dz,du); face([L[i],L[j],H[j],H[i]],np.array([side*o[0]*c,o[0]*s,o[1]]))
def tube(points,r,colour,k=8):
    P=np.asarray(points,float); R=[]
    for i,p in enumerate(P):
        d=P[min(i+1,len(P)-1)]-P[max(i-1,0)]; d/=np.linalg.norm(d); a=np.cross(d,[0,1,0] if abs(d[1])<.9 else [1,0,0]); a/=np.linalg.norm(a); b=np.cross(d,a); q=r[i] if hasattr(r,'__len__') else r
        R.append([p+a*q*math.cos(t)+b*q*math.sin(t) for t in[2*math.pi*j/k for j in range(k)]])
    solid(R,colour)
def save(name):
    v,n,a,t,uv,m=map(np.array,(V,N,A,T,UV,M)); flip=(np.cross(v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]])*n[t].mean(1)).sum(1)<0; t[flip]=t[flip][:,::-1]
    d=np.zeros(len(v),np.dtype([('p','<f4',3),('n','<i2',3),('c','u1',6),('u','<u2',2),('m','u1')])); d['p']=v; d['n']=np.round(n*32767); d['c']=np.round(np.clip(a,0,1)*255); d['u']=np.round(np.clip(uv,0,1)*65535); d['m']=m*255
    open(os.path.join(out,name+'.partmesh'),'wb').write(b'PTM1'+struct.pack('<ii',len(v),t.size)+d.tobytes()+t.astype('<i4').tobytes()); print(name,len(v),'points',len(t),'triangles')

# ---- The book ----
def mix(a,b,t): return tuple(x*(1-t)+y*t for x,y in zip(a,b))
def ragged(seed): # how far each edge of a sheet has crumbled: outer, top, bottom
    n=Noise(seed); return lambda x,k:.0016*n(x*160+k*70)+.0022*n(x*52+k*31+9)+.0010*n(x*420+k*17)
clear()
for side in(1,-1):
    # the board, its worn rim and a raised frame pressed into the leather
    X,Z=.181,.130; slab([(.004,-Z),(X,-Z),(X,Z),(.004,Z)],0,-.0085,.0022,LEATHER,side); slab([(X-.004,-Z-.0012),(X+.0012,-Z-.0012),(X+.0012,Z+.0012),(X-.004,Z+.0012)],-.0012,-.0073,.0012,WORN,side)
    for e in(1,-1): slab([(.012,e*(Z-.003)),(X,e*(Z-.003)),(X,e*(Z+.0012)),(.012,e*(Z+.0012))],-.0012,-.0073,.0012,WORN,side)
    # gold corners with a scooped inner edge and a stud
    for e in(1,-1):
        o=.0024; arc=[(X-.040+.026*math.sin(a),e*(Z-.040+.026*math.cos(a))) for a in np.linspace(0,math.pi/2,7)]; hook=[(X+o,e*(Z+o)),(X-.043,e*(Z+o))]+arc[:0]+[(X-.040,e*(Z-.012))]+[(X-.012-.028*(1-math.sin(a)),e*(Z-.012-.028*(1-math.cos(a)))) for a in np.linspace(0,math.pi/2,6)]+[(X-.012,e*(Z-.040)),(X+o,e*(Z-.043))]
        plate(hook,-.0103,.0017,GOLD,side)
        b=board(X-.010,.0020); tube([(side*(b[0]),b[1],e*(Z-.010)),(side*(b[0]-.002*s),b[1]+.0030,e*(Z-.010))],[.0050,.0026],GOLD,7)
    # the block: many sheets, none of them the same size
    LAYERS=11
    for l in range(LAYERS):
        f=.05+.95*(l/(LAYERS-1)); last=l==LAYERS-1; g=ragged(20+l*3+(side>0)); r=np.random.RandomState(l*2+(side>0)); wu,wz=W+r.uniform(-.0065,.0030)*(not last)-.002*last,D+r.uniform(-.0050,.0030)*(not last)-.001*last; dz=r.uniform(-.0022,.0022)*(not last)
        def at(u,z,drop=0.):
            lo=board(max(u,.004),.0004); hi=top(min(u,W*1.06)); k=max(0.,f-drop/ .030); p=lo+(hi-lo)*k; warp=.0011*math.sin(z*37+l*2.1)*(u/W)**2*(0 if last else 1); return (side*p[0],p[1]+warp,z+dz)
        tone=mix(PAPER,OLD,r.uniform(.15,.75))
        # outline: outer edge from bottom to top, plus both short edges
        nz,nu=64,40; band=[0,.0012,.0045,.012] ; shade=[1.,.55,.12,0.]
        for edge in range(3):
            P=[]; cnt=nz if edge==0 else nu
            for i in range(cnt+1):
                t=i/cnt; row=[]
                for d in [None]+band:
                    q=0 if d is None else d
                    if edge==0: z=-wz+2*wz*t; e=g(z,0); zz=np.clip(z,-wz+q+g(wu,2)*0,wz-q); row.append(at(wu+e-q,zz,.0052 if d is None else 0))
                    else: k=1 if edge==1 else -1; u=.003+(wu-.003)*t; e=g(u,edge); row.append(at(u if u<wu-q else wu-q+g(k*wz,0)*(1-q/.012),k*(wz+e-q),.0052 if d is None else 0))
                P.append(row)
            col=lambda i,j,tone=tone:[mix(tone,SCORCH,.62),mix(tone,SCORCH,.90),mix(tone,SCORCH,.45),mix(tone,SCORCH,.10),tone][j]
            before=len(T); grid(P,col); 
            # face up and outwards
            for q in range(before,len(T)):
                a,b,e_=T[q]; n=np.mean([N[a],N[b],N[e_]],axis=0)
            idx=range(len(V)-(cnt+1)*5,len(V))
            for q in idx:
                n=N[q]; o=np.array([side*.5,1.,0]) if edge==0 else np.array([0,1.,(.5 if edge==1 else -.5)])
                if np.dot(n,o)<0: N[q]=-n
# the spine: a round leather back with gold bands, and a cap at each end where the sheets are sewn
arc=lambda r,z,y=-.0215:[(r*1.05*math.sin(a),y-.002-r*.62*math.cos(a),z) for a in np.linspace(-1.75,1.75,11)]
for a,b,r,col in[(-.131,.131,.0165,LEATHER)]+[(z-.004,z+.004,.0185,GOLD) for z in(-.118,-.062,0,.062,.118)]: solid([arc(r-.001,a),arc(r,a+.001),arc(r,b-.001),arc(r-.001,b)],col)
for e in(1,-1): tube([(0,-.0215,e*.124),(0,-.0205,e*.131),(0,-.0205,e*.1335)],[.0095,.0115,.0085],GOLD,10); tube([(0,-.0205,e*.1330),(0,-.0205,e*.1352)],[.0058,.0040],VIOLET,8)
# clasp on the outer edge: an eye-shaped plate, a ring and a stone
for side in(1,-1):
    U=.183; slab([(U-.020,0),(U-.010,.013),(U+.006,.0075),(U+.012,0),(U+.006,-.0075),(U-.010,-.013)],.0018,-.0102,.0010,GOLD,side); b=board(U-.004,.0018); tube([(side*b[0],b[1],0),(side*(b[0]-.0006),b[1]+.0036,0)],[.0052,.0030],GEM,8)
# two ribbons, sewn into the spine, that hang over the lower edge. Each ends in a small gold star
def ribbon(x0,x1,length,colour,seed,wide=.0085):
    n=Noise(seed); P=[]; steps=22; p=np.array([x0,.001,-.100]); path=[p.copy()]
    for i in range(steps):
        t=(i+1)/steps; a=math.radians(-4-58*min(1,max(0,(t-.10)/.45))**1.2+9*n(t*3)); p=p+np.array([(x1-x0)/steps,math.sin(a)*length/steps,-math.cos(a)*length/steps]); path.append(p.copy())
    path=np.array(path); 
    for lift in(1,-1):
        rows=[]
        for i,q in enumerate(path):
            d=path[min(i+1,steps)]-path[max(i-1,0)]; d/=np.linalg.norm(d); roll=.22*math.sin(i*.30+seed); across=np.array([math.cos(roll),math.sin(roll)*.6,0]); up=np.cross(d,across); up/=np.linalg.norm(up); up*=1 if up[1]>=0 or up[2]<0 else -1
            rows.append([q+across*wide*k+up*(.0004*lift) for k in(-1,-.72,-.70,.70,.72,1)])
        grid(rows,lambda i,j:mix(colour,GOLD,.85) if j in(1,4) else colour,flip=False); k=len(rows)*6
        for q in range(len(V)-k,len(V)):
            ref=np.array([0,1.,-.6])*lift
            if np.dot(N[q],ref)<0: N[q]=-N[q]
    e=path[-1]; d=path[-1]-path[-2]; d/=np.linalg.norm(d); f=np.cross([1,0,0],d); f/=np.linalg.norm(f); m=e+d*.010
    star=[m+(.0135 if i%2==0 else .0060)*(d*math.cos(math.pi*i/5)+np.array([1,0,0])*math.sin(math.pi*i/5)) for i in range(10)]
    for i in range(10): solid([[m+f*.0028,star[i],star[(i+1)%10]],[m-f*.0028,star[i]-f*.0002,star[(i+1)%10]-f*.0002]],GOLD)
ribbon(.030,.052,.088,GEM,3); ribbon(-.066,-.092,.074,VIOLET,8,.0070)
save('SpellBook')

# ---- One sheet, lying flat: x = from the spine outwards (0..1), z = along the page (-1..1), y = +1 front, -1 back ----
clear(); g=ragged(5); nu,nz=16,28; us=[0,.03,.07,.12,.18]+list(np.linspace(.26,.93,nu-7))+[.965,.99,1.]
for face in(1,-1):
    rows=[]; uv=[]
    for i,u in enumerate(us):
        row=[]; tv=[]
        for j in range(nz+1):
            z=-1+2*j/nz; z=math.copysign(1-(1-abs(z))**1.25,z) # finer toward the edges
            e=g(z*D,0)/W*1.6*max(0,(u-.93)/.07); k=g(u*W,1 if z>0 else 2)/D*1.6*max(0,(abs(z)-.93)/.07); row.append((u+e-.008*(u>=1),face*.5,z+math.copysign(max(0,k)*-1+min(0,k),z) if abs(z)>.93 else z)); tv.append((min(1,max(0,u)),(z+1)/2))
        rows.append(row); uv.append(tv)
    grid(rows,PAPER,uv=uv,mask=1)
    for q in range(len(V)-len(us)*(nz+1),len(V)): N[q]=np.array([0,face,0.])
save('SpellPage')
