typedef struct{v3 sun,litT,shT,skyA,skyB,skyC,cloudL,cloudD,fog,ink,rim,tA,tB;float w,out,soft,fogD,rimK;v3 col[NM],dk[NM];}Style;
static v3 C(int h){return V(((h>>16)&255)/255.f,((h>>8)&255)/255.f,(h&255)/255.f);}
static Style styles(int k){Style s;memset(&s,0,sizeof s);
 //          0 SKIN     TOP      PANTS    WRAP     BOOT     TEAL     HAIR     STEEL    GRIP     GOLD     ARMOR    STONE    PILLAR   WALL     BANNER
 int L1[]={0,0xF7C39B,0x3A3A63,0x2B2C4A,0xEFE2CC,0x4A3440,0x18B7B0,0xF6F2FA,0xF2F7FF,0x9A3A3A,0xF2B84B,0x4C4E78,0xC4694A,0xD98258,0xB45A42,0xF0DFC0};
 int S1[]={0,0xB0606A,0x1E1B3B,0x17152E,0x9C7F9A,0x291C30,0x0D6484,0x9A93C4,0x7F92C8,0x54213A,0xA3553F,0x29264D,0x6E2F48,0x7A364C,0x5C2843,0x9A6E86};
 int L2[]={0,0xFFD0A6,0x4C5690,0x3B4474,0xFFF1D8,0x7A5148,0x2CCBC0,0xFFFBF2,0xFFFFFF,0xB4524A,0xFFD070,0x6670A8,0xE59468,0xF4AC78,0xDB8A66,0xFFF0D0};
 int S2[]={0,0xD0807A,0x2F3566,0x272C55,0xB59EB4,0x4A3448,0x1B84A0,0xB3B4DC,0x9DB2E0,0x74344A,0xC27B50,0x3B4078,0x96536A,0xA2607A,0x8C4F6E,0xBE97A6};
 int L3[]={0,0xD9B0B8,0x35407C,0x2A3264,0xC9CFEE,0x43375C,0x22B5C4,0xDDE6FF,0xE4F2FF,0x7C3A60,0xD8A860,0x4A5796,0x7C4A62,0x8E5468,0x6C425E,0xB4A8C8};
 int S3[]={0,0x6A4470,0x181A44,0x131538,0x5C5C96,0x1E183A,0x12557E,0x6A70B4,0x5668B0,0x3A1C46,0x77503F,0x22265A,0x35234A,0x3C2850,0x2C1F45,0x564C80};
 int*l=k==1?L1:k==2?L2:L3,*d=k==1?S1:k==2?S2:S3;for(int i=1;i<NM;i++){s.col[i]=C(l[i]);s.dk[i]=C(d[i]);}
 if(k==1){s.sun=nrm(V(-.72,.52,.42));s.skyA=C(0x5B2A6B);s.skyB=C(0xE8604C);s.skyC=C(0xFFC46B);s.cloudL=C(0xFFB56E);s.cloudD=C(0x9C3E68);s.fog=C(0xE4714F);s.ink=C(0x150A1C);s.rim=C(0xFFD08A);s.tA=C(0xFFFFFF);s.tB=C(0xFF8A3C);s.w=.012;s.out=1;s.fogD=.030;s.rimK=.9;}
 if(k==2){s.sun=nrm(V(-.62,.60,.50));s.skyA=C(0x3F9FC8);s.skyB=C(0x9ADBD8);s.skyC=C(0xFFF0CC);s.cloudL=C(0xFFFCF0);s.cloudD=C(0xB9CFE4);s.fog=C(0xF7DDC0);s.ink=C(0x5A2A3A);s.rim=C(0xFFF6D8);s.tA=C(0xFFFFFF);s.tB=C(0x46DCD6);s.w=.17;s.out=.32;s.fogD=.034;s.rimK=.75;}
 if(k==3){s.sun=nrm(V(-.66,.62,.42));s.skyA=C(0x0D1038);s.skyB=C(0x2B2C78);s.skyC=C(0x7A4A9C);s.cloudL=C(0x6A5CB4);s.cloudD=C(0x23235E);s.fog=C(0x3A2E72);s.ink=C(0x0A0820);s.rim=C(0x7FF3FF);s.tA=C(0xFFFFFF);s.tB=C(0x2BD8FF);s.w=.03;s.out=.62;s.fogD=.034;s.rimK=.6;}
 return s;}
static float seg2(float x,float y,float ax,float ay,float bx,float by){float px=x-ax,py=y-ay,vx=bx-ax,vy=by-ay,h=cl((px*vx+py*vy)/(vx*vx+vy*vy),0,1);px-=vx*h;py-=vy*h;return sqrtf(px*px+py*py);}
static v3 sky(int st,Style*S,v3 d){float el=d.y,az=atan2f(d.x,-d.z);float k=cl(el/.55f,0,1);v3 c=k<.45f?mix3(S->skyC,S->skyB,ss(0,.45f,k)):mix3(S->skyB,S->skyA,ss(.45f,1,k));
 float sa=st==2?.62f:st==1?.36f:-.27f,se=st==2?.40f:st==1?.150f:.37f;float r=sqrtf((az-sa)*(az-sa)+(el-se)*(el-se));
 if(st==3){float sr=hsh((int)floorf(az*260),(int)floorf(el*260),5);float fx=az*260-floorf(az*260)-.5f,fy=el*260-floorf(el*260)-.5f;if(sr>.988f)c=add(c,mul(V(.8,.9,1),(1-ss(.05f,.42f,sqrtf(fx*fx+fy*fy)))*(sr-.985f)*60));
  c=mix3(c,C(0xF3F0FF),(1-ss(.080f,.084f,r)));c=add(c,mul(V(.30,.34,.55),expf(-r*6)*.8f));}
 else{float R=st==1?.155f:.07f;c=add(c,mul(st==1?V(.35,.18,.02):V(.25,.22,.12),expf(-r*3.2f)));c=mix3(c,C(st==1?0xFFF0B8:0xFFFFF4),1-ss(R,R+.004f,r));}
 // clouds: flat-bottomed heaps
 for(int l=0;l<2;l++){float sc=l?2.6f:4.2f;v3 q=V(az*sc+l*9+st*4,el*sc*2.5f+l*3,st*7.f);float n=fbm(q,5)+.10f*fbm(mul(q,4),3);float n2=fbm(add(q,V(-.16,.22,0)),5)+.10f*fbm(mul(add(q,V(-.05,.07,0)),4),3);float th=(st==3?.60f:.545f)+fabsf(el-(l?.31f:.17f))*(l?.75f:1.3f);float a=ss(th,th+(st==2?.05f:.018f),n);float lit=st==2?ss(-.05f,.06f,n-n2):ss(-.004f,.006f,n-n2);c=mix3(c,mix3(S->cloudD,S->cloudL,lit),a*(st==3?.75f:.95f));}
 // far mesas
 for(int l=1;l>=0;l--){float x=az*(l?3.1f:4.7f)+l*5+2;float h=.085f+.16f*(l?1.f:.72f)*ss(.42f,.52f,ns(V(x,l*3.f,0)))*(.6f+.5f*ns(V(floorf(x*3),l,2)))+.012f*ns(V(x*14,0,1));v3 m=mix3(mix3(S->dk[WALL],S->col[WALL],.35f),S->fog,l?.72f:.48f);float a=1-ss(h-.0012f,h+.0012f,el);c=mix3(c,m,a);}
 return c;}
static int face(v3 p,v3*c,int st){v3 h=toHead(p);if(h.z<.02f||h.y>.09f||h.y<-.13f)return 0;float s=h.x<0?-1:1;float x=h.x*s;
 float by=h.y-(.0175f+(x-.040f)*.42f);if(x>.012f&&x<.074f&&fabsf(by)<.0056f*(1-.6f*ss(.045f,.074f,x))){*c=C(st==3?0x8B8FC0:0xB9B4CE);return 2;}
 float ex=x-.0415f,ey=h.y+.0135f-ex*.22f;float up=.0100f*(1-ex*ex/(.0265f*.0265f)),lo=-.0072f*(1-ex*ex/(.0265f*.0265f));
 if(fabsf(ex)<.029f){float u2=.0100f*(1-ex*ex/(.030f*.030f));if(ey<u2+.0045f&&ey>up-.0005f){*c=C(0x17101E);return 2;}}
 if(fabsf(ex)<.0265f&&ey<up&&ey>lo){float ix=h.x-s*.0415f+.0045f,r=sqrtf(ix*ix+(ey-.001f)*(ey-.001f)*.8f);*c=C(0xF6F3FA);if(ey>up-.0035f)*c=C(0xAFA9C8);if(r<.0088f)*c=C(0x14A3A0);if(r<.0088f&&ey>.001f)*c=C(0x0B5C6C);if(r<.0038f)*c=C(0x08121C);if((ix+.003f)*(ix+.003f)+(ey-.0035f)*(ey-.0035f)<.0021f*.0021f)*c=V(1,1,1);return 2;}
 if(fabsf(ex)<.020f&&ey<lo&&ey>lo-.0014f){*c=C(0x6B3440);return 2;}
 if(fabsf(h.y+.0765f+.10f*(h.x+.004f)*(h.x>0))<.0015f&&h.x>-.022f&&h.x<.018f){*c=C(0x5A2632);return 2;}
 if(fabsf(h.x*.92f-.050f+(h.y+.045f)*.45f)<.0019f&&h.y<-.028f&&h.y>-.078f&&h.x>0){*c=C(0xC45A58);return 2;}
 return 0;}
static void shade(int st,Style*S,G*g,int W,int Hh,v3 eye,v3 f,v3 r,v3 u,float fo){size_t N=(size_t)W*Hh;float*im=malloc(N*12),*gl=calloc(N,12);float px=W/3200.f;
 v3 tip=add(hand,mul(bd,1.23f)),cc=V(-.02,1.13,.06);v3 e1=sub(tip,cc);float R=len(e1);e1=nrm(e1);v3 e2=V(.10,-.36,1);e2=nrm(sub(e2,mul(e1,dot(e1,e2))));v3 en=nrm(cross(e1,e2));
 v3 lp=V(1.15,1.95,-2.3);
 #pragma omp parallel for schedule(dynamic,8)
 for(int y=0;y<Hh;y++)for(int x=0;x<W;x++){size_t i=(size_t)y*W+x;G*o=&g[i];v3 d=nrm(add(add(mul(f,fo),mul(r,(2*(x+.5f)-W)/Hh)),mul(u,(Hh-2*(y+.5f))/Hh)));v3 c,em=V(0,0,0);
  if(!o->m){c=sky(st,S,d);o->t=60;}
  else{v3 p=o->p,n=o->n;int m=o->m;v3 L=S->col[m],K=S->dk[m];int fc=0;v3 fcx;float th=.10f;int en_=m>=STONE;
   float br=fbm(add(mul(p,m>=STONE?2.2f:9.f),V(3,3,3)),4)-.47f;
   if(en_){float a=fbm(V(p.x*1.1f,p.y*.8f,p.z*1.1f),4),b=fbm(V(p.x*6,p.y*2.2f,p.z*6),3);float v=st==2?ss(.35f,.65f,a)*.6f+ss(.4f,.6f,b)*.4f:(a>.50f?.55f:0)+(b>.53f?.45f:0);L=mix3(mul(L,.90f),mul(L,1.07f),v);K=mix3(mul(K,.90f),mul(K,1.08f),v);
    if(m==STONE){float rr=sqrtf(p.x*p.x+(p.z+3)*(p.z+3));float k=floorf(rr/1.15f);float nn=6+k*5;float q=hsh((int)k,(int)floorf(atan2f(p.x,p.z+3)/6.2832f*nn+k*.37f),8);L=mul(L,.90f+.18f*q);K=mul(K,.92f+.14f*q);if(p.y<-.007f){L=mul(L,.62f);K=mul(K,.68f);}}
    // cracks
    float ck=fabsf(fbm(mul(p,V(1,1,1).x*1.9f),4)-.5f);if(ck<.0055f&&b>.47f){L=mul(L,.70f);K=mul(K,.75f);}
    if(m==BANNER){int id=p.x>0?0:1;float bx=p.x-PL[id][0]-(id?.12f:-.12f),by=p.y-3.35f;float q=sqrtf(bx*bx+by*by);L=S->col[TEAL];K=S->dk[TEAL];L=mul(L,.82f);if(fabsf(bx)>.255f&&fabsf(bx)<.278f){L=S->col[GOLD];K=S->dk[GOLD];}if((q<.17f&&q>.135f)||(fabsf(bx)<.016f&&fabsf(by)<.40f)||(fabsf(by+.02f)<.014f&&fabsf(bx)<.09f)){L=S->col[HAIR];K=S->dk[HAIR];}if(p.y<2.0f+.533f*fabsf(bx)+.045f){L=S->col[GOLD];K=S->dk[GOLD];}}
   }else{
    if(m==SKIN)fc=face(p,&fcx,st);
    if(m==TOP){float dd=dot(sub(p,V(-.02,1.2,.1)),nrm(V(.80,.60,0)));if(p.z>.05f&&fabsf(dd)<.0085f){L=S->col[GOLD];K=S->dk[GOLD];}else if(p.z>.05f&&dd>0&&dd<.05f){L=mul(L,1.22f);K=mul(K,1.2f);}if(fabsf(p.y-1.10f-.1f*p.x)<.004f){L=mul(L,.7f);K=mul(K,.7f);}}
    if(m==PANTS){float s=fabsf(sinf(p.y*21+p.x*16+p.z*6));if(s<.09f){L=mul(L,.75f);K=mul(K,.75f);}}
    if(m==WRAP){float s=dot(p,V(-60,170,40));if(sinf(s)<-.80f){L=mix3(K,L,.35f);}}
    if(m==BOOT&&p.y<.4f&&p.y<.022f){L=mul(L,.6f);K=mul(K,.6f);}
    if(m==STEEL){v3 q=sub(p,hand);float b=dot(q,bw),xx=dot(q,bd)-.085f;b+=.055f*xx*xx;if(b>.010f){L=mul(L,.74f);K=mul(K,.74f);}else if(b<-.024f){L=V(1,1,1);}}
    if(m==ARMOR){v3 q=sub(p,V(.205,1.40,.095));if(st!=2&&0)L=L;float e=fmodf(fabsf(q.x*.47f-q.y*.88f)*29.4f+.30f,1.f);if(e<.17f){L=S->col[GOLD];K=S->dk[GOLD];}}
    if(m==TEAL&&p.x>.95f){float s=fmodf(p.x*9.f,1.f);if(p.x>1.34f&&s<.45f){L=S->col[HAIR];K=S->dk[HAIR];}}
    if(m==HAIR)th=-.05f;if(m==SKIN)th=.02f;}
   float nl=dot(n,S->sun);if(st==2)nl+=br*.55f;else if(en_)nl+=br*.22f;
   float w=S->w;float sh=st==2?ss(.05f,.95f,o->sh):ss(.35f,.5f,o->sh);float lit=ss(th-w,th+w,nl)*sh;
   if(o->ao<(en_?.42f:.30f)&&st!=2)lit*=.0f;if(st==2)lit*=.45f+.55f*o->ao;
   c=mix3(K,L,lit);
   if(st==2){c=mix3(c,mul(L,1.10f),ss(.5f,.95f,nl+br*.4f)*sh*.75f);c=mix3(c,mix3(K,C(0x6F9FD8),.30f),(1-lit)*cl(n.y*.6f+.2f,0,1)*.6f);c=mul(c,.84f+.16f*o->ao);}
   else if(o->ao<.20f)c=mul(c,.78f);
   // broad second shade under chin, inside folds
   if(st!=2&&nl<-.52f)c=mul(c,.86f);
   v3 vw=mul(d,-1);float fr=1-cl(dot(n,vw),0,1);
   if(!en_){// back rim
    v3 bk=nrm(V(st==1?.75f:.65f,.42f,-.65f));float rk=ss(.0f,st==2?.35f:.05f,dot(n,bk)-.12f)*ss(.45f,st==2?.8f:.5f,fr);v3 rc_=st==3?C(0xF08CFF):S->rim;c=mix3(c,rc_,rk*S->rimK);
    if(m==HAIR){v3 hh=toHead(p);float band=fabsf(hh.y-.092f-.012f*sinf(hh.x*110))<.009f;if(band&&lit>.5f)c=V(1,1,1);if(sinf(hh.x*75+hh.y*40)<-.88f)c=mix3(c,K,.6f);}
    if(m==STEEL||m==GOLD||m==ARMOR){v3 hv_=nrm(add(S->sun,vw));if(dot(n,hv_)>(m==ARMOR?.965f:.93f))c=mix3(c,V(1,1,1),m==ARMOR?.65f:.9f);}
    if(m==SKIN&&!fc){v3 hh=toHead(p);if(hh.z>.03f&&hh.y<-.02f&&hh.y>-.055f&&fabsf(fabsf(hh.x)-.055f)<.016f)c=mix3(c,C(0xE8766E),.20f);}
    if(fc==2)c=mul(fcx,lit>.5f?1:(st==3?.80f:.86f));}
   if(st==3){v3 q=sub(lp,p);float dd=len(q);q=mul(q,1/dd);float k=cl(dot(n,q)*1.3f+.15f,0,1);k=k>.62f?1:k>.22f?.45f:0;k*=2.3f/(1.2f+dd*dd);k=mn(k,.75f);if(en_)c=add(c,V(k*.30f,k*.13f,k*.42f));else c=add(c,V(k*.10f,k*.05f,k*.16f));
     v3 q2=sub(p,V(-1.0f,.85f,.95f));float k2=1/(1+7*dot(q2,q2));if(en_)c=add(c,mul(V(.05,.55,.70),k2*.75f*(n.y>.3f?1:.6f)));}
   if(st==1&&en_){v3 q2=sub(p,V(-.6f,.6f,1.1f));float k2=1/(1+5*dot(q2,q2));c=add(c,mul(V(.42,.20,.05),k2*.6f));}
   if(st==2&&en_){v3 q2=sub(p,V(-.6f,.6f,1.1f));float k2=1/(1+6*dot(q2,q2));c=add(c,mul(V(.0,.22,.22),k2*.6f));}
   float fg=1-expf(-mx(0,o->t-5.f)*S->fogD*(1.5f-.5f*cl(p.y/4,0,1)));if(st==1)fg=floorf(fg*9+.5f)/9.f*.95f;c=mix3(c,S->fog,fg);}
  // outlines
  {float best=0;int wide=(int)(px*(S->out>=1?5.0f:3.2f)*(o->m&&o->m<STONE?1:.8f)+.5f);if(o->t>9)wide=(wide+1)/2;if(wide<1)wide=1;float inner=0;for(int k=0;k<12;k++){float a=k*.5236f;int X=x+lroundf(cosf(a)*wide),Y=y+lroundf(sinf(a)*wide);if(X<0||Y<0||X>=W||Y>=Hh)continue;G*q=&g[(size_t)Y*W+X];if(q->m!=o->m&&(q->m<STONE||o->m<STONE||fabsf(q->t-o->t)>.4f))best=1;else if(q->m&&fabsf(q->t-o->t)>.035f*(o->t*.28f)*(o->m>=STONE?5.f:1.f)&&fabsf(dot(o->n,d))>.12f)best=1;else if(q->m&&dot(q->n,o->n)<(o->m>=STONE?.35f:.18f)&&o->t<12)inner=1;}
   if(o->m==HAIR||o->m==SKIN)inner*=.6f;float k=mx(best,inner*.75f)*S->out;if(!o->m)k*=.9f;if(o->t>9&&o->m)k*=st==1?.55f:.4f;if(k>0){v3 ink=S->ink;if(st!=1&&o->m)ink=mix3(S->ink,mul(S->dk[o->m],.45f),.65f);c=mix3(c,ink,k);}}
  // spell circle
  if(st==3){float tz=(lp.z-eye.z)/d.z;if(tz>0){v3 q=add(eye,mul(d,tz));float X=q.x-lp.x,Y=q.y-lp.y,rr=sqrtf(X*X+Y*Y),a=atan2f(Y,X),RR=1.42f;if(tz<o->t){float v=0;
     #define LN(e,wd) v=mx(v,1-ss(wd,(wd)+.006f,fabsf(e)))
     LN(rr-RR,.012f);LN(rr-RR*.93f,.005f);LN(rr-RR*.74f,.009f);LN(rr-RR*.36f,.008f);LN(rr-RR*.30f,.004f);
     for(int s=0;s<2;s++)for(int k=0;k<3;k++){float A=1.5708f+s*3.1416f/3*1+k*2.0944f+.2f,B=A+2.0944f;v=mx(v,1-ss(.006f,.012f,seg2(X,Y,cosf(A)*RR*.74f,sinf(A)*RR*.74f,cosf(B)*RR*.74f,sinf(B)*RR*.74f)));}
     float n=26,s=a/6.2832f*n+.3f;int id=floorf(s);float gx=(s-id-.5f)*6.2832f*RR*.835f/n,gy=rr-RR*.835f;float dd=9;for(int k=0;k<4;k++){float ax=(hsh(id,k,1)-.5f)*.13f,ay=(floorf(hsh(id,k,2)*3)-1)*.055f,bx=(hsh(id,k,3)-.5f)*.13f,by_=(floorf(hsh(id,k,4)*3)-1)*.055f;if(fabsf(ax-bx)+fabsf(ay-by_)>.03f)dd=mn(dd,seg2(gx,gy,ax,ay,bx,by_));}v=mx(v,1-ss(.006f,.011f,dd));
     for(int k=0;k<6;k++){float A=k*1.0472f+.72f;float e=len(V(X-cosf(A)*RR*.55f,Y-sinf(A)*RR*.55f,0));v=mx(v,1-ss(.005f,.010f,fabsf(e-.09f)));v=mx(v,1-ss(.022f,.028f,e));}
     if(rr<RR){c=add(c,mul(V(.30,.08,.40),.30f*(1-rr/RR*.5f)));}
     v3 vc=mix3(C(0xFF7BE8),C(0x9A7BFF),cl(rr/RR,0,1));c=mix3(c,mix3(vc,V(1,1,1),.55f*v),v);em=add(em,mul(vc,v*.9f));}}}
  // sword trail
  {float dn=dot(d,en);float tt=dot(sub(cc,eye),en)/dn;if(tt>0&&tt<o->t){v3 q=sub(add(eye,mul(d,tt)),cc);float X=dot(q,e1),Y=dot(q,e2),rr=sqrtf(X*X+Y*Y)/R,a=atan2f(Y,X);if(a<-.02f)a+=6.2832f;float A=3.05f,k=a/A;if(k<1&&rr<1.012f){float in=.50f+.485f*powf(k,.62f);if(rr>in){float z=(rr-in)/(1.0f-in);float sn=ns(V(rr*46,a*1.1f,2))*.65f+ns(V(rr*120,a*1.6f,7))*.35f;float al,co;
      if(st==2){al=(1-k)*ss(0,.9f,z)*(.45f+.9f*sn);co=ss(.62f,1.f,z*(1.08f-k*.35f));al=cl(al,0,.92f);}
      else{float e=z*1.05f-k*.55f+(sn-.5f)*.85f;al=e>.62f?1.f:e>.30f?.80f:e>.08f?.38f:0;co=e>.62f?1.f:0.f;if(k>.86f)al*=sn>.5f?1:0;}
      if(rr>.985f&&k<.97f){al=1;co=1;}
      c=mix3(c,mix3(S->tB,S->tA,co),al);em=add(em,mul(S->tB,al*(st==1?.35f:.75f)));}}}}
  im[i*3]=c.x;im[i*3+1]=c.y;im[i*3+2]=c.z;gl[i*3]=em.x;gl[i*3+1]=em.y;gl[i*3+2]=em.z;}
 char nm[64];sprintf(nm,"s%d.raw",st);FILE*F=fopen(nm,"wb");fwrite(im,12,N,F);fwrite(gl,12,N,F);float*zz=malloc(N*4);for(size_t i=0;i<N;i++)zz[i]=g[i].m&&g[i].m<STONE?-g[i].t:g[i].t;fwrite(zz,4,N,F);fclose(F);}
