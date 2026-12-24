#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <omp.h>
typedef struct{float x,y,z;}v3;
static inline v3 V(float x,float y,float z){v3 a={x,y,z};return a;}
static inline v3 add(v3 a,v3 b){return V(a.x+b.x,a.y+b.y,a.z+b.z);} static inline v3 sub(v3 a,v3 b){return V(a.x-b.x,a.y-b.y,a.z-b.z);}
static inline v3 mul(v3 a,float k){return V(a.x*k,a.y*k,a.z*k);} static inline float dot(v3 a,v3 b){return a.x*b.x+a.y*b.y+a.z*b.z;}
static inline v3 cross(v3 a,v3 b){return V(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);} static inline float len(v3 a){return sqrtf(dot(a,a));}
static inline v3 nrm(v3 a){return mul(a,1/(len(a)+1e-9f));} static inline v3 mix3(v3 a,v3 b,float k){return add(a,mul(sub(b,a),k));}
static inline float cl(float v,float a,float b){return v<a?a:v>b?b:v;} static inline float ss(float a,float b,float x){x=cl((x-a)/(b-a),0,1);return x*x*(3-2*x);}
static inline float mn(float a,float b){return a<b?a:b;} static inline float mx(float a,float b){return a>b?a:b;}
static inline float smin(float a,float b,float k){float h=mx(k-fabsf(a-b),0)/k;return mn(a,b)-h*h*k*.25f;}
static inline float hsh(int x,int y,int z){unsigned h=x*374761393u+y*668265263u+z*2147483647u;h=(h^(h>>13))*1274126177u;return ((h^(h>>16))&0xffffff)/16777215.f;}
static float ns(v3 p){int x=floorf(p.x),y=floorf(p.y),z=floorf(p.z);float a=p.x-x,b=p.y-y,c=p.z-z;a=a*a*(3-2*a);b=b*b*(3-2*b);c=c*c*(3-2*c);
#define L(q,r,k) ((q)+((r)-(q))*(k))
 return L(L(L(hsh(x,y,z),hsh(x+1,y,z),a),L(hsh(x,y+1,z),hsh(x+1,y+1,z),a),b),L(L(hsh(x,y,z+1),hsh(x+1,y,z+1),a),L(hsh(x,y+1,z+1),hsh(x+1,y+1,z+1),a),b),c);}
static float fbm(v3 p,int o){float s=0,a=.5;for(int i=0;i<o;i++){s+=a*ns(p);p=add(mul(p,2.03f),V(3.1,7.7,1.3));a*=.5f;}return s;}
static float rc(v3 p,v3 a,v3 b,float r1,float r2){v3 ba=sub(b,a);float l2=dot(ba,ba),rr=r1-r2,a2=l2-rr*rr,il2=1/l2;v3 pa=sub(p,a);float y=dot(pa,ba),z=y-l2;v3 xx=sub(mul(pa,l2),mul(ba,y));float x2=dot(xx,xx),y2=y*y*l2,z2=z*z*l2;float k=(rr>0?1:rr<0?-1:0)*rr*rr*x2;
 if((z>0?1:-1)*a2*z2>k)return sqrtf(x2+z2)*il2-r2; if((y>0?1:-1)*a2*y2<k)return sqrtf(x2+y2)*il2-r1; return (sqrtf(x2*a2*il2)+y*rr)*il2-r1;}
static float ell(v3 p,v3 r){v3 q=V(p.x/r.x,p.y/r.y,p.z/r.z),s=V(q.x/r.x,q.y/r.y,q.z/r.z);float k0=len(q),k1=len(s);return k0*(k0-1)/(k1+1e-6f);}
static float box(v3 p,v3 b,float r){v3 q=V(fabsf(p.x)-b.x+r,fabsf(p.y)-b.y+r,fabsf(p.z)-b.z+r);v3 m=V(mx(q.x,0),mx(q.y,0),mx(q.z,0));return len(m)+mn(mx(q.x,mx(q.y,q.z)),0)-r;}
enum{SKIN=1,TOP,PANTS,WRAP,BOOT,TEAL,HAIR,STEEL,GRIP,GOLD,ARMOR,STONE,PILLAR,WALL,BANNER,NM};
// head frame
static v3 H,hf,hu,hv; static v3 toHead(v3 p){v3 d=sub(p,H);return V(dot(d,hu),dot(d,hv),dot(d,hf));}
typedef struct{v3 a,d,w,n;float l,hw0,hw1;}Seg; static Seg seg[400];static int rs[8],re_[8],nr=0,nseg=0;static v3 rcn[8];static float rrd[8];
static v3 crom(v3*p,int n,float t){int i=(int)t;if(i>n-2)i=n-2;float f=t-i;v3 a=p[i>0?i-1:0],b=p[i],c=p[i+1],d=p[i+2<n?i+2:n-1];float f2=f*f,f3=f2*f;return mul(add(add(mul(b,2),mul(sub(c,a),f)),add(mul(add(sub(mul(a,2),mul(b,5)),sub(mul(c,4),d)),f2),mul(add(sub(mul(b,3),a),sub(d,mul(c,3))),f3))),.5f);}
static void ribbon(v3*p,int n,int m,float w0,float w1,v3 wd,float tw){rs[nr]=nseg;v3 c=V(0,0,0);for(int i=0;i<m;i++){v3 a=crom(p,n,(n-1)*(float)i/m),b=crom(p,n,(n-1)*(float)(i+1)/m);Seg*s=&seg[nseg++];s->a=a;s->l=len(sub(b,a));s->d=nrm(sub(b,a));float an=tw*sinf(i*.42f);v3 w=nrm(sub(wd,mul(s->d,dot(wd,s->d))));v3 q=cross(s->d,w);s->w=add(mul(w,cosf(an)),mul(q,sinf(an)));s->n=cross(s->d,s->w);s->hw0=w0+(w1-w0)*i/m;s->hw1=w0+(w1-w0)*(i+1)/m;c=add(c,mul(a,1.f/m));}re_[nr]=nseg;float r=0;for(int i=rs[nr];i<nseg;i++)r=mx(r,len(sub(seg[i].a,c))+.25f);rcn[nr]=c;rrd[nr]=r;nr++;}
static float ribs(v3 p,int k){float b=len(sub(p,rcn[k]))-rrd[k];if(b>.1f)return b;float d=9;for(int i=rs[k];i<re_[k];i++){Seg*s=&seg[i];v3 q=sub(p,s->a);float y=dot(q,s->d),f=cl(y/s->l,0,1);float hw=s->hw0+(s->hw1-s->hw0)*f;v3 e=V(mx(fabsf(y-s->l*.5f)-s->l*.5f,0),mx(fabsf(dot(q,s->w))-hw,0),mx(fabsf(dot(q,s->n))-.004f,0));d=mn(d,len(e)-.005f);}return d;}
static float hairS[24][10];static int nh=0;
static void spike(float a,float b,float c,float d,float e,float f,float g,float h,float i,float r){float t[10]={a,b,c,d,e,f,g,h,i,r};memcpy(hairS[nh++],t,40);}
static v3 hand,bd,bw,bn; // sword frame
static void setup(){H=V(-.095,1.60,.225);hf=nrm(V(-.40,-.13,.90));hu=nrm(cross(V(.10,1,0),hf));hv=cross(hf,hu);
 v3 a[]={V(.02,1.45,.04),V(.24,1.50,-.10),V(.52,1.42,-.20),V(.84,1.54,-.28),V(1.16,1.47,-.36),V(1.50,1.63,-.44)};ribbon(a,6,30,.055,.105,V(0,1,.25),.55);
 v3 b[]={V(.02,1.43,.02),V(.20,1.36,-.16),V(.44,1.27,-.30),V(.70,1.33,-.42),V(.95,1.20,-.50)};ribbon(b,5,24,.05,.085,V(0,1,-.2),.6);
 v3 c[]={V(.10,.99,.12),V(.25,.90,.02),V(.42,.80,-.12),V(.62,.80,-.22),V(.80,.68,-.30)};ribbon(c,5,22,.04,.075,V(.1,1,.3),.5);
 v3 d[]={V(-.10,.98,.10),V(-.17,.84,.16),V(-.20,.68,.12),V(-.27,.56,.17)};ribbon(d,4,18,.055,.085,V(1,.1,.2),.35);
 // hair: root, bend, tip (head frame: right, up, forward), radius. Wind blows to screen right.
 spike(-.055,.085,.075,-.075,.045,.115,-.078,-.030,.112,.030); spike(-.020,.095,.085,-.030,.050,.125,-.042,-.018,.128,.030); spike(.015,.10,.085,.020,.055,.125,.004,.002,.132,.028); spike(.045,.09,.08,.066,.045,.11,.062,-.035,.108,.030);
 spike(-.085,.05,.03,-.108,.0,.05,-.100,-.085,.055,.030); spike(.085,.05,.03,.112,.0,.045,.108,-.075,.05,.030);
 spike(-.06,.11,.02,-.075,.17,.0,-.045,.215,-.03,.042); spike(-.01,.125,.02,.0,.19,-.005,.055,.235,-.04,.045); spike(.045,.115,.02,.085,.17,.0,.15,.20,-.03,.043); spike(.075,.08,.0,.135,.115,-.02,.21,.125,-.05,.042);
 spike(-.03,.11,-.05,-.01,.18,-.09,.06,.22,-.14,.045); spike(.04,.10,-.05,.10,.15,-.09,.19,.17,-.13,.045); spike(.08,.04,-.04,.15,.055,-.07,.235,.045,-.10,.042); spike(.07,-.01,-.06,.13,-.02,-.09,.205,-.045,-.11,.038); spike(.0,.06,-.09,.05,.08,-.15,.13,.09,-.21,.045); spike(-.06,.03,-.08,-.06,.0,-.13,-.01,-.03,-.18,.042); spike(.04,-.04,-.08,.09,-.075,-.11,.15,-.12,-.12,.036); spike(-.085,.08,.0,-.12,.11,-.02,-.125,.15,-.05,.034);
 hand=V(-.745,1.15,.37);bd=nrm(V(-.93,-.13,.22));bw=nrm(cross(bd,V(.15,1,.35)));bn=cross(bd,bw);}
static float D[NM]; // last evaluated distances
#pragma omp threadprivate(D)
static float body(v3 p,int full){float bs=len(V((p.x+.05f)*.72f,p.y-.95f,p.z*.9f))-1.18f; if(full)for(int i=0;i<NM;i++)D[i]=9; if(bs>.2f)return bs;
 float sk,tp,pa,wr,bo,te,ha,st,gr,go,ar;
 // arms
 v3 Rs=V(-.245,1.365,.085),Re=V(-.50,1.275,.235),Rh=hand,Ls=V(.175,1.375,.10),Le=V(.415,1.205,-.06),Lh=V(.505,.975,.115);
 sk=rc(p,Rs,Re,.066,.043);sk=smin(sk,ell(sub(p,V(-.375,1.335,.165)),V(.085,.056,.062)),.03f);sk=smin(sk,rc(p,Re,mix3(Re,Rh,.45f),.044,.05),.02f);
 float l=rc(p,Ls,Le,.066,.043);l=smin(l,ell(sub(p,V(.30,1.30,.035)),V(.07,.075,.06)),.03f);l=smin(l,rc(p,Le,mix3(Le,Lh,.4f),.044,.049),.02f);sk=mn(sk,l);
 sk=mn(sk,rc(p,V(-.055,1.38,.115),V(-.085,1.53,.185),.056,.050));
 v3 h=toHead(p);float hd=ell(sub(h,V(0,.022,-.012)),V(.086,.110,.103));hd=smin(hd,rc(h,V(0,-.035,.022),V(0,-.103,.058),.066,.020),.045f);hd=smin(hd,rc(h,V(0,.0,.092),V(0,-.036,.116),.006,.009),.018f);hd=mn(hd,ell(sub(V(fabsf(h.x),h.y,h.z),V(.088,-.012,-.005)),V(.012,.028,.018)));sk=mn(sk,hd);
 // top
 tp=rc(p,V(0,.95,.02),V(-.02,1.08,.045),.118,.108);tp=smin(tp,rc(p,V(-.02,1.08,.045),V(-.04,1.27,.09),.106,.142),.05f);tp=smin(tp,rc(p,V(-.20,1.345,.09),V(.13,1.355,.10),.078,.078),.07f);tp=smin(tp,ell(sub(p,V(-.115,1.285,.165)),V(.10,.062,.046)),.07f);tp=smin(tp,ell(sub(p,V(.04,1.288,.168)),V(.10,.062,.046)),.07f);
 // pants
 float n1=.007f*sinf(p.y*42+p.x*30)*sinf(p.z*26+p.y*9);
 pa=rc(p,V(-.01,.93,.02),V(0,.86,.02),.125,.13);float lg=rc(p,V(.085,.85,.05),V(.31,.545,.405),.118,.098);lg=smin(lg,rc(p,V(.31,.545,.405),V(.34,.285,.40),.097,.094),.03f);pa=smin(pa,lg,.05f);
 lg=rc(p,V(-.085,.85,0),V(-.36,.515,.035),.118,.098);lg=smin(lg,rc(p,V(-.36,.515,.035),V(-.52,.29,-.17),.097,.092),.03f);pa=smin(pa,lg,.05f)+n1;
 // wraps: shins, forearms, waist folds
 wr=mn(rc(p,V(.34,.27,.40),V(.348,.10,.395),.058,.047),rc(p,V(-.52,.285,-.175),V(-.635,.115,-.325),.058,.047));
 wr=mn(wr,rc(p,mix3(Re,Rh,.42f),mix3(Re,Rh,.86f),.0565,.041));wr=mn(wr,rc(p,mix3(Le,Lh,.38f),mix3(Le,Lh,.84f),.0555,.041));
 wr+=.0025f*sinf(dot(p,V(-60,170,40)));
 bo=smin(rc(p,V(.35,.075,.37),V(.375,.045,.60),.056,.042),rc(p,V(.348,.12,.39),V(.35,.06,.36),.05,.055),.03f);bo=mn(bo,smin(rc(p,V(-.645,.075,-.35),V(-.745,.045,-.145),.056,.042),rc(p,V(-.63,.13,-.33),V(-.65,.06,-.36),.05,.055),.03f));
 // gloves
 v3 q=sub(p,hand);q=V(dot(q,bd),dot(q,bw),dot(q,bn));bo=mn(bo,box(q,V(.048,.036,.040),.022)-.003f*sinf(q.x*150));q=sub(p,Lh);bo=mn(bo,smin(ell(q,V(.042,.048,.046)),rc(p,mix3(Le,Lh,.86f),Lh,.034,.034),.02f));
 // scarf and sash
 q=sub(p,V(-.055,1.445,.135));q=V(q.x,q.y*.95f+q.z*-.28f+q.x*.10f,q.z*.95f+q.y*.28f);float tr=sqrtf(q.x*q.x*.92f+q.z*q.z);te=sqrtf((tr-.088f)*(tr-.088f)+q.y*q.y*.55f)-.040f+.006f*sinf(atan2f(q.z,q.x)*7+q.y*60);
 for(int i=0;i<4;i++)te=mn(te,ribs(p,i));q=sub(p,V(-.005,.985,.03));tr=sqrtf(q.x*q.x*.95f+q.z*q.z*1.1f);te=mn(te,sqrtf(mx(fabsf(tr-.122f)-.008f,0)*mx(fabsf(tr-.122f)-.008f,0)+mx(fabsf(q.y+.06f*q.x)-.035f,0)*mx(fabsf(q.y+.06f*q.x)-.035f,0))-.008f+.003f*sinf(q.y*120));
 // hair
 ha=ell(sub(h,V(0,.040,-.022)),V(.100,.106,.110));ha=mx(ha,-mx(.024f-h.z,h.y-.066f));
 for(int i=0;i<nh;i++){float*s=hairS[i];v3 a=V(s[0],s[1],s[2]),b=V(s[3],s[4],s[5]),c=V(s[6],s[7],s[8]);ha=smin(ha,smin(rc(h,a,b,s[9],s[9]*.72f),rc(h,b,c,s[9]*.72f,.0015f),.012f),.010f);}
 // sword
 q=sub(p,hand);v3 b=V(dot(q,bd),dot(q,bw),dot(q,bn));float x=b.x-.085f,curve=.055f*x*x;float wd=.036f-.004f*x;float tipc=x-1.17f+(b.y+curve+.036f)*1.1f;v3 e=V(mx(-x,mx(tipc,0)),mx(fabsf(b.y+curve)-wd,0),mx(fabsf(b.z)-.006f*cl(1-(b.y+curve)/wd*.8f,.1f,1.4f),0));st=len(e)-.0015f;st=mx(st,tipc);
 gr=rc(p,add(hand,mul(bd,-.19f)),add(hand,mul(bd,.07f)),.017,.018)+.0015f*sinf(b.x*230+b.y*90);
 v3 g=V(b.x-.078f,b.y,b.z);go=box(g,V(.009,.062,.036),.008);go=mn(go,ell(sub(b,V(-.195f,0,0)),V(.014,.022,.022)));go=mn(go,box(sub(p,V(-.015,.985,.165)),V(.032,.030,.010),.008));
 // shoulder armour (his left) + strap
 q=sub(p,V(.205,1.40,.095));q=V(q.x*.88f+q.y*.47f,q.y*.88f-q.x*.47f,q.z);ar=9;for(int i=0;i<3;i++){v3 k=sub(q,V(-.012f+.030f*i,.012f-.034f*i,0));float d=fabsf(ell(k,V(.088f-.006f*i,.074f,.094f-.006f*i)))-.006f;d=mx(d,-(k.y+.006f));ar=mn(ar,d);}
 float m[NM]={9,sk,tp,pa,wr,bo,te,ha,st,gr,go,ar,9,9,9,9};float d=9;for(int i=1;i<=ARMOR;i++)d=mn(d,m[i]);if(full)memcpy(D,m,sizeof m);return d;}
static float PL[8][4]={{2.75,-2.1,5.6,.50},{-3.35,-3.2,5.6,.52},{-6.3,-5.5,3.1,.55},{5.7,-5.6,5.6,.55},{.9,-7.4,5.6,.55},{-1.9,-8.6,2.3,.55},{3.4,-9.0,3.4,.5},{-4.4,-9.6,5.6,.5}};
static float env(v3 p,int full){float fl=p.y;if(p.y<.12f){float r=sqrtf(p.x*p.x+(p.z+3)*(p.z+3)),a=atan2f(p.x,p.z+3);float ri=r/1.15f,k=floorf(ri);float f=fabsf(ri-k-.5f);float n=6+floorf(k)*5;float s=a/6.2832f*n+k*.37f;float g=fabsf(s-floorf(s)-.5f);float j=mn((.5f-f)*1.15f,(.5f-g)*6.2832f*r/n);fl=p.y+.018f*(1-ss(0,.022f,j))-.010f*(hsh((int)k,(int)floorf(s),3)-.5f);}
 float pi=9,wa=9,ba=9;for(int i=0;i<8;i++){v3 q=V(p.x-PL[i][0],p.y,p.z-PL[i][1]);float r0=sqrtf(q.x*q.x+q.z*q.z),h=PL[i][2],R=PL[i][3];float bd_=mx(r0-R*1.75f,q.y-h-.6f);if(bd_>.4f){pi=mn(pi,bd_);continue;}
  float an=atan2f(q.z,q.x);float oct=r0*cosf(fabsf(fmodf(an+6.2832f,.7854f)-.3927f))/cosf(.3927f)*.97f;float dr=q.y/1.05f+hsh(i,1,1);float g=fabsf(dr-floorf(dr)-.5f);float rough=(ns(mul(p,5.f))-.5f)*.035f+(ns(mul(p,1.7f))-.5f)*.05f;
  float top=h+(h<5?.55f*ns(V(q.x*3+i*7,1,q.z*3))-.2f:0);float s=mx(oct-R*(1-.05f*q.y/h)+.028f*ss(.455f,.5f,g)+rough,q.y-top)*.8f;
  s=mn(s,box(sub(q,V(0,.17,0)),V(R*1.45f,.18,R*1.45f),.03)+rough*.7f);s=mn(s,mx(oct-R*1.22f,fabsf(q.y-.45f)-.10f)+rough*.5f);
  if(h>5){s=mn(s,box(sub(q,V(0,h+.18f,0)),V(R*1.5f,.2,R*1.5f),.03)+rough*.7f);s=mn(s,mx(oct-R*1.22f,fabsf(q.y-h+.12f)-.12f)+rough*.5f);}
  if(i<2){v3 b=V(q.x-(i?.12f:-.12f),q.y-3.25f,q.z-R*1.10f-.05f*sinf(q.y*2.1f+i)*ss(4.6f,2,q.y));float cutb=.16f*fabsf(b.x)/.3f;ba=mn(ba,box(V(b.x,b.y-cutb*.5f,b.z),V(.30,1.25f+cutb*0,.012),.008)*.8f);}
  pi=mn(pi,s);}
 float r=sqrtf(p.x*p.x+(p.z+1)*(p.z+1));float wb=fabsf(r-13.2f)-.9f;if(wb>.4f||p.y>3.2f)wa=mx(wb,p.y-3.0f)>.3f?mx(wb,p.y-3.0f):.3f;else{float a=atan2f(p.x,p.z+1)*13.2f/1.9f;float k=floorf(a),h=1.75f+.55f*(((int)k)&1)+.25f*hsh((int)k,2,9);float g=.5f-fabsf(a-k-.5f);wa=mx(fabsf(r-13.2f)-.55f+.04f*(1-ss(0,.03f,g))+(ns(mul(p,2.5f))-.5f)*.10f,p.y-h)*.8f;}
 // rubble
 for(int i=0;i<9;i++){v3 c=V(-3.6f+hsh(i,4,4)*7.6f,.02f,-1.6f-hsh(i,5,5)*4.5f);float s=.07f+.13f*hsh(i,6,6);v3 q=sub(p,c);if(fabsf(q.x)+fabsf(q.z)<1)pi=mn(pi,(box(V(q.x*.8f+q.z*.6f,q.y,q.z*.8f-q.x*.6f),V(s,s*.7f,s*.8f),.02)+(ns(mul(p,9.f))-.5f)*.05f)*.8f);}
 if(full){D[STONE]=fl;D[PILLAR]=pi;D[WALL]=wa;D[BANNER]=ba;}return mn(mn(fl,pi),mn(wa,ba));}
static float map(v3 p,int f){float b=body(p,f);return mn(b,env(p,f));}
static v3 normal(v3 p,float e){v3 k1=V(1,-1,-1),k2=V(-1,-1,1),k3=V(-1,1,-1),k4=V(1,1,1);return nrm(add(add(mul(k1,map(add(p,mul(k1,e)),0)),mul(k2,map(add(p,mul(k2,e)),0))),add(mul(k3,map(add(p,mul(k3,e)),0)),mul(k4,map(add(p,mul(k4,e)),0)))));}
typedef struct{float t;v3 p,n;int m;float sh,ao;}G;
#include "style.h"
int main(int c,char**v){int st=atoi(v[1]),W=atoi(v[2]),Hh=W*9/16;setup();Style S=styles(st);
 v3 eye=V(-.75,.62,4.35),at=V(-.10,1.06,0);v3 f=nrm(sub(at,eye)),r=nrm(cross(f,V(.035,1,0))),u=cross(r,f);float fo=1/tanf(.5f*41*.0174533f);G*g=malloc(sizeof(G)*(size_t)W*Hh);
 #pragma omp parallel for schedule(dynamic,8)
 for(int y=0;y<Hh;y++)for(int x=0;x<W;x++){v3 d=nrm(add(add(mul(f,fo),mul(r,(2*(x+.5f)-W)/Hh)),mul(u,(Hh-2*(y+.5f))/Hh)));G*o=&g[(size_t)y*W+x];o->m=0;float t=.3f;int hit=0;for(int i=0;i<220&&t<45;i++){float h=map(add(eye,mul(d,t)),0);if(h<.00035f*t){hit=1;break;}t+=h*.86f;}
  o->t=t;if(!hit)continue;v3 p=add(eye,mul(d,t));map(p,1);int m=1;for(int i=1;i<NM;i++)if(D[i]<D[m])m=i;o->m=m;o->p=p;o->n=normal(p,m>=STONE?.004f:.0012f);
  float s=1,q=.02f;v3 a=add(p,mul(o->n,.006f));for(int i=0;i<90&&q<14;i++){float h=map(add(a,mul(S.sun,q)),0);if(h<.0012f){s=0;break;}s=mn(s,h*40/q);q+=cl(h*.9f,.008f,.6f);}o->sh=s;
  float ao=0,w=1;for(int i=1;i<=4;i++){float e=.03f*i*i*.6f;ao+=(e-map(add(p,mul(o->n,e)),0))*w;w*=.6f;}o->ao=cl(1-2.6f*ao,0,1);}
 shade(st,&S,g,W,Hh,eye,f,r,u,fo);return 0;}
