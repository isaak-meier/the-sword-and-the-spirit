// The mage: her hands, sleeves and spell book, a spirit, and the whole figure as seen from the arena.
#include "parts.c"
enum{ROBE,TRIM,SKINM,INNER,LEATHER,PAGE,HAIRM,SOUL,EYE,NP};
static const int PAL[NP][2]={{0x6B4BC0,0x372A7E},{0xFFD070,0xC27B50},{0xF0B78E,0xB06A78},{0x3A2A78,0x241B55},{0x7A2F4E,0x451C44},{0xFFF6E0,0xC9B2CF},{0x33254F,0x1B1438},{0xBFFFE6,0x62C7CF},{0x1A1433,0x1A1433}};
static float cap3(v3 p,v3 a,v3 b,float r,float s){return rc(p,a,b,r,s);}
static float slab(v3 p,v3 b,float r){return box(p,b,r);}
static float mpart(int k,v3 l,float*M){for(int i=0;i<NP;i++)M[i]=9;
 if(k==2){ // right hand: wrist at 0, fingers along +z, back of the hand up, thumb toward -x. Matches HandRig.cs
  static const float B[4][6]={{-.0270,.0035,.0880,-.085f,.0,.0810},{-.0088,.0055,.0930,-.015f,.0,.0905},{.0092,.0045,.0900,.065f,.0,.0845},{.0255,.0005,.0820,.165f,.0,.0665}};static const float FR[4]={.0082,.0084,.0080,.0071};
  v3 e=V(l.x,l.y*1.16f,l.z);float d=cap3(e,V(0,0,-.075),V(0,0,-.004),.0215,.0205);
  for(int i=0;i<4;i++){v3 a=V(-.0125f+.0085f*i,.001,.004),c=V(B[i][0],B[i][1]-.0015f,B[i][2]-.004f);d=smin(d,cap3(l,a,c,.0135,.0100f-.0006f*i),.014f);}
  d=smin(d,ell(sub(l,V(.021,-.006,.036)),V(.0125,.0125,.034)),.014f);d=smin(d,ell(sub(l,V(-.019,-.008,.038)),V(.0150,.0135,.030)),.014f);d+=.0016f*ss(.034f,.006f,len(sub(l,V(.002,-.016,.052)))); // heel and thumb pads, hollow palm
  float f=9,nail=9;for(int i=0;i<4;i++){v3 a=V(B[i][0],B[i][1],B[i][2]),w=nrm(V(B[i][3],B[i][4],1));float L=B[i][5],r=FR[i];v3 p1=add(a,mul(w,L*.46f)),p2=add(a,mul(w,L*.76f)),p3=add(a,mul(w,L-r*.80f));
   float q=smin(cap3(l,a,p1,r*1.10f,r*.98f),cap3(l,p1,p2,r*.98f,r*.90f),.004f);q=smin(q,cap3(l,p2,p3,r*.90f,r*.72f),.004f);q=smin(q,ell(sub(l,p1),V(r*1.04f,r*1.0f,r*1.2f)),.003f);f=mn(f,smin(q,ell(sub(l,add(a,V(0,.0012,0))),V(r*1.2f,r*1.15f,r*1.4f)),.004f));
   v3 nq=sub(l,add(p3,V(0,r*.46f,-.0010f)));nail=mn(nail,ell(nq,V(r*.56f,r*.34f,r*.95f)));}
  d=smin(d,f,.0065f);
  v3 t0=V(-.0215,-.0090,.0215),tw=nrm(V(-.60,-.10,.79)),t1=add(t0,mul(tw,.036)),t2=add(t1,mul(tw,.030)),t3=add(t2,mul(tw,.0185));float th=smin(cap3(l,t0,t1,.0150,.0108),cap3(l,t1,t2,.0104,.0092),.005f);th=smin(th,cap3(l,t2,t3,.0096,.0070),.004f);d=smin(d,th,.011f);
  v3 up=nrm(V(-.42,.88,-.21));nail=mn(nail,ell(sub(l,add(add(t3,mul(tw,-.001f)),mul(up,.0046f))),V(.0052,.0038,.0088)));
  M[SKINM]=d;M[PAGE]=nail;float r=sqrtf(e.x*e.x+e.y*e.y);M[TRIM]=sqrtf((r-.0232f)*(r-.0232f)+(l.z+.022f)*(l.z+.022f)*.55f)-.0030f;M[TRIM]=mn(M[TRIM],mx(sqrtf((r-.0228f)*(r-.0228f)+(l.z+.0315f)*(l.z+.0315f))-.0016f,-9));
  v3 ra=add(V(B[1][0],B[1][1],B[1][2]),mul(nrm(V(B[1][3],0,1)),.0170f)),rq=sub(l,ra);float rr=sqrtf(rq.x*rq.x+rq.y*rq.y);M[TRIM]=mn(M[TRIM],mx(sqrtf((rr-.0090f)*(rr-.0090f)+rq.z*rq.z*.6f)-.0015f,-9));} // bracelets and a ring
 if(k==3){ // sleeve: cuff opens at z=0, runs back past the elbow, hangs down
  float t=cl(-l.z/.70f,0,1),o=cl(-l.z/.16f,0,1);float R=.046f+.036f*(1-o)*(1-o)+.022f*t;v3 q=V(l.x,l.y+.020f*(1-o)*(1-o),l.z);float a=atan2f(q.y,q.x),r=sqrtf(q.x*q.x*1.08f+q.y*q.y*(q.y<0?1-.36f*(1-o):1.05f));
  R+=.0035f*sinf(a*5+t*9)*(1-t)+.0032f*sinf(l.z*46+a*1.5f)*ss(0,.25f,-l.z);float lip=l.z-.010f*sinf(a+1.2f);
  float sh=mx(fabsf(r-R)-.0032f,mx(lip,-l.z-.70f));M[ROBE]=mx(sh,lip+.013f);M[TRIM]=mx(mx(fabsf(r-R)-.0046f,lip),-lip-.0145f);M[INNER]=mx(mx(fabsf(r-R+.0046f)-.0024f,lip+.003f),-l.z-.66f);}
 if(k==4){ // open book lying on its back: x across, z up the page, y out of the page
  float ax=fabsf(l.x);float s=.16f,c=.987f;v3 q=V(ax*c+l.y*s-.0f,l.y*c-ax*s,l.z); // halves tilt toward the reader
  float cov=slab(sub(q,V(.093,-.022,0)),V(.090,.0042,.128),.004);cov=mn(cov,cap3(l,V(0,-.026,-.124),V(0,-.026,.124),.0135,.0135));M[LEATHER]=cov;
  float curve=.022f*sqrtf(cl(1-ax/.175f,0,1))*ss(0,.022f,ax)+.004f;float pg=mx(mx(q.y-(-.016f+curve),-(q.y+.0185f)),mx(q.x-.170f,fabsf(l.z)-.117f));M[PAGE]=mx(pg*.8f,-ax*.4f-.0005f);
  float g=9;for(int i=-1;i<2;i+=2){v3 w=sub(q,V(.170,-.022,.115f*i));g=mn(g,mx(slab(w,V(.022,.0062,.022),.004),-(w.x+w.z*i+.004f)*.7f));}M[TRIM]=g;M[TRIM]=mn(M[TRIM],mx(fabsf(ax-.0f)-.003f,mx(fabsf(l.z+.128f)-.028f,fabsf(l.y+.012f)-.0012f)));}
 if(k==5){ // spirit: a round little ghost with two ears and a curl of a tail
  float w=.012f*sinf(atan2f(l.z,l.x)*5)*ss(.16f,.0f,l.y);float d=smin(ell(sub(l,V(0,.25,0)),V(.175,.17,.165)),cap3(l,V(0,.17,0),V(0,.05,-.02),.150,.105),.06f)+w;for(int i=-1;i<2;i+=2)d=smin(d,cap3(l,V(.085f*i,.35,-.01),V(.125f*i,.50,-.05),.050,.012),.03f);d=smin(d,cap3(l,V(0,.10,-.12),V(.05,.20,-.27),.05,.010),.04f);M[SOUL]=mx(d,-l.y);
  for(int i=-1;i<2;i+=2){v3 q=sub(l,V(.066f*i,.265,.150));M[EYE]=mn(M[EYE],ell(q,V(.021,.036,.020)));}}
 if(k==6){ // the whole mage, 1.75 tall, facing +z, robe ending in the air
  v3 b=l;float an=atan2f(b.z,b.x),r=sqrtf(b.x*b.x+b.z*b.z*1.1f);float t=cl((1.02f-b.y)/1.02f,0,1);float R=.115f+.26f*powf(t,1.15f)+.022f*sinf(an*7+t*3)*t;float hem=.06f+.07f*sinf(an*3+1)+.05f*sinf(an*5);
  float rb=mx((r-R)*.82f,mx(b.y-1.04f,hem-b.y));rb=mx(rb,-(mx((r-R+.03f),b.y-.7f)));float up=cap3(b,V(0,1.0,0),V(0,1.30,-.005),.108,.118);up=smin(up,cap3(b,V(-.13,1.34,-.01),V(.13,1.34,-.01),.062,.062),.06f);rb=smin(rb,up,.05f);
  // shoulders of the cloak, then the sleeves: his-left arm carries the book, her right reaches out
  rb=smin(rb,cap3(b,V(.16,1.33,0),V(.22,1.10,.12),.062,.070),.03f);rb=smin(rb,cap3(b,V(.22,1.10,.12),V(.13,1.10,.33),.066,.105),.03f);rb=smin(rb,cap3(b,V(-.16,1.33,0),V(-.30,1.16,.12),.062,.070),.03f);rb=smin(rb,cap3(b,V(-.30,1.16,.12),V(-.34,1.20,.38),.066,.105),.03f);M[ROBE]=rb;
  M[SKINM]=mn(cap3(b,V(.13,1.11,.36),V(.11,1.12,.44),.030,.034),cap3(b,V(-.34,1.21,.40),V(-.345,1.25,.53),.030,.018));M[SKINM]=mn(M[SKINM],cap3(b,V(0,1.36,0),V(0,1.48,.01),.045,.045));
  v3 h=sub(b,V(0,1.585,.01));float hd=ell(sub(h,V(0,.0,0)),V(.082,.105,.095));hd=smin(hd,rc(h,V(0,-.04,.02),V(0,-.095,.05),.060,.020),.04f);M[SKINM]=mn(M[SKINM],hd);
  float ha=ell(sub(h,V(0,.022,-.018)),V(.100,.112,.110));ha=mx(ha,-mx(.030f-h.z,h.y-.045f));ha=smin(ha,cap3(h,V(0,-.02,-.075),V(.02,-.42,-.12),.085,.075),.04f);ha=smin(ha,cap3(h,V(.02,-.42,-.12),V(-.05,-.86,-.24),.075,.012),.04f);for(int i=-1;i<2;i+=2)ha=smin(ha,cap3(h,V(.085f*i,.02,.02),V(.095f*i,-.24,.055),.026,.010),.015f);M[HAIRM]=ha+.004f*sinf(atan2f(h.x,-h.z)*11);
  float hr=sqrtf(h.x*h.x+(h.z-.0f)*(h.z-.0f));M[TRIM]=mx(sqrtf((hr-.112f)*(hr-.112f)+(h.y-.052f-.12f*h.z)*(h.y-.052f-.12f*h.z))-.009f,-9);M[TRIM]=mn(M[TRIM],ell(sub(h,V(0,.085,.112)),V(.016,.036,.012)));M[TRIM]=mn(M[TRIM],mx(sqrtf((r-.128f)*(r-.128f)+(b.y-1.03f)*(b.y-1.03f))-.017f,-9));
  v3 q=sub(b,V(.09,1.17,.46));q=V(q.x,q.y*.85f+q.z*.52f,q.z*.85f-q.y*.52f);float ax=fabsf(q.x);M[LEATHER]=slab(V(ax-.085f,q.y-.10f*ax,q.z),V(.085,.008,.115),.005);M[PAGE]=slab(V(ax-.078f,q.y-.012f-.10f*ax,q.z),V(.074,.010,.104),.005);
  for(int i=-1;i<2;i+=2)M[EYE]=mn(M[EYE],ell(sub(h,V(.034f*i,-.008,.088)),V(.012,.017,.012)));}
 float d=9;for(int i=0;i<NP;i++)d=mn(d,M[i]);return d;}
void mgrid(int k,float*o,float s,int nx,int ny,int nz,float*out){
 #pragma omp parallel for schedule(dynamic,2)
 for(int i=0;i<nx;i++)for(int j=0;j<ny;j++)for(int q=0;q<nz;q++){float M[NP];out[((size_t)i*ny+j)*nz+q]=mpart(k,V(o[0]+i*s,o[1]+j*s,o[2]+q*s),M);}}
void mattr(int k,int n,float*P,float*N,float*A){
 #pragma omp parallel for
 for(int i=0;i<n;i++){v3 p=V(P[i*3],P[i*3+1],P[i*3+2]);float M[NP],e=k>=5?.004f:k==2?.0005f:.0008f;v3 g=V(mpart(k,add(p,V(e,0,0)),M)-mpart(k,sub(p,V(e,0,0)),M),mpart(k,add(p,V(0,e,0)),M)-mpart(k,sub(p,V(0,e,0)),M),mpart(k,add(p,V(0,0,e)),M)-mpart(k,sub(p,V(0,0,e)),M));g=nrm(g);N[i*3]=g.x;N[i*3+1]=g.y;N[i*3+2]=g.z;mpart(k,p,M);int m=0;for(int j=1;j<NP;j++)if(M[j]<M[m])m=j;v3 L=C(PAL[m][0]),K=C(PAL[m][1]);
  if(k==2&&m==PAGE){L=C(0xFFD3C4);K=C(0xC98A93);}
if(k==3&&m==ROBE){float a=atan2f(p.y,p.x),lip=p.z-.010f*sinf(a+1.2f);if(lip<-.026f&&lip>-.0315f){L=C(0xFFD070);K=C(0xC27B50);}else if(lip>-.026f){L=mul(L,1.22f);K=mul(K,1.25f);}}
  if(k==4&&m==PAGE&&g.y>.55f){float ax=fabsf(p.x)-.092f,z=p.z;float rr=sqrtf(ax*ax+(z-.0f)*(z-.0f));if(p.x>0){float an=fmodf(z/.0115f+20,1.f);if(fabsf(z)<.092f&&fabsf(ax)<.058f-.022f*(ns(V(floorf(z/.0115f)*3.7f,2,1))>.62f)&&an<.34f){L=C(0xB08A9A);K=C(0x80607F);}}else if((rr<.056f&&rr>.0515f)||(rr<.044f&&rr>.041f)||(rr<.052f&&fabsf(sinf(atan2f(z,ax)*3))*rr<.0022f)){L=C(0xA0628C);K=C(0x70447A);}}
  if(k==4&&m==PAGE&&g.y<=.55f&&sinf(p.y*1300)>.1f){L=mul(L,.86f);K=mul(K,.86f);}
  if(k==5&&m==SOUL){float y=p.y;if(y<.12f){L=mix3(L,V(1,1,1),.4f);}if(fabsf(p.x)<.115f&&fabsf(p.x)>.08f&&fabsf(y-.205f)<.018f&&p.z>.09f){L=C(0xFFB3B8);K=C(0xC77FA6);}}
  if(k==6&&m==ROBE){float an=atan2f(p.z,p.x),hem=.06f+.07f*sinf(an*3+1)+.05f*sinf(an*5);if(p.y<1.0f&&((p.y-hem<.05f&&p.y-hem>.022f))){L=C(0xFFD070);K=C(0xC27B50);}else if(p.y<1.0f&&fabsf(p.x)<.035f&&p.z>0){L=C(0xF4ECFF);K=C(0xA99BD8);}else if(p.y<1.0f&&fabsf(fabsf(p.x)-.045f)<.010f&&p.z>0){L=C(0xFFD070);K=C(0xC27B50);}}
  float*a=A+i*6;a[0]=mn(L.x,1);a[1]=mn(L.y,1);a[2]=mn(L.z,1);a[3]=mn(K.x,1);a[4]=mn(K.y,1);a[5]=mn(K.z,1);}}
