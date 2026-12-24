"""Makes the .partmesh models, the face and the daylight sky. The mage's spell book has its own two scripts: spellbook.py and spellpages.py.

    pip install numpy scikit-image fast-simplification opencv-python-headless
    python3 generate.py            (needs gcc or clang with OpenMP; tested on Linux)
"""
import os, subprocess, sys
from skimage.measure import marching_cubes
import fast_simplification as fs
here=os.path.dirname(os.path.abspath(__file__)); build=os.path.join(here,'build'); os.makedirs(build,exist_ok=True)
subprocess.check_call([os.environ.get('CC','gcc'),'-O3','-ffast-math','-fopenmp','-w','-shared','-fPIC','-DSUNAZ=-2.0f','-DSUNEL=.68f',os.path.join(here,'mage.c'),'-o',os.path.join(build,'parts.so'),'-lm'])
import numpy as np,ctypes,struct,cv2,math
out=os.path.join(here,'..','..','Assets','_Project','Art','')
Lb=ctypes.CDLL(os.path.join(build,'parts.so'));Lb.init();F=lambda a:a.ctypes.data_as(ctypes.POINTER(ctypes.c_float))
# part number: name, smallest corner, largest corner, detail in metres, triangle limit
PARTS={0:('Torso',(-.36,-.24,-.24),(.36,.24,.66),.0075,3600),1:('Head',(-.17,-.33,-.05),(.17,.17,.42),.0045,7000),2:('UpperArm',(-.1,-.1,-.1),(.1,.1,.4),.006,700),3:('Forearm',(-.09,-.09,-.07),(.09,.09,.40),.005,1100),4:('Thigh',(-.15,-.15,-.14),(.15,.15,.56),.0085,1000),5:('Shin',(-.13,-.13,-.12),(.13,.13,.53),.007,1200),6:('Boot',(-.09,-.07,-.05),(.09,.13,.30),.006,700),9:('Fist',(-.075,-.11,-.075),(.075,.075,.09),.0028,1500),20:('SwordRound',(-.055,-.20,-.55),(.055,.20,.12),.0021,0),21:('SwordSlim',(-.055,-.20,-.55),(.055,.20,.12),.0021,0),22:('SwordWinged',(-.055,-.20,-.55),(.055,.20,.12),.0021,0),23:('SwordCrown',(-.055,-.20,-.55),(.055,.20,.12),.0021,0),24:('SwordCross',(-.055,-.20,-.55),(.055,.20,.12),.0021,0),8:('Sandbag',(-.42,-.42,-.05),(.42,.42,1.52),.014,2600),
10:('PillarTallA',(-1.1,-.1,-1.1),(1.1,7.6,1.1),.045,3000),11:('PillarTallB',(-1.1,-.1,-1.1),(1.1,7.6,1.1),.045,3000),12:('PillarBrokenA',(-1.1,-.1,-1.1),(1.1,4.2,1.1),.04,2200),13:('PillarBrokenB',(-1.1,-.1,-1.1),(1.1,5.4,1.1),.04,2400),14:('WallTall',(-1.8,-.3,-.7),(1.8,2.3,.7),.04,900),15:('WallLow',(-1.8,-.3,-.7),(1.8,1.8,.7),.04,700),16:('Rubble',(-.45,-.4,-.4),(.45,.4,.4),.03,140)}
MAGE={2:('MageHand',(-.085,-.045,-.085),(.055,.035,.185),.00125,8000),3:('MageSleeve',(-.12,-.15,-.72),(.12,.13,.02),.0027,30000),5:('Spirit',(-.24,-.02,-.33),(.24,.56,.24),.0085,1600),6:('Mage',(-.55,-.12,-.55),(.55,1.80,.75),.0085,6500)}
CRISP=('MageHand','MageSleeve','Mage','Spirit','Torso','Head','UpperArm','Forearm','Fist','Thigh','Shin','Boot','SwordRound','SwordSlim','SwordWinged','SwordCrown','SwordCross','Sandbag') # colours get clean edges, so these need far fewer triangles
def look(attr,k,p):
    p=np.ascontiguousarray(p,'f4');N=np.empty_like(p);A=np.empty((len(p),6),'f4');attr(k,len(p),F(p),F(N),F(A));return N,A
def crisp(v,f,at,rounds=3):
    """Cuts triangles along the lines where the colour changes, then gives every triangle one flat colour."""
    v=v.astype('f8');tint=lambda p:(np.round(at(p)[1]*255).astype('i8')*[1,256,65536,1<<24,1<<32,1<<40]).sum(1)
    for r in range(rounds):
        e=np.sort(np.stack([f[:,[0,1]],f[:,[1,2]],f[:,[2,0]]],1).reshape(-1,2),1);u,inv=np.unique(e,axis=0,return_inverse=True);inv=inv.reshape(-1,3)
        a,b=v[u[:,0]],v[u[:,1]];ts=np.linspace(.04,.96,8);c=np.stack([tint(a+(b-a)*t) for t in ts],1);d=c[:,1:]!=c[:,:-1];cut=d.any(1);i=d.argmax(1)
        lo,hi=ts[i],ts[i+1];first=c[np.arange(len(u)),i]
        for _ in range(8): m=(lo+hi)/2;same=tint(a+(b-a)*m[:,None])==first;lo=np.where(same,m,lo);hi=np.where(same,hi,m)
        new=np.full(len(u),-1,'i8');new[cut]=len(v)+np.arange(cut.sum());v=np.vstack([v,(a+(b-a)*hi[:,None])[cut]]);w=new[inv];out=[f[(w<0).all(1)]]
        for q in range(3): # one, two or three cut sides
            A,B,C,x,y,z=f[:,q],f[:,(q+1)%3],f[:,(q+2)%3],w[:,q],w[:,(q+1)%3],w[:,(q+2)%3]
            m=(x>=0)&(y<0)&(z<0);out+=[np.stack([A,x,C],1)[m],np.stack([x,B,C],1)[m]]
            m=(x>=0)&(y>=0)&(z<0);out+=[np.stack([x,B,y],1)[m],np.stack([A,x,y],1)[m],np.stack([A,y,C],1)[m]]
            if q==0: m=(x>=0)&(y>=0)&(z>=0);out+=[np.stack(t,1)[m] for t in ((A,x,z),(x,B,y),(z,y,C),(x,y,z))]
        f=np.vstack(out)
    area=np.linalg.norm(np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]]),axis=1);f=f[area>1e-10];mid=v[f].mean(1);c=tint(mid);_,c=np.unique(c,return_inverse=True)
    key=f*(c.max()+1)+c[:,None];keep,first,inv=np.unique(key.ravel(),return_index=True,return_inverse=True);v=v[f.ravel()[first]].astype('f4');paint=at(mid)[1][first//3]
    return v,at(v)[0],paint.astype('f4'),inv.reshape(-1,3)
P={}
JOBS=[(k,v,Lb.grid,Lb.attr) for k,v in PARTS.items()]+[(k,v,Lb.mgrid,Lb.mattr) for k,v in MAGE.items()]
if len(sys.argv)>1: JOBS=[j for j in JOBS if j[1][0] in sys.argv[1:]] # name models to make only those
for k,(n,a,b,s,most),grid,attr in JOBS:
    a=np.array(a,'f4');b=np.array(b,'f4');d=np.ceil((b-a)/s).astype(int)+1;g=np.empty(d,'f4');grid(k,F(a),ctypes.c_float(s),*map(int,d),F(g))
    v,f,_,_=marching_cubes(g,0,spacing=(s,)*3);v=(v+a).astype('f4')
    if n.startswith('Sword'): # straight-sided and thin: collapse only what makes no visible difference
        v,f=fs.simplify(v,f.astype('i4'),target_count=5200,agg=3,lossless=False)
    elif most and len(f)>most: v,f=fs.simplify(v,f.astype('i4'),target_count=most)
    v=np.ascontiguousarray(v,'f4');N=np.empty_like(v);A=np.empty((len(v),6),'f4');attr(k,len(v),F(v),F(N),F(A))
    if n in CRISP: v,N,A,f=crisp(v,f.astype('i8'),lambda p:look(attr,k,p))
    flip=(np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]])*N[f].mean(1)).sum(1)<0;f=f.copy();f[flip]=f[flip][:,::-1];P[n]=(v,N,A,f.astype('u4'))
# ---- Blades ---- straight, two edges, the same on both sides, made of flat facets
ramp=lambda a,b,x:(lambda t:t*t*(3-2*t))(min(1,max(0,(x-a)/(b-a))))
BLADES={ # half width at each height, tip, length of the point, half width of the groove, where the groove ends, thickness
'SwordRound':(lambda z:.058-.013*z,1.20,.21,.013,.78,.015),
'SwordSlim':(lambda z:.027 if z<.12 else .037-.008*z,1.21,.16,.008,.80,.013),
'SwordWinged':(lambda z:.052-.020*ramp(0,.10,z) if z<.10 else .032+.038*ramp(.10,.285,z) if z<.285 else .070-.022*min(1,(z-.285)/.03)-.012*max(0,z-.315),1.24,.24,.012,.90,.015),
'SwordCrown':(lambda z:.050 if z<.025 else .068-.034*z,1.21,.14,.014,.55,.015),
'SwordCross':(lambda z:.043-.010*z,1.20,.14,.010,.76,.014)}
def blade(n):
    width,tip,point,groove,end,thick=BLADES[n];lit=np.array([242,247,255])/255;dark=np.array([157,178,224])/255
    breaks={'SwordSlim':[.119,.121],'SwordWinged':[.10,.14,.18,.22,.255,.284,.286,.315],'SwordCrown':[.024,.026]}.get(n,[])
    zs=sorted(set(list(np.linspace(-.04,.30,15))+list(np.linspace(.30,tip-point,8))+[end-.10,end,tip-point,tip-point*.5,tip-.004]+breaks));rows=[]
    for z in zs:
        w=width(max(z,0))*min(1,max(.02,(tip-z)/point)**.9);t=thick*min(1,w/.030);f=max(1e-5,groove*min(1,max(0,(end-z)/.10)));e=min(.012,w*.45);f=min(f,w*.4);k=t*(1-.62*min(1,f/groove))
        rows.append([(-w,0),(-w+e,t*.62),(-f,t),(-f*.55,k),(f*.55,k),(f,t),(w-e,t*.62),(w,0)])
    paint=[(1.0,1.22),(.90,1.0),(.66,.70),(.72,.76),(.66,.70),(.90,1.0),(1.0,1.22)];V=[];N=[];A=[]
    for side in (1,-1):
        for i in range(len(zs)-1):
            for j in range(7):
                a,b=rows[i][j],rows[i][j+1];c,d=rows[i+1][j],rows[i+1][j+1];q=[np.array([side*p[1],p[0],z]) for p,z in ((a,zs[i]),(b,zs[i]),(c,zs[i+1]),(d,zs[i+1]))]
                L=np.minimum(lit*paint[j][0] if paint[j][0]<1 else np.ones(3),1);K=np.minimum(dark*paint[j][1],1)
                for tri in ((0,1,2),(1,3,2)):
                    P0,P1,P2=(q[x] for x in tri);m=np.cross(P1-P0,P2-P0);l=np.linalg.norm(m)
                    if l<1e-9: continue
                    m/=l
                    if m[0]*side<0: P1,P2=P2,P1;m=-m
                    V+=[P0,P1,P2];N+=[m]*3;A+=[np.concatenate([L,K])]*3
    return np.array(V,'f4'),np.array(N,'f4'),np.array(A,'f4'),np.arange(len(V)).reshape(-1,3).astype('u4')
for n in BLADES:
    if n not in P: continue
    v,N,A,T=P[n];v2,N2,A2,T2=blade(n);P[n]=(np.vstack([v,v2]),np.vstack([N,N2]),np.vstack([A,A2]),np.vstack([T,T2+len(v)]))
C=lambda h:np.array([(h>>16)&255,(h>>8)&255,h&255],'f4')/255
def save(n,v,N,A,T,uv=None,mask=None):
    k=len(v);d=np.zeros(k,np.dtype([('p','<f4',3),('n','<i2',3),('c','u1',6),('u','<u2',2),('m','u1')]))
    N=N/np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-9)
    d['p']=v;d['n']=np.round(N*32767);d['c']=np.round(np.clip(A,0,1)*255)
    if uv is not None:d['u']=np.round(np.clip(uv,0,1)*65535);d['m']=mask*255
    open(out+f'Models/{n}.partmesh','wb').write(b'PTM1'+struct.pack('<ii',k,T.size)+d.tobytes()+T.astype('<i4').tobytes())
skin=C(0xFFD0A6)
for n,(v,N,A,T) in P.items():
    if n=='Head':
        h=np.stack([v[:,0],v[:,2]-.135,v[:,1]],1);uv=h[:,:2]/.26+.5;m=(np.abs(A[:,:3]-skin).max(1)<.01)&(h[:,2]>.02);save(n,v,N,A,T,uv,m)
    else: save(n,v,N,A,T)
if len(sys.argv)>1: print('done'); sys.exit()
# banner: hangs down from y=0, faces +z
L,S={'t':C(0x2CCBC0)*.82,'g':C(0xFFD070),'w':C(0xFFFBF2)},{'t':C(0x1B84A0),'g':C(0xC27B50),'w':C(0xB3B4DC)}
nx,ny=7,27;V=[]
for j in range(ny):
    for i in range(nx): x=(i/(nx-1)-.5)*.62;V.append((x,(-2.6+.533*abs(x))*j/(ny-1),0))
def cloth(p): # what colour the banner is at each point
    x,y=np.abs(p[:,0]),p[:,1];bot=-2.6+.533*x;cy=y+1.15;q=np.hypot(x,cy);k=np.where((x>.255)&(x<.280)|(y<bot+.05),1,0);k=np.where((q>.135)&(q<.17)|(x<.016)&(np.abs(cy)<.40)|(np.abs(cy+.02)<.014)&(x<.09),2,k)
    return np.tile(np.array([[0,0,1]],'f4'),(len(p),1)),np.array([np.concatenate([L[c],S[c]]) for c in 'tgw'],'f4')[k]
T=[]
for j in range(ny-1):
    for i in range(nx-1):
        a=j*nx+i;T+=[(a,a+nx,a+1),(a+1,a+nx,a+nx+1)]
V,_,A,T=crisp(np.array(V,'f4'),np.array(T),cloth,5);n=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]])[:,2]<0;T[n]=T[n][:,::-1]
k=len(V);save('Banner',np.vstack([V,V-[0,0,.004]]),np.vstack([np.tile([0,0,1.],(k,1)),np.tile([0,0,-1.],(k,1))]),np.vstack([A,A]),np.vstack([T,T[:,::-1]+k]))
a=np.linspace(0,2*np.pi,11);ring=np.stack([np.cos(a),np.sin(a),0*a],1);V=np.vstack([ring*.028,ring*.028+[0,0,1]]);T=[]
for i in range(10):T+=[(i,i+1,i+11),(i+1,i+12,i+11)]
T=np.array(T);c=np.cross(V[T[0][1]]-V[T[0][0]],V[T[0][2]]-V[T[0][0]])
if c@ring[0]<0:T=T[:,::-1]
save('Rope',V.astype('f4'),np.vstack([ring,ring]),np.tile(np.concatenate([C(0xB98A5C),C(0x6E4A50)]),(22,1)),T)
b=lambda a:a.ctypes.data_as(ctypes.c_void_p);f=ctypes.c_float
face=np.empty((1024,1024,4),'u1');Lb.facetex(1024,b(face));
# spread colour under transparent pixels so edges stay clean
m=(face[...,3]==0).astype('u1');rgb=cv2.inpaint(cv2.dilate(face[...,:3],np.ones((9,9))),cv2.erode(m,np.ones((9,9)))*0,3,cv2.INPAINT_NS);rgb[face[...,3]>0]=face[...,:3][face[...,3]>0]
cv2.imwrite(out+'Textures/Face_Swordsman.png',np.dstack([rgb[...,::-1],face[...,3]])[::-1])
W,H=4096,1152;s=np.empty((H,W,3),'u1');Lb.skytex(W,H,f(-.2),f(math.pi/2),b(s));cv2.imwrite(out+'Textures/Sky_Daylight.png',s[::-1,:,::-1])
print('done')
