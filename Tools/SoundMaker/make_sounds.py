"""Makes the game's sound effects.

    pip install numpy scipy
    python3 make_sounds.py

Recordings in sources/ are trimmed and layered; everything else is built from noise and tones.
To use your own sound instead, put it in Assets/_Project/Audio/Resources/Sounds under the same name (hit_1.wav, hit_2.wav, ...).
"""
import os, sys, numpy as np
from scipy.signal import butter, sosfilt, fftconvolve, resample
from scipy.io import wavfile
R=44100; here=os.path.dirname(os.path.abspath(__file__)); out=sys.argv[1] if len(sys.argv)>1 else os.path.join(here,'..','..','Assets','_Project','Audio','Resources','Sounds'); os.makedirs(out,exist_ok=True)
rng=np.random.default_rng(1)
n=lambda s:int(s*R)
t=lambda s:np.arange(n(s))/R
noise=lambda s:rng.standard_normal(n(s))
def band(x,lo,hi,o=2): return sosfilt(butter(o,[max(lo,20)/(R/2),min(hi,20000)/(R/2)],'band',output='sos'),x)
def low(x,f,o=2): return sosfilt(butter(o,f/(R/2),output='sos'),x)
def high(x,f,o=2): return sosfilt(butter(o,f/(R/2),'high',output='sos'),x)
def dec(s,k,a=.001): q=t(s); return np.exp(-q*k)*np.minimum(1,q/a)
def drop(s,f0,f1,k,amp): # a drum: pitch falls quickly, then the body rings down
    q=t(s); return np.sin(2*np.pi*np.cumsum(f1+(f0-f1)*np.exp(-q*k))/R)*np.exp(-q*amp)*np.minimum(1,q/.0015)
def drive(x,g): return np.tanh(x*g)/np.tanh(g)
def mix(*parts): # (sound, volume, start)
    L=max(n(p[2] if len(p)>2 else 0)+len(p[0]) for p in parts); y=np.zeros(L)
    for p in parts: i=n(p[2] if len(p)>2 else 0); y[i:i+len(p[0])]+=p[0]*p[1]
    return y
def room(x,s,wet,bright=6000): # a short stone-walled echo
    ir=noise(s)*np.exp(-t(s)*6.9/s); ir=low(high(ir,180),bright); ir/=np.sqrt((ir**2).sum()); w=fftconvolve(x,ir); y=np.zeros(len(w)); y[:len(x)]=x; return y+w*wet
def sweep(x,f,q=.5): # noise through a moving filter. f = centre frequency at each sample
    y=np.zeros(len(x)); a=b=0.; g=2*np.sin(np.pi*np.minimum(f,9000)/R)
    for i in range(len(x)): b+=g[i]*a; h=x[i]-b-q*a; a+=g[i]*h; y[i]=a
    return y
def modes(s,fs,ks,amps): q=t(s); return sum(a*np.sin(2*np.pi*f*q+rng.random()*6)*np.exp(-q*k) for f,k,a in zip(fs,ks,amps))*np.minimum(1,q/.0008)
def pitch(x,k): return resample(x,int(len(x)/k))
def src(name): r,x=wavfile.read(os.path.join(here,'sources',name+'.wav')); return x/32768.
def trim(x,thr=.05): i=np.argmax(np.abs(x)>thr*np.abs(x).max()); return x[max(0,i-20):]
def fade(x,s=.02): x=x.copy(); k=n(s); x[-k:]*=np.linspace(1,0,k); return x
def loudness(x): # how loud the loudest moment seems to the ear, in dB (A-weighted)
    X=np.fft.rfft(x,2*len(x)); f=np.fft.rfftfreq(2*len(x),1/R)**2+1e-9; w=1.2589*12194**2*f**2/((f+20.6**2)*np.sqrt((f+107.7**2)*(f+737.9**2))*(f+12194**2)); y=np.fft.irfft(X*w)[:len(x)]**2
    k=min(len(y),n(.12)); return 10*np.log10(np.convolve(y,np.ones(k)/k,'valid').max()+1e-12)
def save(name,takes,level,bass=.22):
    # bass = how much is kept below 140 Hz. Laptop speakers cannot play it, and it eats the room everything else needs.
    for i,x in enumerate(takes):
        x=high(x-x.mean(),38); deep=low(x,140); x=x-deep*(1-bass)+.35*np.abs(deep).max()*band(np.tanh(deep/np.abs(deep).max()*4),140,900); x=x*10**((level-loudness(x))/20)
        top=np.abs(x).max(); x=np.tanh(x/.97*max(1,1))*.97 if top>.9 else x; e=np.where(np.abs(x)>.0015)[0][-1]; x=fade(x[:min(len(x),e+200)]); wavfile.write(os.path.join(out,f'{name}_{i+1}.wav'),R,(np.clip(x,-1,1)*32767).astype('<i2'))
def crackle(s,rate,lo,hi,k): # grit and small stones
    y=np.zeros(n(s))
    for _ in range(int(rate*s)):
        i=int(rng.random()**1.6*n(s)*.9); g=band(noise(.02),lo,hi)*np.exp(-t(.02)*rng.uniform(150,500))*rng.uniform(.2,1)*np.exp(-i/R*k); y[i:i+len(g)]+=g[:len(y)-i]
    return y
V=(1.0,.94,1.06)

# ---- Swords ----
# A cut that lands: the blade's slice, a wet crunch and a punch low down
def cut(v,big):
    s=.34 if not big else .75; slice_=sweep(noise(.09),np.linspace(6500,2200,n(.09))*v)*dec(.09,38,.002)
    crunch=drive(band(noise(.14),260,1500)*dec(.14,34 if not big else 22),3); punch=drop(s,330*v if not big else 260*v,112*v if not big else 82*v,34 if not big else 20,17 if not big else 9)
    y=mix((slice_,3.0),(crunch,1.7,.006),(drive(punch,2.2),1.0 if not big else 1.25,.004),(high(noise(.006),3000)*dec(.006,500),.8),(modes(.25,[2900*v,4300*v,5700*v],[24,30,40],[.10,.07,.05]),1))
    if big: y=mix((y,1),(low(noise(.5),420)*dec(.5,9),1.6,.01),(crackle(.4,60,900,5000,5),1.2,.03))
    return drive(room(y,.35 if not big else .8,.10 if not big else .22),1.5)
# Isaak's recording of a blade going through flesh is what you hear; the cut above only puts some weight under it. It swells for a moment first, so it starts late: on the bite.
S=src('slice')[n(.065):]; S[:n(.004)]*=np.linspace(0,1,n(.004)); S=S/np.abs(S).max()
def bite(v,big): y=cut(v,big); return mix((pitch(S,v*(.84 if big else 1.)),1.),(y/np.abs(y).max(),.55 if big else .30))
save('hit',[bite(v,False) for v in V],-11); save('hit_heavy',[bite(v,True) for v in V],-11.5)

A,B=trim(src('clash_a')),trim(src('clash_b')); A/=np.abs(A).max(); B/=np.abs(B).max()
def guard(c,v,weight=1.): # Isaak's clashes, with a thud underneath so the block has weight
    c=fade(c[:n(1.15)],.25); thud=drive(drop(.22,300*v,125*v,34,21),2.0); return drive(mix((pitch(c,v),1.),(thud,.55*weight),(band(noise(.05),300,1200)*dec(.05,70),.5)),1.25)
save('block',[guard(A,1.),guard(B,1.),guard(A,.93),guard(B,1.06)],-11.5)
save('rebound',[drive(mix((pitch(B,.80)[:n(1.)],.8),(pitch(A,.72)[:n(.9)],.55,.012),(drive(drop(.35,260,96,26,13),2.4),1.),(sweep(noise(.3),np.linspace(500,2400,n(.3)))*np.sin(np.pi*t(.3)/.3)**2,.8,.05)),1.4)],-15)
# A parry rings: the clash an octave brighter over a long bell of steel
def parry(v):
    bell=modes(1.7,[f*v for f in (1510,2480,3720,5240,6890,8630)],[3.0,3.6,4.6,6.5,8.5,11],[.55,.42,.34,.24,.16,.10]); shimmer=1+.35*np.sin(2*np.pi*9*t(1.7)); return room(mix((pitch(A,1.32*v)[:n(.8)],.8),(bell*shimmer,.55,.004),(drive(drop(.25,240,90,40,16),2),.7),(high(noise(.03),5000)*dec(.03,120),.5)),1.3,.30,9000)
save('parry',[parry(1.),parry(1.05)],-11)
shards=lambda s,k,v=1.:sum((lambda i,g:np.concatenate([np.zeros(i),g,np.zeros(max(0,n(s)-i-len(g)))])[:n(s)])(int(rng.random()**1.4*n(s*.55)),modes(.35,[rng.uniform(2200,8200)*v for _ in range(2)],[rng.uniform(12,30)]*2,[.3,.2])*rng.uniform(.3,1)) for _ in range(k))
save('guard_break',[drive(room(mix((B[:n(.8)],.8),(shards(1.0,34),.8,.02),(drive(drop(.6,240,74,18,8),2.6),1.2),(low(noise(.4),900)*dec(.4,14),1.)),1.,.28),1.4)],-10)
save('hurt',[drive(mix((drive(drop(.3,250*v,104*v,30,15),2.6),1.1),(drive(band(noise(.10),180,900)*dec(.10,30),3),1.6),(band(noise(.05),1200,3800)*dec(.05,70),1.5)),1.5) for v in V],-13.5)
save('knockout',[drive(room(mix((cut(.86,True),.9),(drive(drop(1.8,210,58,9,3.0),2.2),1.3),(low(noise(1.4),260)*dec(1.4,3.2,.004),1.6),(pitch(A,.55)[:n(1.6)],.9,.01)),2.4,.45,3800),1.3)],-9.5)

# ---- Moving ----
def whoosh(s,f0,f1,f2,at,q=.7):
    x=t(s)/s; u=np.minimum(x/at,1); d=np.clip((x-at)/(1-at),0,1); f=np.where(x<at,f0+(f1-f0)*u**1.5,f1+(f2-f1)*d**.8); e=np.where(x<at,u**1.8,(1-d)**1.6); return sweep(noise(s),f,q)*e
save('dash',[mix((whoosh(.30,300,1900*v,500,.30),1.),(whoosh(.26,120,420,160,.28,.9),.9),(high(whoosh(.2,2000,5200,2500,.3),2500),.25)) for v in V],-21)
def step(v): heel=low(noise(.05),700*v)*dec(.05,75); toe=low(noise(.04),1500*v)*dec(.04,95); return mix((heel,1.),(toe,.5,.045+.01*rng.random()),(drop(.09,200*v,120*v,50,42),.45),(crackle(.1,140,1800,6000,14),.22,.01))
save('step',[step(v) for v in (1.,.92,1.08,.97,1.04)],-30)
save('land',[mix((step(.8),.8),(drive(drop(.25,210*v,95*v,34,17),2),.9),(crackle(.25,110,1200,5000,9),.3,.02)) for v in (1.,.94)],-23)
def charge():
    s=1.25; x=t(s)/s; f=70*2**(x*1.55); ph=2*np.pi*np.cumsum(f)/R; saw=sum(np.sin(ph*k*d)/k for k in range(1,9) for d in (1.,1.006,.995)); y=sweep(saw,300+2600*x**2,.8)*(.75+.25*np.sin(2*np.pi*np.cumsum(6+16*x)/R)); return mix((y,.5),(np.sin(ph*.5),.35),(sweep(noise(s),600+5200*x**2,.35)*x**2,.35))*np.minimum(1,x*6)*(.35+.65*x)
save('charge',[charge()],-20)
save('launch',[drive(room(mix((whoosh(.9,180,3200,700,.18,.5),1.1),(drive(drop(.7,170,38,14,6),2.4),1.2),(crackle(.5,90,800,4000,6),.4,.03)),1.1,.25),1.3)],-13)
save('slam',[drive(room(mix((drive(drop(1.3,230,62,14,4.8),2.6),1.4),(low(noise(.7),700)*dec(.7,8),1.5),(crackle(1.1,120,500,3800,3.2),2.2,.04),(high(noise(.012),2000)*dec(.012,260),.9)),1.6,.35,4200),1.4)],-11)

# ---- Magic ----
save('star_cast',[pitch(src('star_cast')[:n(1.3)],v) for v in V],-16)       # as Isaak chose them
save('star_hit',[pitch(trim(src('star_hit'))[:n(2.)],v) for v in V],-13)
def bells(fs,gap,s,k,vol=.4): return mix(*[(modes(s,[f,f*2.01,f*2.98,f*5.1],[k,k*1.5,k*2.3,k*4],[1.,.45,.22,.10]),vol,i*gap) for i,f in enumerate(fs)])
save('star_miss',[drive(room(mix((low(noise(.35),1400)*dec(.35,15),1.),(drive(drop(.4,220,90,24,12),2),.9),(bells([1568*v,2093*v],.03,.5,9),.55,.01)),.8,.22),1.2) for v in V],-19)
save('cast',[room(mix((bells([587*v,880*v,1175*v],.045,.8,6),.5),(whoosh(.45,700,4200,1800,.45),.45)),1.1,.35,8000) for v in (1.,1.06)],-19)
rumble=low(noise(1.0),190); grind=band(noise(1.0),220,1300)*(.35+.65*np.clip(low(noise(1.0),22)*14,0,1))
save('stone_rise',[drive(room(mix((rumble*np.minimum(1,t(1.)/.05)*np.exp(-t(1.)*3.2),7.),(grind*np.exp(-t(1.)*4.5),1.5),(drive(drop(.6,95*v,36,12,6),2.2),1.),(crackle(.9,130,700,4200,3.),1.8,.03)),1.,.25,4500),1.4) for v in (1.,.92)],-15)
def crack(v): snaps=mix(*[(high(noise(.012),1200*v)*dec(.012,280),rng.uniform(.5,1.),p) for p in (0,.011,.027,.052)]); return drive(room(mix((pitch(B,1.25)[:n(.25)],.30),(snaps,1.2),(drive(drop(.3,320*v,120,32,15),2.4),.9),(band(noise(.25),300,1800)*dec(.25,20),.9),(crackle(.8,120,900,5200,4.),1.8,.05)),.8,.22),1.4)
save('stone_cut',[crack(v) for v in V],-13)
save('summon',[room(mix((bells([523*v,784*v,1047*v],.07,.5,9),.45),(whoosh(.35,300,1500,2600,.5),.6),(drop(.18,300,620,-0.0,20),.0)),.7,.28,8000) for v in (1.,1.12)],-19)
def growl(v): s=.7; q=t(s); f=(118*v)*(1-.35*q/s)*(1+.03*np.sin(2*np.pi*27*q)); ph=2*np.pi*np.cumsum(f)/R; x=sum(np.sin(ph*k)/k for k in range(1,16)); return drive(sweep(x,420+500*np.sin(np.pi*q/s),.35)*np.sin(np.pi*q/s)**.7,2.2)
save('menace',[room(growl(v),.8,.25,3500) for v in (1.,.9)],-22)
save('pop',[room(mix((drop(.22,760*v,190*v,18,17),.8),(band(noise(.16),500,3200)*dec(.16,26),1.),(bells([1318*v],.0,.3,14),.2,.02)),.5,.2) for v in V],-17)
save('bite',[drive(mix((band(noise(.05),900,3400)*dec(.05,70),1.),(drop(.12,260*v,120*v,40,26),1.)),1.6) for v in V],-19)
q=t(.55); save('shield_up',[room(mix((bells([659,988,1319],.02,.7,5),.4),(sweep(noise(.55),900+3800*q/.55,.3)*np.sin(np.pi*q/.55),.35)),1.1,.35,9000)],-19)
save('shield_hit',[drive(room(mix((bells([494*v,740*v,1480*v],.0,.9,6),1.1),(drive(drop(.35,260*v,118,28,13),2.2),1.),(shards(.5,8),.3)),1.,.3,8000),1.2) for v in (1.,.94)],-14)
save('page',[mix((band(noise(.10),1800,7000)*np.sin(np.pi*t(.10)/.10)**2,.7),(band(noise(.13),1200,5200)*np.sin(np.pi*t(.13)/.13)**2,1.,.09),(high(noise(.01),3000)*dec(.01,300),.4,.21)) for v in (1.,1.)],-29)
save('swap',[room(whoosh(.45,400,2600,900,.5),.6,.25)],-23)
def taiko(v,s=1.4): return drive(mix((drive(drop(s,210*v,98*v,26,5.5),2.0),1.2),(modes(.5,[196*v,312*v,441*v,630*v],[12,15,19,24],[.5,.4,.3,.2]),1.6),(low(noise(.03),2600)*dec(.03,120),1.1)),1.3)
save('round',[room(mix((taiko(1.),1.),(taiko(1.),.8,.19)),1.8,.35,4500)],-16)
gong=modes(3.2,[98,147,196.5,262,331,447,612,843],[1.1,1.2,1.5,1.9,2.4,3.1,4.2,5.6],[.9,.7,.8,.6,.5,.4,.3,.2])*(1-.5*np.exp(-t(3.2)*9))
save('fight',[room(mix((taiko(.84),1.1),(gong,.8,.01)),2.,.35,6000)],-13)

# ---- Bow ----
def creak(v): # wood and string taking the strain: small stick-slip ticks that crowd together and rise
    s=.72; y=np.zeros(n(s)); at=.03
    while at<s*.93:
        x=at/s; g=modes(.05,[(310+260*x)*v*rng.uniform(.96,1.04),(840+520*x)*v,(1900+900*x)*v],[70,95,140],[.8,.5,.25])*rng.uniform(.35,1)*(.35+.65*x); i=n(at); y[i:i+len(g)]+=g[:len(y)-i]; at+=(.030-.018*x)*rng.uniform(.6,1.4)
    q=t(s)/s; return mix((y,1.),(band(noise(s),900,3800)*q**1.5*(1-q)**.4,.10))
save('bow_draw',[creak(1.),creak(.93)],-31)
def twang(v): # the string slaps home, the limbs thump, the arrow is gone
    q=t(.45); f=148*v*(1+.10*np.exp(-q*30)); ph=2*np.pi*np.cumsum(f)/R; string_=sum(np.sin(ph*k)*np.exp(-q*(9+5*k))/k**.8 for k in range(1,10))
    return drive(mix((string_*np.minimum(1,q/.0012),.7),(high(noise(.012),1500)*dec(.012,260),1.1),(drop(.16,310*v,120*v,45,26),1.1),(whoosh(.30,2600*v,3400*v,700,.12,.6),.55,.008)),1.5)
save('bow_loose',[twang(v) for v in V],-17)
save('bow_ready',[mix((bells([1760],0,.35,13,.5),.8),(high(noise(.004),2500)*dec(.004,700),.4))],-25)
save('bow_perfect',[drive(room(mix((bells([1175,1760,2349],.018,1.0,5),.7),(whoosh(.55,900,6500,1500,.12,.45),.8),(drive(drop(.4,300,80,28,10),2.2),.9)),1.2,.3,9000),1.2)],-14)
save('arrow_hit',[drive(mix((high(noise(.008),1800)*dec(.008,380),.9),(drive(band(noise(.09),240,1700)*dec(.09,44),3),1.5,.002),(drive(drop(.22,330*v,120*v,42,20),2.2),1.),(modes(.16,[520*v,1130*v],[34,48],[.4,.2]),.7)),1.5) for v in V],-14.5)
def thock(v): q=t(.42); buzz=np.sin(2*np.pi*(96*v)*q+1.2*np.sin(2*np.pi*31*q))*np.exp(-q*11); return drive(mix((modes(.12,[410*v,930*v,1720*v],[42,60,90],[.9,.6,.4]),1.2),(high(noise(.007),1400)*dec(.007,420),.8),(band(buzz,80,900),.45,.01),(crackle(.2,70,1500,6000,14),.35,.01)),1.4)
save('arrow_stick',[thock(v) for v in V],-20)

# ---- Spear ----
save('spear_jab',[drive(mix((whoosh(.17,900*v,4200*v,1400,.42,.5),1.),(whoosh(.15,260*v,700*v,220,.40,.8),.7),(modes(.12,[1900*v,3300*v],[26,38],[.10,.06]),.35,.06)),1.2) for v in (1.,1.10,.92)],-20)
save('spear_sweep',[drive(mix((whoosh(.50,140,760*v,170,.48,.8),1.2),(whoosh(.46,700,2600*v,600,.50,.5),.8),(crackle(.38,160,900,4800,3),.30,.10)),1.3) for v in (1.,.93)],-17)
def turnover(v): return mix((whoosh(.24,170*v,620*v,190,.45,.9),1.),(whoosh(.20,800*v,2100*v,700,.45,.6),.45,.02)) # half a turn of the staff going by
save('spear_spin',[turnover(v) for v in (1.,1.07,.94,1.02)],-24)
save('spear_throw',[drive(room(mix((whoosh(.60,1200*v,7500*v,900,.07,.45),1.),(bells([880*v,1319*v,1760*v],.0,.9,6),.45),(drive(drop(.5,340,62,22,9),2.6),1.2),(high(noise(.012),1800)*dec(.012,260),.9),(low(noise(.4),700)*dec(.4,14),.9)),1.3,.32,8500),1.4) for v in (1.,.95)],-14)
q=t(.5); save('spear_back',[room(mix((sweep(noise(.5),900+5200*(q/.5)**2,.35)*(q/.5)**2*np.minimum(1,(.5-q)/.03),.8),(bells([988,1480],.03,.6,9),.45,.40),(modes(.3,[2100,3150,4700],[14,20,28],[.3,.2,.12]),.5,.44)),.8,.28,9000)],-22)

# ---- Skill: timing, deadly hits, slips ----
save('on_time',[mix((bells([1046.5],0,.30,15,.6),1.),(modes(.10,[2093,4186],[40,60],[.35,.15]),.6),(high(noise(.004),2500)*dec(.004,700),.35))],-23)
save('dropped',[drive(mix((modes(.10,[196*v,277*v],[45,60],[.9,.5]),1.),(low(noise(.05),900)*dec(.05,70),.9)),1.4) for v in (1.,.94)],-24)
q=t(1.1); fall=np.sin(2*np.pi*np.cumsum(38+150*np.exp(-q*4.2))/R)*np.exp(-q*2.6)*np.minimum(1,q/.004) # everything winds down
save('time_slows',[drive(room(mix((fall,1.5),(sweep(noise(1.1),5200*np.exp(-q*3.6)+160,.5)*np.exp(-q*3.4)*np.minimum(1,q/.01),.9),(bells([2349,3136],.02,1.0,5,.25),.5)),1.4,.35,5000),1.3)],-14)
def thump(v): return mix((drive(drop(.20,92*v,44*v,26,17),2.0),1.),(low(noise(.04),260)*dec(.04,70),.6))
save('heartbeat',[mix((thump(1.),1.),(thump(.86),.7,.13))],-20)
save('slip',[room(mix((whoosh(.32,700*v,5200*v,900,.30,.45),1.),(whoosh(.28,200*v,600*v,180,.35,.8),.6),(bells([1568*v,2349*v],.03,.6,9,.3),.45,.05)),.8,.28,9000) for v in (1.,1.08)],-18)
save('glint',[room(mix((bells([2637,3951,5274],.022,1.0,6,.4),1.),(high(noise(.20),6500)*np.sin(np.pi*t(.20)/.20)**2,.10)),1.1,.35,12000)],-24)
q=t(.62); save('winded',[mix((sweep(noise(.62),(900+900*np.sin(np.pi*q/.62))*v,.8)*np.sin(np.pi*np.minimum(1,q/.24))**2,1.),(sweep(noise(.62),(620+300*np.cos(np.pi*q/.62))*v,.8)*np.sin(np.pi*np.clip((q-.27)/.35,0,1))**2,.9)) for v in (1.,.92)],-23)
save('feint',[mix((whoosh(.16,1500,600,300,.25,.6),1.),(band(noise(.06),900,3000)*dec(.06,60),.3,.10))],-26)
save('tech',[drive(mix((step(1.1),1.),(whoosh(.26,500,2600,700,.25,.5),.8),(drop(.12,240,110,40,26),.8)),1.2)],-18)

# ---- Kills ----
ring=modes(1.6,[1870,2790,4130,5560,7230],[3.2,4.0,5.2,7.5,10],[.55,.45,.35,.22,.12])
save('neck_slice',[drive(room(mix((whoosh(.20,1800,9000,2600,.55,.35),1.3),(high(noise(.05),3500)*dec(.05,75),.8,.09),(ring,.42,.10),(drive(drop(.45,150,46,20,9),2.2),.75,.10)),1.8,.34,10000),1.2)],-14)
save('heart_stab',[drive(room(mix((high(noise(.03),2600)*dec(.03,130),.7),(low(noise(.10),700)*dec(.10,38),1.2,.004),(drive(drop(.55,130,40,17,8),2.6),1.5,.004),(modes(.7,[1320,2210,3380],[7,10,14],[.30,.20,.12]),.5,.03),(crackle(.35,110,700,3600,8),.7,.05)),1.4,.28,6500),1.4)],-12.5)
save('body_fall',[drive(mix((low(noise(.16),380)*dec(.16,24),1.2),(drop(.22,120*v,48*v,26,17),1.2),(low(noise(.10),900)*dec(.10,44),.5,.11),(crackle(.22,90,1200,5000,12),.35,.05)),1.4) for v in (1.,.93)],-17)
# ---- The mage in flight ----
def flap(v): # a big soft wing: air pressed down, feathers rustling, then the pull back up
    return mix((whoosh(.30,120*v,520*v,110,.30,1.1),1.4),(whoosh(.26,500*v,1700*v,420,.32,.7),.55,.01),(crackle(.22,120,1400,5200,9),.10,.03),(whoosh(.26,260*v,620*v,180,.5,.9),.38,.20),(drop(.16,120*v,58*v,26,22),.35))
save('flap',[flap(v) for v in (1.,.93,1.08)],-22)
q=t(3.2); save('calm',[room(mix((sum(a*np.sin(2*np.pi*f*q+.4*np.sin(2*np.pi*.9*q))*np.exp(-q*k) for f,a,k in ((261.6,.9,1.1),(392,.5,1.3),(523.8,.45,1.5),(784.6,.2,2.0),(1048,.12,2.6)))*np.minimum(1,q/.09),1.),(high(noise(.9),5000)*np.sin(np.pi*t(.9)/.9)**2,.03)),1.6,.3,6000)],-28)
# Wind that goes round without a seam: the end is faded into the beginning
s=5.; c=.8; x=band(noise(s+c),160,1500)*(1+.30*np.sin(2*np.pi*t(s+c)*.8/1.)+.18*np.sin(2*np.pi*t(s+c)*1.4))+.30*band(noise(s+c),1500,5000); k=n(c); w=np.linspace(0,1,k); x[:k]=x[:k]*np.sqrt(w)+x[-k:]*np.sqrt(1-w); x=x[:n(s)]; x=x/np.abs(x).max()*.6; wavfile.write(os.path.join(out,'wind_1.wav'),R,(x*32767).astype(np.int16))
print(len(os.listdir(out)),'files')
