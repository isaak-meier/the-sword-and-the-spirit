#define main unused_main
#include "sculpt.c"
#undef main
// Local frame of every part: z along the bone, y = its "up" hint, x = the third axis. Torso and head: z up, y forward, x = his left.
static Style SS;
static float gsp[26][10];static int ngs=0; static void gs(float a,float b,float c,float d,float e,float f,float g,float h,float i,float r){float t[10]={a,b,c,d,e,f,g,h,i,r};memcpy(gsp[ngs++],t,40);}
static void hairInit(){
 gs(-.055,.085,.075,-.075,.045,.115,-.070,-.026,.114,.030);gs(-.020,.095,.085,-.030,.050,.125,-.034,-.014,.128,.030);gs(.015,.10,.085,.022,.055,.125,.016,.002,.132,.028);gs(.045,.09,.08,.066,.045,.11,.070,-.030,.108,.030);
 gs(-.085,.05,.03,-.108,.0,.05,-.102,-.080,.05,.030);gs(.085,.05,.03,.108,.0,.05,.102,-.080,.05,.030);
 gs(-.05,.115,.03,-.075,.18,.0,-.085,.225,-.06,.042);gs(.005,.125,.03,.01,.20,-.01,.02,.250,-.075,.046);gs(.06,.11,.02,.09,.17,-.01,.115,.205,-.07,.042);
 gs(-.07,.08,-.03,-.115,.13,-.08,-.135,.155,-.16,.044);gs(-.02,.11,-.04,-.03,.18,-.11,-.03,.205,-.20,.048);gs(.035,.11,-.04,.055,.17,-.11,.075,.185,-.205,.047);gs(.08,.07,-.03,.125,.10,-.08,.150,.115,-.16,.043);
 gs(-.065,.03,-.07,-.095,.05,-.14,-.115,.05,-.225,.046);gs(-.01,.05,-.09,-.01,.085,-.17,.0,.085,-.26,.050);gs(.055,.03,-.08,.085,.04,-.145,.105,.03,-.23,.046);
 gs(-.08,-.01,-.04,-.115,-.03,-.09,-.130,-.055,-.16,.040);gs(-.035,-.02,-.085,-.05,-.03,-.15,-.055,-.065,-.215,.044);gs(.03,-.02,-.085,.04,-.035,-.15,.045,-.075,-.215,.044);gs(.08,-.01,-.04,.115,-.025,-.09,.128,-.055,-.155,.040);
 gs(-.04,-.06,-.07,-.05,-.095,-.10,-.05,-.135,-.125,.034);gs(.02,-.06,-.075,.02,-.10,-.105,.025,-.145,-.13,.034);}
static float ringBand(v3 q,float R,float rr,float sy){float tr=sqrtf(q.x*q.x*.95f+q.z*q.z*1.08f);return sqrtf((tr-R)*(tr-R)+q.y*q.y*sy)-rr;}
// ---- Swords ---- Everything but the blade, which generate.py builds. z runs from the guard (0) toward the tip, y toward either edge, x through the flat.
// A tapered stroke in the plane of the sword, bent through a middle point, h thick either side
static float stroke(v3 l,float y0,float z0,float r0,float y1,float z1,float r1,float y2,float z2,float r2,float h){v3 q=V(0,fabsf(l.y),l.z);float px=y0,pz=z0,pr=r0,d=9;
 for(int i=1;i<=9;i++){float t=i/9.f,u=1-t;float y=u*u*y0+2*u*t*y1+t*t*y2,z=u*u*z0+2*u*t*z1+t*t*z2,r=u*u*r0+2*u*t*r1+t*t*r2;d=mn(d,rc(q,V(0,px,pz),V(0,y,z),pr,r));px=y;pz=z;pr=r;}
 float e=mn(.0055f,h*.5f);d+=e;float b=fabsf(l.x)-h+e;return len(V(mx(d,0),mx(b,0),0))+mn(mx(d,b),0)-e;}
static float disc(v3 l,float z,float r,float h){float d=sqrtf(l.y*l.y+(l.z-z)*(l.z-z))-r,b=fabsf(l.x)-h;return len(V(mx(d,0),mx(b,0),0))+mn(mx(d,b),0)-.003f;}
static float ring(v3 l,float y,float z,float R,float r){float q=sqrtf((l.y-y)*(l.y-y)+(l.z-z)*(l.z-z))-R;return sqrtf(q*q+l.x*l.x)-r;}
static float gem(v3 l,float z,float ry,float rz,float h){float ax=fabsf(l.x);return (ax/h+fabsf(l.y)/ry+fabsf(l.z-z)/rz-1)/sqrtf(1/(h*h)+1/(ry*ry)+1/(rz*rz));}
static float collar(v3 l,float z,float r,float h){float d=sqrtf(l.x*l.x+l.y*l.y)-r,b=fabsf(l.z-z)-h;return len(V(mx(d,0),mx(b,0),0))+mn(mx(d,b),0)-.003f;}
static void swordPart(int k,v3 l,float*M){v3 m=V(l.x,fabsf(l.y),l.z);M[GRIP]=rc(l,V(0,0,-.355f),V(0,0,-.07f),k==21?.0165f:.0185f,k==21?.0185f:.0205f)+.0012f*sinf(l.z*230+l.y*90);float g=9;
 if(k==20){ // round pommel, heavy stepped guard with a gem
  g=stroke(l,0,-.052f,.030f,.07f,-.062f,.026f,.130f,-.040f,.020f,.016f);g=mn(g,stroke(l,.126f,-.045f,.019f,.146f,-.020f,.013f,.140f,.036f,.003f,.013f));g=smin(g,stroke(l,.058f,-.035f,.018f,.066f,-.005f,.010f,.058f,.030f,.003f,.013f),.008f);g=smin(g,disc(l,-.045f,.038f,.019f),.010f);
  g=mn(g,mx(disc(l,-.405f,.047f,.016f),-disc(l,-.405f,.029f,.05f)));g=mn(g,collar(l,-.345f,.022f,.010f));M[TEAL]=mn(disc(l,-.405f,.027f,.012f),gem(l,-.045f,.036f,.036f,.036f));}
 if(k==21){ // ring pommel, long grip, slim arms that curve toward the blade
  g=stroke(l,0,-.048f,.017f,.085f,-.066f,.012f,.142f,.030f,.0085f,.010f);g=mn(g,ell(sub(m,V(0,.143f,.034f)),V(.013f,.013f,.017f)));g=smin(g,rc(l,V(0,0,-.075f),V(0,0,.010f),.024f,.015f),.010f);g=mn(g,stroke(l,.0f,-.02f,.018f,.022f,.02f,.010f,.012f,.085f,.002f,.013f));
  g=mn(g,mn(collar(l,-.215f,.023f,.007f),mn(collar(l,-.232f,.020f,.004f),collar(l,-.350f,.020f,.008f))));g=mn(g,ring(l,0,-.400f,.029f,.0095f));g=mn(g,rc(l,V(0,0,-.44f),V(0,0,-.462f),.010f,.005f));M[TEAL]=ell(sub(l,V(0,0,-.400f)),V(.012f,.017f,.017f));}
 if(k==22){ // winged guard, spearhead pommel, blade with a stepped collar
  g=stroke(l,0,-.060f,.026f,.105f,-.088f,.024f,.172f,.004f,.002f,.013f);g=smin(g,stroke(l,.02f,-.045f,.020f,.090f,-.050f,.017f,.128f,.036f,.002f,.013f),.005f);g=smin(g,stroke(l,.012f,-.030f,.017f,.055f,-.020f,.012f,.078f,.052f,.002f,.012f),.005f);
  g=smin(g,gem(l,-.040f,.046f,.075f,.030f)-.002f,.010f);g=mn(g,collar(l,-.352f,.023f,.008f));g=mn(g,gem(l,-.440f,.034f,.092f,.026f)-.002f);g=mn(g,stroke(l,.0f,-.375f,.012f,.030f,-.385f,.008f,.034f,-.352f,.002f,.009f));M[TEAL]=gem(l,-.040f,.024f,.040f,.042f);}
 if(k==23){ // scrolled guard, crown pommel, broad blade
  g=stroke(l,0,-.050f,.022f,.050f,-.070f,.016f,.085f,-.045f,.011f,.012f);
  for(int i=0;i<2;i++){float cy=i?.050f:.112f,cz=i?.012f:-.036f,R=i?.019f:.034f,r=i?.0075f:.0105f;float an=atan2f(m.z-cz,m.y-cy);float open=i?2.4f:-2.5f;float da=fabsf(remainderf(an-open,6.28318f));float grow=ss(0,1.6f,da);float q=ring(m,cy,cz,R*(.72f+.28f*grow),r*(.45f+.55f*grow));if(da<.35f)q=mx(q,(.35f-da)*R);g=mn(g,q);}
  g=mn(g,ell(sub(m,V(0,.112f,-.036f)),V(.012f,.011f,.011f)));g=mn(g,stroke(l,.140f,-.030f,.009f,.165f,-.040f,.006f,.168f,-.072f,.002f,.008f));g=smin(g,ell(sub(l,V(0,0,-.042f)),V(.026f,.034f,.040f)),.010f);
  g=mn(g,mn(collar(l,-.345f,.024f,.007f),collar(l,-.378f,.019f,.012f)));g=mn(g,collar(l,-.398f,.028f,.006f));g=mn(g,stroke(l,.012f,-.402f,.012f,.044f,-.430f,.011f,.022f,-.482f,.002f,.011f));g=mn(g,rc(l,V(0,0,-.40f),V(0,0,-.497f),.013f,.002f));{v3 q=V(l.y,l.x,l.z);g=mn(g,stroke(q,.012f,-.402f,.012f,.040f,-.430f,.010f,.020f,-.476f,.002f,.010f));}
  M[TEAL]=ell(sub(l,V(0,0,-.042f)),V(.031f,.017f,.022f));}
 if(k==24){ // plain cross with flared ends
  g=box(sub(l,V(0,0,-.045f)),V(.014f,.128f,.0125f),.005f);g=smin(g,box(sub(l,V(0,0,-.045f)),V(.019f,.030f,.022f),.007f),.012f);g=smin(g,ell(sub(m,V(0,.152f,-.045f)),V(.013f,.030f,.0115f)),.006f);g=smin(g,ell(sub(V(l.x,m.y,fabsf(l.z+.045f)),V(0,.130f,.014f)),V(.012f,.010f,.015f)),.006f);
  g=mn(g,stroke(l,.0f,-.03f,.020f,.020f,.0f,.010f,.0f,.050f,.002f,.016f));g=mn(g,mn(collar(l,-.345f,.022f,.008f),mn(collar(l,-.19f,.0235f,.0045f),collar(l,-.09f,.0235f,.0045f))));g=mn(g,smin(ell(sub(l,V(0,0,-.395f)),V(.030f,.033f,.034f)),ell(sub(l,V(0,0,-.435f)),V(.012f,.012f,.014f)),.010f));M[TEAL]=ell(sub(V(fabsf(l.x),l.y,l.z),V(.026f,0,-.395f)),V(.009f,.015f,.016f));}
 M[GOLD]=g;}
static float part(int k,v3 l,float*M){for(int i=0;i<NM;i++)M[i]=9;v3 b=V(l.x,l.z,l.y); // x his left, y up, z forward
 if(k==0){ // torso, origin at the hips, neck at y=.5
  float t=rc(b,V(0,.02,-.005),V(0,.16,.0),.116,.106);t=smin(t,rc(b,V(0,.16,0),V(0,.335,.0),.104,.138),.05f);t=smin(t,rc(b,V(-.165,.425,-.01),V(.165,.425,-.01),.076,.076),.07f);
  float ax=fabsf(b.x);v3 m=V(ax,b.y,b.z);t=smin(t,ell(sub(m,V(.075,.36,.085)),V(.095,.062,.045)),.06f);t=smin(t,ell(sub(m,V(.095,.34,-.075)),V(.085,.12,.05)),.06f);t=smin(t,rc(b,V(-.07,.47,-.02),V(.07,.47,-.02),.05,.05),.06f);t+=.006f*(1-ss(0,.018f,ax))*ss(.10f,.2f,b.y)*(b.z<0);M[TOP]=t;
  M[SKIN]=rc(b,V(0,.45,-.01),V(0,.62,.015),.054,.05);
  float pa=rc(b,V(0,.0,0),V(0,-.075,0),.128,.128);pa=smin(pa,ell(sub(m,V(.06,-.03,-.06)),V(.075,.08,.07)),.04f);M[PANTS]=pa+.004f*sinf(b.y*42+b.x*30);
  v3 q=V(b.x,b.y-.055f-.05f*b.x,b.z);float tr=sqrtf(q.x*q.x*.95f+q.z*q.z*1.1f);float a=mx(fabsf(tr-.120f)-.008f,0),c=mx(fabsf(q.y)-.036f,0);M[TEAL]=sqrtf(a*a+c*c)-.008f+.003f*sinf(q.y*120);
  q=V(b.x,b.y-.545f,b.z);q=V(q.x,q.y*.97f-q.z*.22f,q.z*.97f+q.y*.22f);M[TEAL]=mn(M[TEAL],ringBand(q,.086f,.044f,.52f)+.006f*sinf(atan2f(q.z,q.x)*7+q.y*60));
  M[TEAL]=mn(M[TEAL],ell(sub(b,V(.05,.555,-.105)),V(.045,.04,.035))); M[TEAL]=mn(M[TEAL],ell(sub(b,V(.115,.05,.055)),V(.034,.04,.034)));
  M[GOLD]=box(sub(b,V(0,.055,.130)),V(.032,.030,.012),.008);
  q=sub(b,V(.205,.462,-.005));q=V(q.x*.88f+q.y*.47f,q.y*.88f-q.x*.47f,q.z);float ar=9;for(int i=0;i<3;i++){v3 u=sub(q,V(-.012f+.030f*i,.012f-.034f*i,0));float d=fabsf(ell(u,V(.092f-.006f*i,.078f,.100f-.006f*i)))-.007f;d=mx(d,-(u.y+.006f));ar=mn(ar,d);}M[ARMOR]=ar;}
 if(k==1){v3 h=V(l.x,l.z-.135f,l.y);float hd=ell(sub(h,V(0,.022,-.012)),V(.086,.110,.103));hd=smin(hd,rc(h,V(0,-.035,.022),V(0,-.103,.058),.066,.020),.045f);hd=smin(hd,rc(h,V(0,.0,.092),V(0,-.036,.116),.006,.009),.018f);hd=mn(hd,ell(sub(V(fabsf(h.x),h.y,h.z),V(.088,-.012,-.005)),V(.012,.028,.018)));M[SKIN]=hd;
  float ha=ell(sub(h,V(0,.040,-.022)),V(.100,.106,.112));ha=mx(ha,-mx(.024f-h.z,h.y-.066f));for(int i=0;i<ngs;i++){float*s=gsp[i];v3 a=V(s[0],s[1],s[2]),c=V(s[3],s[4],s[5]),e=V(s[6],s[7],s[8]);ha=smin(ha,smin(rc(h,a,c,s[9],s[9]*.70f),rc(h,c,e,s[9]*.70f,.003f),.012f),.010f);}M[HAIR]=ha;}
 if(k==2){float d=rc(l,V(0,0,0),V(0,0,.33),.066,.043);d=smin(d,ell(sub(l,V(0,.004,.02)),V(.072,.074,.085)),.03f);d=smin(d,ell(sub(l,V(0,.014,.17)),V(.052,.056,.095)),.03f);d=smin(d,ell(sub(l,V(0,-.016,.18)),V(.048,.050,.10)),.03f);M[SKIN]=d;}
 if(k==3){float d=rc(l,V(0,0,0),V(0,0,.14),.044,.050);d=smin(d,rc(l,V(0,0,.14),V(0,0,.31),.050,.031),.03f);M[SKIN]=d;M[WRAP]=rc(l,V(0,0,.13),V(0,0,.275),.0565,.041)+.0025f*sinf(l.z*175+l.x*55);M[BOOT]=rc(l,V(0,0,.262),V(0,0,.290),.0415,.034)+.0012f*sinf(l.z*420);}
 if(k==4){float f=.006f*sinf(l.z*34+l.x*25)*sinf(l.y*26+l.z*9);M[PANTS]=smin(rc(l,V(0,0,0),V(0,0,.44),.112,.097),ell(sub(l,V(0,.02,.17)),V(.098,.105,.18)),.05f)+f;}
 if(k==5){float f=.006f*sinf(l.z*40+l.x*25)*sinf(l.y*26+l.z*9);M[PANTS]=smin(rc(l,V(0,0,0),V(0,0,.17),.097,.094),ell(sub(l,V(0,-.01,.20)),V(.094,.094,.05)),.04f)+f;M[WRAP]=rc(l,V(0,-.008,.20),V(0,0,.40),.062,.050)+.0025f*sinf(l.z*160+l.x*60);M[BOOT]=rc(l,V(0,0,.375),V(0,0,.45),.054,.056);}
 if(k==6){ // boot: heel at 0, toe at .25
  M[BOOT]=smin(rc(l,V(0,.022,.035),V(0,.004,.235),.056,.041),rc(l,V(0,.05,.055),V(0,.02,.06),.055,.056),.03f);M[BOOT]=mx(M[BOOT],-(l.y+.040f));}
 if(k==7){ // sword: guard at -.04, blade from 0 to 1.2, edge toward +y
  float x=l.z,cv=.050f*x*x,wd=.037f-.004f*x;float yy=-l.y;float tp=x-1.17f+(yy+cv+.036f)*1.1f;v3 e=V(mx(-x-.03f,mx(tp,0)),mx(fabsf(yy+cv)-wd,0),mx(fabsf(l.x)-.0070f*cl(1-(yy+cv)/wd*.7f,.16f,1.4f),0));M[STEEL]=mx(len(e)-.0022f,tp);
  M[GRIP]=rc(l,V(0,0,-.32),V(0,0,-.05),.0175,.0185)+.0015f*sinf(l.z*230+l.y*90);M[GOLD]=mn(box(sub(l,V(0,0,-.045)),V(.036,.062,.010),.008),ell(sub(l,V(0,0,-.325)),V(.023,.023,.016)));}
 if(k==9){ // fist, closed around a grip that runs along z. y = from the wrist to the knuckles, x = across
  float d=smin(box(sub(l,V(.004f,-.020f,0)),V(.026f,.030f,.040f),.020f),rc(l,V(0,-.060f,0),V(0,-.030f,0),.031f,.030f),.022f);
  for(int i=0;i<4;i++){float z=-.0315f+.0205f*i,r=.0125f-.0010f*fabsf(i-1.6f);d=smin(d,rc(l,V(.022f,.020f,z),V(-.006f,.037f,z*.97f),r+.001f,r),.006f);d=smin(d,rc(l,V(-.006f,.037f,z*.97f),V(-.030f,.018f,z*.94f),r,r*.95f),.006f);d=smin(d,rc(l,V(-.030f,.018f,z*.94f),V(-.026f,-.012f,z*.92f),r*.95f,r*.9f),.007f);}
  d=smin(d,rc(l,V(.006f,-.030f,.034f),V(-.022f,-.008f,.050f),.0155f,.0135f),.010f);d=smin(d,rc(l,V(-.022f,-.008f,.050f),V(-.036f,.016f,.036f),.0135f,.0115f),.008f);M[BOOT]=d;}
 if(k==8){float r=sqrtf(l.x*l.x+l.y*l.y),z=l.z-.72f;v3 q=V(mx(r-.31f,0),0,mx(fabsf(z)-.66f,0));float d=sqrtf(q.x*q.x+q.z*q.z)-.06f;d+=.006f*sinf(atan2f(l.y,l.x)*9+z*5)*ss(.72f,.3f,fabsf(z))+.008f*sinf(z*14);M[BANNER]=d;
  float bd=9;for(int i=0;i<3;i++){float c=(i-1)*.44f;v3 e=V(mx(fabsf(r-.366f)-.012f,0),0,mx(fabsf(z-c)-.045f,0));bd=mn(bd,sqrtf(e.x*e.x+e.z*e.z)-.010f);}bd=mn(bd,sqrtf(mx(r-.10f,0)*mx(r-.10f,0)+mx(fabsf(z-.72f)-.03f,0)*mx(fabsf(z-.72f)-.03f,0))-.02f);M[BOOT]=bd;M[GOLD]=mn(9,sqrtf((r-.375f)*(r-.375f)+0)+9);}
 if(k>=10&&k<=13){ // pillars: y up in these; k 10,11 tall, 12,13 broken
  v3 q=l;int i=k-10;float h=i<2?7.0f:i==2?3.1f:4.3f,R=.62f;v3 w=add(q,V(i*13.f,0,i*7.f));float an=atan2f(q.z,q.x),r0=sqrtf(q.x*q.x+q.z*q.z);float oct=r0*cosf(fabsf(fmodf(an+6.2832f,.7854f)-.3927f))/cosf(.3927f)*.97f;float dr=q.y/1.05f+.3f*i,g=fabsf(dr-floorf(dr)-.5f);float ro=(ns(mul(w,5.f))-.5f)*.045f+(ns(mul(w,1.7f))-.5f)*.07f;
  float chip=ss(.62f,.80f,ns(mul(w,2.6f)))*.10f*ss(R*.80f,R,oct);float top=h+(i>1?.9f*ns(V(q.x*2.2f+i*7,1,q.z*2.2f))-.35f:0);float s=mx(oct-R*(1-.10f*q.y/7)+.030f*ss(.455f,.5f,g)+ro+chip,q.y-top);
  s=mn(s,box(sub(q,V(0,.20,0)),V(R*1.45f,.21,R*1.45f),.03)+ro+ss(.6f,.78f,ns(mul(w,2.1f)))*.09f);s=mn(s,mx(oct-R*1.22f,fabsf(q.y-.52f)-.11f)+ro*.6f);
  if(i<2){s=mn(s,box(sub(q,V(0,h+.2f,0)),V(R*1.5f,.22,R*1.5f),.03)+ro+ss(.6f,.78f,ns(mul(w,2.1f)))*.10f);s=mn(s,mx(oct-R*1.24f,fabsf(q.y-h+.12f)-.14f)+ro*.6f);}M[PILLAR]=s;}
 if(k==14||k==15){v3 q=l;float h=k==14?1.9f:1.35f;v3 w=add(q,V(k*5.f,0,2));float ro=(ns(mul(w,3.f))-.5f)*.10f+(ns(mul(w,8.f))-.5f)*.03f;float s=box(sub(q,V(0,h*.5f-.1f,0)),V(1.56,h*.5f+.1f,.42),.05)+ro;float c=q.y/.62f,g=fabsf(c-floorf(c)-.5f);float bx=q.x/1.1f+.5f*(((int)floorf(c))&1),g2=fabsf(bx-floorf(bx)-.5f);s+=.028f*mx(ss(.455f,.5f,g),ss(.475f,.5f,g2));s=mn(s,box(sub(q,V(0,h+.02f,0)),V(1.60,.11,.50),.03)+ro*.7f);M[WALL]=s;}
 if(k==16){v3 q=l;M[PILLAR]=box(V(q.x*.9f+q.y*.3f,q.y*.95f-q.x*.3f,q.z),V(.24,.17,.20),.03)+(ns(mul(q,7.f))-.5f)*.10f;}
 if(k>=20&&k<=24)swordPart(k,l,M);
 float d=9;for(int i=1;i<NM;i++)d=mn(d,M[i]);return d;}
void init(){SS=styles(2);setup();hairInit();}
void grid(int k,float*o,float s,int nx,int ny,int nz,float*out){
 #pragma omp parallel for schedule(dynamic,2)
 for(int i=0;i<nx;i++)for(int j=0;j<ny;j++)for(int q=0;q<nz;q++){float M[NM];out[((size_t)i*ny+j)*nz+q]=part(k,V(o[0]+i*s,o[1]+j*s,o[2]+q*s),M);}}
void attr(int k,int n,float*P,float*N,float*A){
 #pragma omp parallel for
 for(int i=0;i<n;i++){v3 p=V(P[i*3],P[i*3+1],P[i*3+2]);float M[NM],e=k>=10&&k<20?.02f:k>=20?.0012f:.0025f;v3 g=V(part(k,add(p,V(e,0,0)),M)-part(k,sub(p,V(e,0,0)),M),part(k,add(p,V(0,e,0)),M)-part(k,sub(p,V(0,e,0)),M),part(k,add(p,V(0,0,e)),M)-part(k,sub(p,V(0,0,e)),M));g=nrm(g);N[i*3]=g.x;N[i*3+1]=g.y;N[i*3+2]=g.z;part(k,p,M);int m=1;for(int j=1;j<NM;j++)if(M[j]<M[m])m=j;v3 L=SS.col[m],K=SS.dk[m];v3 b=V(p.x,p.z,p.y);float rim=0;
  if(k==0&&m==TOP){float dd=dot(sub(b,V(0,.30,0)),nrm(V(.80,.60,0)));if(fabsf(dd)<.011f){L=SS.col[GOLD];K=SS.dk[GOLD];}else if(dd>0&&dd<.055f){L=mul(L,1.22f);K=mul(K,1.2f);}if(fabsf(b.y-.165f)<.005f){L=mul(L,.7f);K=mul(K,.7f);}if(b.z<-.02f){ // emblem on his back
    float x=b.x,y=b.y-.31f,r=sqrtf(x*x+y*y);if((r<.070f&&r>.054f)||(fabsf(x)<.0065f&&fabsf(y)<.115f)||(fabsf(y)<.006f&&fabsf(x)<.036f)){L=SS.col[HAIR];K=SS.dk[HAIR];}}}
  if(m==ARMOR){v3 q=sub(b,V(.205,.462,-.005));float yy=q.y*.88f-q.x*.47f;float e=fmodf(fabsf(yy-.02f)*29.4f+.2f,1.f);if(e<.22f){L=SS.col[GOLD];K=SS.dk[GOLD];}}
  if(m==PANTS&&k>=4&&k<20){float s=fabsf(sinf(p.z*21+p.x*16));if(s<.10f){L=mul(L,.8f);K=mul(K,.8f);}}
  if(m==WRAP){if(sinf(p.z*(k==3?175:160)+p.x*(k==3?55:60))<-.80f)L=mix3(K,L,.35f);}
  if(k==6&&p.y<-.022f){L=mul(L,.55f);K=mul(K,.55f);}
  if(m==HAIR&&k==1){v3 h=V(p.x,p.z-.135f,p.y);float an=atan2f(h.x,-h.z+.02f);if(sinf(an*13+h.y*22)<-.80f)L=mix3(L,K,.55f);if(fabsf(h.y-.088f-.012f*sinf(an*17))<.009f)L=V(1,1,1),K=mul(K,1.15f);}
  if(m==GRIP&&k>=20){float q=sinf(p.z*(k==22?150:115)+fabsf(p.y)*(k==22?150:0)+(k==22?0:p.x*70));if(q>.55f){L=mul(L,.62f);K=mul(K,.7f);}}
  if(m==STEEL){float x=p.z,y=-p.y+.050f*x*x;if(y>.010f){L=mul(L,.80f);K=mul(K,.80f);}else if(y<-.024f){L=V(1,1,1);K=mul(K,1.25f);}}
  if(m==TEAL&&k==0){float s=sinf(atan2f(b.z,b.x)*9+b.y*70);if(s<-.86f){L=mix3(L,K,.6f);}}
  if(k==8&&m==BANNER){L=C(0xE9CF9C);K=C(0x9C7480);float y=p.z-.72f,an=atan2f(p.y,p.x);if(fabsf(fmodf(an+6.2832f,1.5708f)-.785f)<.018f){L=mul(L,.72f);K=mul(K,.8f);}float X=fabsf(fmodf(an+6.2832f,3.14159f)-1.5708f)*.37f,Y=y-.22f,r=sqrtf(X*X+Y*Y);if((r<.13f&&r>.105f)||r<.032f){L=C(0xC4574A);K=C(0x7E3048);}}
  if(k==8&&m==BOOT){L=C(0x8A5A44);K=C(0x4E2F44);}
  float*a=A+i*6;a[0]=L.x;a[1]=L.y;a[2]=L.z;a[3]=K.x;a[4]=K.y;a[5]=K.z;}}
// face as a picture: u = across, v = up, in head space
void facetex(int W,unsigned char*o){for(int y=0;y<W;y++)for(int x=0;x<W;x++){float hx=((x+.5f)/W-.5f)*.26f,hy=((y+.5f)/W-.5f)*.26f;v3 p=add(add(add(H,mul(hu,hx)),mul(hv,hy)),mul(hf,.1f));v3 c=V(0,0,0);float al=0;v3 sum=V(0,0,0);for(int s=0;s<9;s++){v3 q=add(add(p,mul(hu,((s%3)-1)*.00017f)),mul(hv,((s/3)-1)*.00017f));if(face(q,&c,2)==2){sum=add(sum,c);al+=1;}}if(al>0)sum=mul(sum,1/al);al/=9;unsigned char*t=o+((size_t)y*W+x)*4;t[0]=cl(sum.x,0,1)*255;t[1]=cl(sum.y,0,1)*255;t[2]=cl(sum.z,0,1)*255;t[3]=al*255;}}
// painted sky wrapped all the way round: x = compass angle, y = height above the horizon (0..90 degrees, bottom row first)
static float an3(float az,float k,float y,float z,int o){return fbm(V(cosf(az)*k+20,y,sinf(az)*k+z+20),o);}
void skytex(int W,int Hh,float el0,float el1,unsigned char*o){Style*S=&SS;
 #pragma omp parallel for schedule(dynamic,4)
 for(int y=0;y<Hh;y++)for(int x=0;x<W;x++){float az=((x+.5f)/W)*6.28318f-3.14159f,e=el0+(el1-el0)*(y+.5f)/Hh,el=sinf(e);float k=cl(el/.62f,0,1);v3 c=k<.42f?mix3(S->skyC,S->skyB,ss(0,.42f,k)):mix3(S->skyB,S->skyA,ss(.42f,1,k));
  float da=(az-SUNAZ)*cosf(e),r=sqrtf(da*da+(e-SUNEL)*(e-SUNEL));c=add(c,mul(V(.26,.22,.10),expf(-r*3.0f)));c=mix3(c,C(0xFFFFF4),1-ss(.060f,.066f,r));
  for(int l=0;l<2;l++){float sc=l?2.6f:4.4f,z=l*9+4;float n=an3(az,sc,el*sc*2.4f+l*3,z,5)+.09f*an3(az,sc*4,el*sc*9.6f,z,3),n2=an3(az-.05f,sc,(el+.030f)*sc*2.4f+l*3,z,5)+.09f*an3(az-.05f,sc*4,(el+.03f)*sc*9.6f,z,3);float th=.500f+fabsf(el-(l?.36f:.18f))*(l?.55f:1.1f);float a=ss(th,th+.045f,n);float lit=ss(-.05f,.05f,n-n2);c=mix3(c,mix3(S->cloudD,S->cloudL,lit),a*.96f);}
  for(int l=1;l>=0;l--){float kx=l?3.1f:4.7f;float q=ns(V(cosf(az)*kx+7+l*5,l*3.f,sinf(az)*kx+7));float st=floorf(q*9)/9;float h=.050f+.075f*(l?1.f:.68f)*ss(.40f,.60f,st)*(.75f+.5f*ns(V(cosf(az)*2+3,l,sinf(az)*2+3)))+.010f*ns(V(cosf(az)*30+40,0,sinf(az)*30+40));v3 m=mix3(mix3(S->dk[WALL],S->col[WALL],.40f+.25f*ss(.4f,.6f,an3(az,14,el*14,3,3))),S->fog,l?.70f:.46f);c=mix3(c,m,1-ss(h-.002f,h+.002f,el));}
  unsigned char*t=o+((size_t)y*W+x)*3;t[0]=cl(c.x,0,1)*255;t[1]=cl(c.y,0,1)*255;t[2]=cl(c.z,0,1)*255;}}
