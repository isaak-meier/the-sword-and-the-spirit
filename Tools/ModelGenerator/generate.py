"""Makes the .partmesh models, the face and the daylight sky.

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
PARTS={0:('Torso',(-.36,-.24,-.24),(.36,.24,.66),.0075,0),1:('Head',(-.17,-.33,-.05),(.17,.17,.42),.0045,0),2:('UpperArm',(-.1,-.1,-.1),(.1,.1,.4),.006,0),3:('Forearm',(-.09,-.09,-.07),(.09,.09,.40),.005,0),4:('Thigh',(-.15,-.15,-.14),(.15,.15,.56),.0085,0),5:('Shin',(-.13,-.13,-.12),(.13,.13,.53),.007,0),6:('Boot',(-.09,-.07,-.05),(.09,.13,.30),.006,0),7:('Sword',(-.05,-.10,-.36),(.05,.14,1.26),.004,0),8:('Sandbag',(-.42,-.42,-.05),(.42,.42,1.52),.014,0),
10:('PillarTallA',(-1.1,-.1,-1.1),(1.1,7.6,1.1),.045,9000),11:('PillarTallB',(-1.1,-.1,-1.1),(1.1,7.6,1.1),.045,9000),12:('PillarBrokenA',(-1.1,-.1,-1.1),(1.1,4.2,1.1),.04,6000),13:('PillarBrokenB',(-1.1,-.1,-1.1),(1.1,5.4,1.1),.04,6500),14:('WallTall',(-1.8,-.3,-.7),(1.8,2.3,.7),.04,3500),15:('WallLow',(-1.8,-.3,-.7),(1.8,1.8,.7),.04,3000),16:('Rubble',(-.45,-.4,-.4),(.45,.4,.4),.03,500)}
MAGE={0:('MageFinger',(-.014,-.014,-.014),(.014,.014,.048),.0011,900),1:('MageFingertip',(-.014,-.014,-.014),(.014,.014,.036),.0010,900),2:('MagePalm',(-.055,-.04,-.062),(.055,.04,.110),.0021,5000),3:('MageSleeve',(-.14,-.20,-.42),(.14,.14,.03),.0032,16000),4:('SpellBook',(-.205,-.055,-.165),(.205,.055,.165),.0021,60000),5:('Spirit',(-.24,-.02,-.33),(.24,.56,.24),.0085,7000),6:('Mage',(-.55,-.12,-.55),(.55,1.80,.75),.0085,42000)}
P={}
JOBS=[(k,v,Lb.grid,Lb.attr) for k,v in PARTS.items()]+[(k,v,Lb.mgrid,Lb.mattr) for k,v in MAGE.items()]
if len(sys.argv)>1: JOBS=[j for j in JOBS if j[1][0] in sys.argv[1:]] # name models to make only those
for k,(n,a,b,s,most),grid,attr in JOBS:
    a=np.array(a,'f4');b=np.array(b,'f4');d=np.ceil((b-a)/s).astype(int)+1;g=np.empty(d,'f4');grid(k,F(a),ctypes.c_float(s),*map(int,d),F(g))
    v,f,_,_=marching_cubes(g,0,spacing=(s,)*3);v=(v+a).astype('f4')
    if most and len(f)>most: v,f=fs.simplify(v,f.astype('i4'),target_count=most)
    v=np.ascontiguousarray(v,'f4');N=np.empty_like(v);A=np.empty((len(v),6),'f4');attr(k,len(v),F(v),F(N),F(A))
    flip=(np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]])*N[f].mean(1)).sum(1)<0;f=f.copy();f[flip]=f[flip][:,::-1];P[n]=(v,N,A,f.astype('u4'))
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
nx,ny=61,221;V=[];A=[]
for j in range(ny):
    for i in range(nx):
        x=(i/(nx-1)-.5)*.62;bot=-2.6+.533*abs(x);y=bot*j/(ny-1);cx,cy=x,y+1.15;q=math.hypot(cx,cy);k='t'
        if .255<abs(x)<.280:k='g'
        if y<bot+.05:k='g'
        if .135<q<.17 or(abs(x)<.016 and abs(cy)<.40) or(abs(cy+.02)<.014 and abs(x)<.09):k='w'
        V.append((x,y,0));A.append(np.concatenate([L[k],S[k]]))
V=np.array(V,'f4');A=np.array(A,'f4');T=[]
for j in range(ny-1):
    for i in range(nx-1):
        a=j*nx+i;T+=[(a,a+nx,a+1),(a+1,a+nx,a+nx+1)]
T=np.array(T);n=np.cross(V[T[0][1]]-V[T[0][0]],V[T[0][2]]-V[T[0][0]]);
if n[2]<0:T=T[:,::-1]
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
