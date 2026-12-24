"""Draws what is written in the mage's spell book: SpellPages.png, eight pages in one picture.

    pip install cairocffi numpy opencv-python-headless
    needs the fonts "La Belle Aurore" and "Tangerine" installed (both SIL Open Font Licence, from Google Fonts)
    python3 spellpages.py

Top row: star left, star right, stone left, stone right. Bottom row: spirit left, spirit right, and two pages for the loose sheets.
"""
import cairocffi as cairo, math, numpy as np, cv2, os, random
W,H=166.,230.  # one page, in millimetres
SIZE=2048; CW,CH=SIZE//4,SIZE//2
INK=(.20,.12,.17); RED=(.52,.16,.14); HAND='La Belle Aurore'; TITLE='Tangerine'
here=os.path.dirname(os.path.abspath(__file__)); out=os.environ.get('OUT') or os.path.join(here,'..','..','Assets','_Project','Art','Textures')

class Page:
    def __init__(s,ctx,seed): s.c=ctx; s.r=random.Random(seed); s.pen(INK)
    def pen(s,rgb,a=.92): s.c.set_source_rgba(*rgb,a)
    def path(s,pts,w=.55,close=False,fill=False,shake=.18):
        "A line through these points, drawn by hand"
        c=s.c; q=[]
        for (x0,y0),(x1,y1) in zip(pts,pts[1:]+(pts[:1] if close else [])):
            n=max(1,int(math.hypot(x1-x0,y1-y0)/5)); q+=[(x0+(x1-x0)*i/n+s.r.gauss(0,shake),y0+(y1-y0)*i/n+s.r.gauss(0,shake)) for i in range(n)]
        if not close: q.append(pts[-1])
        c.move_to(*q[0]); [c.line_to(*p) for p in q[1:]]
        if close: c.close_path()
        c.set_line_join(cairo.LINE_JOIN_ROUND); c.set_line_cap(cairo.LINE_CAP_ROUND)
        if fill: c.fill_preserve()
        c.set_line_width(w); c.stroke()
    def ring(s,x,y,r,w=.55,a0=0,a1=360,n=60): s.path([(x+r*math.sin(math.radians(a0+(a1-a0)*i/n)),y-r*math.cos(math.radians(a0+(a1-a0)*i/n))) for i in range(n+1)],w,shake=.10)
    def text(s,t,x,y,size=9,font=HAND,align=.0,tilt=0):
        c=s.c; c.select_font_face(font); c.set_font_size(size); e=c.text_extents(t)[4]; c.save(); c.translate(x,y); c.rotate(math.radians(tilt)); c.move_to(-e*align,0); c.text_path(t); c.fill_preserve(); c.set_line_width(size*.022); c.stroke(); c.restore()
    def around(s,t,x,y,r,mid,size=7.5,inside=False):
        "Words that follow a circle. mid = where their middle is, in degrees clockwise from the top"
        c=s.c; c.select_font_face(HAND); c.set_font_size(size); ws=[c.text_extents(ch)[4] for ch in t]; low=inside; k=-1 if low else 1; a=math.radians(mid)-k*sum(ws)/2/r
        for ch,w in zip(t,ws):
            b=a+k*w/2/r; c.save(); c.translate(x+r*math.sin(b),y-r*math.cos(b)); c.rotate(b+(math.pi if low else 0)); c.move_to(-w/2,0); c.text_path(ch); c.fill_preserve(); c.set_line_width(size*.02); c.stroke(); c.restore(); a+=k*w/r
    def lines(s,words,x,y,wide,size=10,step=11.5,center=False):
        c=s.c; c.select_font_face(HAND); c.set_font_size(size); row=''
        def put(row,y): s.text(row,x+(wide/2 if center else s.r.uniform(-.6,.6)),y+s.r.uniform(-.5,.5),size,align=.5 if center else 0,tilt=s.r.uniform(-.7,.5))
        for w in words.split():
            if w=='|': put(row,y); row=''; y+=step*1.35; continue
            if c.text_extents(row+' '+w)[4]>wide: put(row,y); row=w; y+=step
            else: row=(row+' '+w).strip()
        put(row,y); return y+step
    def scribble(s,x,y,wide,rows,step=8.5,tall=2.3):
        "Writing nobody will ever read"
        for k in range(rows):
            X=x+s.r.uniform(-1,1); end=x+wide*(1 if k%4!=3 else s.r.uniform(.4,.8)); Y=y+k*step
            while X<end:
                w=s.r.uniform(6,17); pts=[]; n=int(w/1.1)
                for i in range(n): up=tall*(1.9 if s.r.random()<.14 else 1)*s.r.uniform(.5,1); pts+=[(X+i*1.1,Y-up if i%2 else Y+s.r.uniform(-.2,.5)+(tall if s.r.random()<.06 else 0))]
                s.path(pts,.42,shake=.12); X+=w+3
    def banner(s,t,y=24):
        w=43; f=lambda x:y-7*(1-(x/w)**2) # an arched ribbon
        X=[-w+i*2*w/16 for i in range(17)]; m=W/2
        s.path([(m+x,f(x)-9) for x in X]+[(m+x,f(x)+7) for x in X[::-1]],.6,True)
        for k in(-1,1): s.path([(m+k*w,y-5),(m+k*(w+17),y+1),(m+k*(w+11),y+6),(m+k*(w+18),y+13),(m+k*(w-9),y+11),(m+k*(w-9),f(w-9)+7)],.55); s.path([(m+k*w,y+7),(m+k*(w-9),y+11)],.5)
        s.text(t,m,y+1.5,21,TITLE,.5)
    def circle(s,labels,y=108,r=50):
        "The spell circle: a double ring, a six-pointed star and a word on every side"
        m=W/2; s.ring(m,y,r,.75); s.ring(m,y,r-1.6,.4); P=[(m+(r-2)*math.sin(math.radians(60*i+30)),y-(r-2)*math.cos(math.radians(60*i+30))) for i in range(6)]
        s.path([P[0],P[2],P[4]],.55,True); s.path([P[1],P[3],P[5]],.55,True); s.ring(m,y,21,.45)
        for q in P: s.ring(q[0],q[1],1.5,.6,n=12)
        for i,t in enumerate(labels): a=i*60; s.around(t,m,y,r+(2.2 if a<90 or a>270 else 7.6),a,8.4,inside=90<a<270)
    def frame(s):
        for d,w in((8,.5),(10,.3)): s.path([(d,d),(W-d,d),(W-d,H-d),(d,H-d)],w,True)
        for x,y,a,b in((8,8,1,1),(W-8,8,-1,1),(W-8,H-8,-1,-1),(8,H-8,1,-1)): s.curl(x+a*4,y+b*4,a,b)
    def curl(s,x,y,a,b,k=1.):
        for sw in(0,1):
            p=[(3+t*13-2.5*math.sin(t*3),1.0+5.5*math.sin(t*2.6)*t) for t in[i/14 for i in range(15)]]; s.path([(x+a*k*(q[1] if sw else q[0]),y+b*k*(q[0] if sw else q[1])) for q in p],.5,shake=.05)
    def star(s,x,y,r,n=5,w=.55,inner=.42,turn=0,fill=False): s.path([(x+(r if i%2==0 else r*inner)*math.sin(math.pi*i/n+turn),y-(r if i%2==0 else r*inner)*math.cos(math.pi*i/n+turn)) for i in range(2*n)],w,True,fill,shake=.08)
    def column(s,x,y,h,w=11,cut=None):
        "A column with a square top. y = its foot"
        s.path([(x-w*.75,y),(x+w*.75,y),(x+w*.68,y-4),(x-w*.68,y-4)],.55,True); top=y-h
        if cut: s.path([(x-w*.5,y-4),(x-w*.5,y-cut),(x+w*.5,y-cut-7),(x+w*.5,y-4)],.55); return
        for k in(-.5,.5): s.path([(x+k*w,y-4),(x+k*w*.94,top+7)],.55)
        for k in(-.2,.15): s.path([(x+k*w,y-9),(x+k*w,top+13)],.35)
        s.path([(x-w*.55,top+7),(x+w*.55,top+7),(x+w*.85,top+3),(x-w*.85,top+3)],.5,True); s.path([(x-w*.9,top+3),(x+w*.9,top+3),(x+w*.9,top-1),(x-w*.9,top-1)],.6,True)
    def imp(s,x,y,k=1.,look=1):
        "A small spirit: round, two ears, a curl for a tail"
        s.path([(x+k*13*math.sin(a),y-k*11*math.cos(a)) for a in[math.radians(i*12) for i in range(-1,3)]]+[(x+k*9,y-k*19),(x+k*12.4,y-k*4)]+[(x+k*13*math.sin(a),y-k*11*math.cos(a)) for a in[math.radians(100+i*20) for i in range(9)]]+[(x-k*12.4,y-k*4),(x-k*9,y-k*19),(x-k*4,y-k*10.4)],.6,True,shake=.05)
        for q in(-1,1): s.path([(x+k*(q*4.5+look),y-k*3.5),(x+k*(q*4.5+look),y+k*.5)],1.7*k,shake=0)
        s.path([(x-k*1.5+look,y+k*3),(x+look,y+k*4),(x+k*1.5+look,y+k*3)],.5,shake=0); s.path([(x-k*10+k*3*math.sin(t*4)-t*k*7,y+k*(6+t*8)) for t in[i/10 for i in range(11)]],.6,shake=.03)
    def seal(s,x,y,draw):
        s.pen(RED); s.ring(x,y,12,.8); s.ring(x,y,10,.4); draw(); s.pen(INK)

def star_left(p):
    p.banner('Stella'); p.circle(['cadit lux','de caelo','sine mora','unus ictus','manus aperta','ab alto']); m=W/2
    p.star(m,108,17,5,.75); p.star(m,108,8.5,5,.4,turn=math.pi/5); p.lines('Reach up and choose a star. | Throw it at him.',23,188,120,11,12,True)
def star_right(p):
    p.frame(); y=p.lines('Stars are heavy, and they do not like to be let go of. Point at the floor beneath his boots and he will do the rest.',19,30,130)
    x0,y0=112,y+43
    for i in range(7): p.path([(x0-14-i*2.2,y0-9-i*5.2),(x0-62+i*7,y0-46-i*.4)],.45)
    p.star(x0,y0,15,5,.75,turn=.35); p.star(x0,y0,7,5,.4,turn=.35+math.pi/5)
    P=[(26,y0-8),(39,y0+4),(35,y0+20),(55,y0+27),(70,y0+15),(86,y0+31)]; p.path(P,.3)
    for q in P: p.star(q[0],q[1],3,4,.5,.3,fill=True)
    p.lines('The middle of the ring hurts most. | Practise on the barrel. It holds no grudges.',19,y0+50,130)
def stone_left(p):
    p.banner('Lapis'); p.circle(['surge','e terra','stat firma','pugnus','donec caeditur','sub pedibus']); p.column(W/2,125,34,13)
    p.lines('Make a fist, turn it over, | and pull the ground up by its roots.',23,188,120,11,12,True)
def stone_right(p):
    p.frame(); y=p.lines('What you raise will stand until a sword disagrees with it. Set them close together and you have a wall.',19,30,130); f=y+62
    p.column(38,f,50); p.column(64,f,56); p.column(90,f,45,cut=19); p.path([(112,f),(146,f-6),(148,f-14),(113,f-9)],.55,True); p.path([(118,f-1),(121,f-10)],.35); p.path([(14,f),(152,f)],.35)
    p.lines('A square top will carry you. A broken one will not. | I have tested this twice.',19,f+20,130)
def spirit_left(p):
    p.banner('Spiritus'); p.circle(['veni','parve amice','dentibus','digito uno','circulus','et morde']); p.imp(W/2,110,1.05,0)
    p.lines('Draw a circle on the air with one finger. | Something small will notice.',20,188,126,11,12,True)
def spirit_right(p):
    p.frame(); y=p.lines('They are round, loyal and badly behaved. They will bite whoever you are cross with.',19,30,130)
    p.imp(42,y+25,1.0); p.imp(84,y+34,1.35,-1); p.imp(126,y+22,.9,-1); p.path([(20,y+56),(146,y+55)],.35)
    p.lines('Do not feed them biscuits. | They stay a little while and then wander off, as cats do.',19,y+75,130)
def sheet_a(p): # the heavens
    p.frame(); p.scribble(20,28,125,5); m,y=W/2,112
    for r in(9,19,29,40): p.ring(m,y,r,.5)
    for r,a in((9,40),(19,200),(29,310),(40,95),(40,245)): p.star(m+r*math.sin(math.radians(a)),y-r*math.cos(math.radians(a)),3.4,8,.4,.55,fill=True)
    p.path([(m-46,y+22),(m+46,y-22)],.3); p.scribble(20,172,125,5)
def sheet_b(p): # leaves and moons
    p.frame(); p.scribble(20,28,125,4); base=[(38+t*8*math.sin(t*2),158-t*92) for t in[i/12 for i in range(13)]]; p.path(base,.7,shake=.05)
    for i in range(2,13):
        x,y=base[i]; k=1 if i%2 else -1; L=16-i*.6; p.path([(x,y),(x+k*L*.5,y-L*.55),(x+k*L,y-L*.45),(x+k*L*.6,y-L*.05),(x,y)],.5,shake=.05)
    p.scribble(68,74,78,10); [ (p.ring(38+i*22,178,7,.55), p.ring(38+i*22+(i-2)*4,178,7,.3)) for i in range(5)]; p.scribble(20,200,125,2)

def paper(ctx,seed):
    "Age: scorched edges, tea-coloured patches and a few drops of ink"
    n=np.random.RandomState(seed); w,h=CW,CH; def_=lambda k:cv2.resize(n.rand(int(k*1.4)+2,k+2).astype('f4'),(w,h),interpolation=cv2.INTER_CUBIC)
    y,x=np.mgrid[0:h,0:w].astype('f4'); mx=np.minimum(x,w-1-x)/w*W; my=np.minimum(y,h-1-y)/h*H; edge=np.minimum(mx,my)+(def_(14)-.5)*9+(def_(40)-.5)*5
    burn=np.clip(1-edge/9,0,1)**1.5; wash=np.clip(1-edge/30,0,1)*.35; patch=np.clip(def_(5)*.6+def_(11)*.4-.55,0,1)*.9
    a=np.clip(np.maximum(burn*.9,wash+patch*.55),0,.92); t=np.clip(burn*1.3,0,1)[...,None]; rgb=np.array([.72,.48,.27])*(1-t)+np.array([.36,.17,.11])*t
    im=np.zeros((h,w,4),'u1'); im[...,:3]=(rgb*a[...,None])[...,::-1]*255; im[...,3]=a*255; s=cairo.ImageSurface.create_for_data(bytearray(im.tobytes()),cairo.FORMAT_ARGB32,w,h); return s

surface=cairo.ImageSurface(cairo.FORMAT_ARGB32,SIZE,SIZE)
for i,draw in enumerate((star_left,star_right,stone_left,stone_right,spirit_left,spirit_right,sheet_a,sheet_b)):
    c=cairo.Context(surface); c.translate(i%4*CW,i//4*CH); c.rectangle(0,0,CW,CH); c.clip(); c.set_source_surface(paper(c,i+3)); c.paint(); c.scale(CW/W,CH/H); p=Page(c,i+11); draw(p)
    p.pen(INK,.8); [p.ring(p.r.uniform(12,W-12),p.r.uniform(12,H-12),p.r.uniform(.2,.9),1.0,n=8) for _ in range(6)]
a=np.frombuffer(surface.get_data(),'u1').reshape(SIZE,SIZE,4).astype('f4'); al=a[...,3:]; rgb=np.where(al>0,a[...,:3]/np.maximum(al,1)*255,np.array([68,102,150.])) # no dark fringe where the paper shows
cv2.imwrite(os.path.join(out,'SpellPages.png'),np.dstack([np.clip(rgb,0,255),al]).round().astype('u1')); print('pages done')
