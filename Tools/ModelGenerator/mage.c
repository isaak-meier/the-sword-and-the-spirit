// The mage: her hands, sleeves and spell book, a spirit, and the whole figure as seen from the arena.
#include "parts.c"
enum{ROBE,TRIM,SKINM,INNER,LEATHER,PAGE,HAIRM,SOUL,EYE,NP};
static const int PAL[NP][2]={{0x6B4BC0,0x372A7E},{0xFFD070,0xC27B50},{0xF0B78E,0xB06A78},{0x3A2A78,0x241B55},{0x7A2F4E,0x451C44},{0xFFF6E0,0xC9B2CF},{0x33254F,0x1B1438},{0xBFFFE6,0x62C7CF},{0x1A1433,0x1A1433}};
static float cap3(v3 p,v3 a,v3 b,float r,float s){return rc(p,a,b,r,s);}
static float slab(v3 p,v3 b,float r){return box(p,b,r);}
static float mpart(int k,v3 l,float*M){for(int i=0;i<NP;i++)M[i]=9;
 if(k==0){M[SKINM]=smin(cap3(l,V(0,0,0),V(0,0,.034),.0092,.0084),ell(sub(l,V(0,0,.0)),V(.0098,.0094,.0098)),.004f);}                      // finger bone
 if(k==1){M[SKINM]=smin(cap3(l,V(0,0,0),V(0,-.0008,.022),.0084,.0066),ell(sub(l,V(0,0,.0)),V(.0088,.0086,.009)),.004f);M[PAGE]=ell(sub(l,V(0,.0058,.0215)),V(.0046,.0026,.0072));} // fingertip and nail
 if(k==2){ // palm: wrist at 0, knuckles at z=.088, back of the hand up
  float d=slab(sub(l,V(0,0,.050)),V(.036,.0125,.036),.012);d=smin(d,cap3(l,V(0,0,-.03),V(0,0,.02),.0235,.026),.020f);for(int i=0;i<4;i++)d=smin(d,ell(sub(l,V(-.0285f+.019f*i,.004f,.084f-.004f*fabsf(i-1.3f))),V(.0105,.0095,.011)),.008f);d=smin(d,ell(sub(l,V(0,-.009,.030)),V(.034,.012,.030)),.012f);for(int i=0;i<4;i++)d+=-.0010f*ss(.004f,0,fabsf(l.x-(-.0285f+.019f*i)))*(l.y>0)*ss(.03f,.06f,l.z);M[SKINM]=d;
  float r=sqrtf(l.x*l.x*.86f+l.y*l.y*1.15f);M[TRIM]=sqrtf((r-.0262f)*(r-.0262f)+(l.z+.012f)*(l.z+.012f)*.5f)-.0032f;}                         // bracelet
 if(k==3){ // sleeve: cuff opens at z=0, elbow at z=-.40, hangs down
  float t=cl(-l.z/.40f,0,1),R=.090f-.040f*sqrtf(t);v3 q=V(l.x,l.y+.030f*(1-t)*(1-t)+.012f*t,l.z);float a=atan2f(q.y,q.x),r=sqrtf(q.x*q.x*1.12f+q.y*q.y*(q.y<0?.62f:1.05f));R+=.0055f*sinf(a*6+t*5)*(1-t*.7f)+.004f*sinf(t*22+a*2)*t;
  float sh=mx(fabsf(r-R)-.0042f,mx(l.z-.012f*sinf(a*2)-.004f,-l.z-.40f));M[ROBE]=mx(sh,l.z+.020f);M[TRIM]=mx(mx(fabsf(r-R)-.0060f,l.z-.012f*sinf(a*2)-.004f),-l.z-.022f);M[INNER]=mx(mx(fabsf(r-R+.0060f)-.0030f,l.z+.004f),-l.z-.38f);}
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
 for(int i=0;i<n;i++){v3 p=V(P[i*3],P[i*3+1],P[i*3+2]);float M[NP],e=k>=5?.004f:.0008f;v3 g=V(mpart(k,add(p,V(e,0,0)),M)-mpart(k,sub(p,V(e,0,0)),M),mpart(k,add(p,V(0,e,0)),M)-mpart(k,sub(p,V(0,e,0)),M),mpart(k,add(p,V(0,0,e)),M)-mpart(k,sub(p,V(0,0,e)),M));g=nrm(g);N[i*3]=g.x;N[i*3+1]=g.y;N[i*3+2]=g.z;mpart(k,p,M);int m=0;for(int j=1;j<NP;j++)if(M[j]<M[m])m=j;v3 L=C(PAL[m][0]),K=C(PAL[m][1]);
  if(k==1&&m==PAGE){L=C(0xFFD9C8);K=C(0xC98A93);}
  if(k==3&&m==ROBE){float t=-p.z/.40f;float a=atan2f(p.y,p.x);if(fabsf(p.z+.052f)<.0028f){L=C(0xFFD070);K=C(0xC27B50);}else if(p.z>-.052f&&fabsf(sinf(a*7))*.022f>fabsf(p.z+.037f)*1.6f){L=mul(L,1.28f);K=mul(K,1.3f);}(void)t;}
  if(k==4&&m==PAGE&&g.y>.55f){float ax=fabsf(p.x)-.092f,z=p.z;float rr=sqrtf(ax*ax+(z-.0f)*(z-.0f));if(p.x>0){float an=fmodf(z/.0115f+20,1.f);if(fabsf(z)<.092f&&fabsf(ax)<.058f-.022f*(ns(V(floorf(z/.0115f)*3.7f,2,1))>.62f)&&an<.34f){L=C(0xB08A9A);K=C(0x80607F);}}else if((rr<.056f&&rr>.0515f)||(rr<.044f&&rr>.041f)||(rr<.052f&&fabsf(sinf(atan2f(z,ax)*3))*rr<.0022f)){L=C(0xA0628C);K=C(0x70447A);}}
  if(k==4&&m==PAGE&&g.y<=.55f&&sinf(p.y*2600)>.1f){L=mul(L,.86f);K=mul(K,.86f);}
  if(k==5&&m==SOUL){float y=p.y;if(y<.12f){L=mix3(L,V(1,1,1),.4f);}if(fabsf(p.x)<.115f&&fabsf(p.x)>.08f&&fabsf(y-.205f)<.018f&&p.z>.09f){L=C(0xFFB3B8);K=C(0xC77FA6);}}
  if(k==6&&m==ROBE){float an=atan2f(p.z,p.x),hem=.06f+.07f*sinf(an*3+1)+.05f*sinf(an*5);if(p.y<1.0f&&((p.y-hem<.05f&&p.y-hem>.022f))){L=C(0xFFD070);K=C(0xC27B50);}else if(p.y<1.0f&&fabsf(p.x)<.035f&&p.z>0){L=C(0xF4ECFF);K=C(0xA99BD8);}else if(p.y<1.0f&&fabsf(fabsf(p.x)-.045f)<.010f&&p.z>0){L=C(0xFFD070);K=C(0xC27B50);}}
  float*a=A+i*6;a[0]=mn(L.x,1);a[1]=mn(L.y,1);a[2]=mn(L.z,1);a[3]=mn(K.x,1);a[4]=mn(K.y,1);a[5]=mn(K.z,1);}}
