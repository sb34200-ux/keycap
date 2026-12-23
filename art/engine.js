/* gomi dock 키캡 그림: 무광, 도자기, 서리 유리, 크리스탈, 물 담은 유리, 다이얼 */
/* 화면을 멈추지 않고 셰이더를 준비한다 */
async function progA(gl, vs, fs) {
  const g = gl.g, x = g.getExtension('KHR_parallel_shader_compile'), p = g.createProgram(), hs = [[g.VERTEX_SHADER, vs], [g.FRAGMENT_SHADER, fs]].map(([t, s]) => { const h = g.createShader(t); g.shaderSource(h, s); g.compileShader(h); g.attachShader(p, h); return h; });
  g.linkProgram(p); if (x) while (!g.getProgramParameter(p, x.COMPLETION_STATUS_KHR)) await new Promise(r => setTimeout(r, 30));
  if (!g.getProgramParameter(p, g.LINK_STATUS)) throw Error(hs.map(h => g.getShaderInfoLog(h)).join(' ') + g.getProgramInfoLog(p)); p.u = {}; return p;
}
const MODE = { real: 0, ko: 0, snd: 0 };
const CAP = `
uniform vec4 uKB[N],uKC[N],uKD[N],uK[5];
float pr(int i){return uK[i>>2][i&3];}
float smx(float a,float b,float k){float h=max(k-abs(a-b),0.)/k;return max(a,b)+h*h*k*.25;}
float cap(vec3 p,vec2 b,vec4 D){
#ifdef ROUND
 float t=clamp(p.z/D.x,0.,1.),r=length(p.xy);float a=r-(b.x-D.y*t);float top=p.z-(D.x-D.z*(1.-sat(r*r/(b.x*b.x*.72))));
 return smx(smx(a,top,.11),-p.z,.05);
#else
 float t=clamp(p.z/D.x,-.05,1.05);vec2 h=b-D.y*t;float a=rbox(p.xy-vec2(0.,.022*t),h,mix(.075,.125,t))*.955;
 vec2 q=(p.xy-vec2(0.,.022))/(b-D.y);float ds=b.x>1.05?q.y*q.y:(b.y>1.?q.x*q.x:.5*dot(q,q)+.25*q.x*q.x);
 float top=p.z-(D.x-D.z+D.z*min(ds,1.4));return smx(smx(a,top,EDGE),-p.z,.03);
#endif
}
`;
const DOCKFS = `
uniform float uZ,uR,uLo;uniform vec2 uA,uLE;uniform sampler2D uI,uCa;uniform vec4 uCE;uniform vec4 uW[5];
const vec3 L=normalize(LDIR);const float TA=.36,PK=.03;
#ifdef NOTCH
float notch(vec2 p){float d=1e3;for(int i=NOTCH;i<N;i++){vec4 b=uKB[i];d=min(d,rbox(p-b.xy-vec2(0.,.2),b.zw+vec2(.035,.235),.06));}return d;}
#endif
float capI(vec3 p,int i){vec4 b=uKB[i],D=uKD[i];float s=cap(vec3(p.xy-b.xy,p.z-D.w+pr(i)),b.zw,D);
#ifdef NOTCH
 if(i<NOTCH)s=smx(s,-notch(p.xy),.04);
#endif
 return s;}
float mapK(vec3 p,out int id){float d=1e3;id=-1;for(int i=0;i<N;i++){vec4 b=uKB[i],D=uKD[i];float lo=max(rbox(p.xy-b.xy,b.zw,.07),p.z-D.w+pr(i)-D.x-.02)*.94;if(lo<d){float s=capI(p,i);if(s<d){d=s;id=i;}}}return d;}
float tray(vec3 p){
#if TRAY==0
 return 1e3;
#else
 float o=smx(smx(rbox(p.xy-TC,TB-.03*sat(p.z/TH),TR),p.z-TH,.09),-p.z,.02);
#if TRAY==1
 float in_=rbox(p.xy-TC,TB-RIM,TR-RIM*.75);o=smx(o,min(-in_,1e3)*1.,.001)<0.&&in_>0.?o:o;o=smx(o,-max(in_,TF-p.z),.07);
#endif
 return o;
#endif
}
float knob(vec3 p){
#ifdef KNOB
 vec2 q=p.xy-KNOB.xy;float r=length(q);if(r>KNOB.z+.6)return r-KNOB.z-.1;float z=p.z-KNOB.w;float an=atan(q.y,q.x);float kn=.017*cos(an*66.)*smoothstep(.60,.50,z)*smoothstep(.02,.1,z);
 float a=(r-(KNOB.z-.05*sat(z/.66)+kn))*.72;return smx(smx(a,z-.66+.02*(1.-sat(r*r/.6)),.10),-z,.03);
#else
 return 1e3;
#endif
}
float map(vec3 p,out int id){float d=mapK(p,id);float t=tray(p);if(t<d){d=t;id=-2;}t=knob(p);if(t<d){d=t;id=-3;}return d;}
float prim(vec3 p,int id){return id>=0?capI(p,id):id==-2?tray(p):knob(p);}
vec3 nrm(vec3 p,int id){vec2 e=vec2(1.,-1.)*.0014;return normalize(e.xyy*prim(p+e.xyy,id)+e.yyx*prim(p+e.yyx,id)+e.yxy*prim(p+e.yxy,id)+e.xxx*prim(p+e.xxx,id));}
float shd(vec3 o){float r=1.,t=.025;int k;for(int i=0;i<24;i++){vec3 p=o+L*t;if(p.z>ZM)break;float h=map(p,k);r=min(r,.5+.5*h/(.20*t+.004));if(r<=0.)break;t+=clamp(h*.9,.022,.13);}r=sat(r);return r*r*(3.-2.*r);}
float occ(vec3 p,vec3 n){float o=0.,w=1.;int k;for(int i=0;i<5;i++){float h=.012+.075*float(i);o+=max(h-map(p+n*h,k),0.)*w;w*=.80;}return exp(-o*2.9);}
float win(vec2 s,vec2 c,vec2 b,float e){vec2 a=smoothstep(-b-e,-b+e,s-c)*(1.-smoothstep(b-e,b+e,s-c));return a.x*a.y;}
vec3 env(vec3 w){vec3 c=mix(vec3(.30,.29,.29),vec3(.84,.85,.87),smoothstep(-.4,.95,w.z*.75+w.y*.35));if(w.z>.05){vec2 s=w.xy/w.z;c+=vec3(1.,.97,.92)*2.5*win(s,L.xy/L.z*vec2(1.25,1.45),vec2(.62,.42),.09);c+=vec3(1.,.96,.92)*.55*win(s,vec2(1.8,.1),vec2(.25,1.1),.12);}return c;}
vec2 scr(vec2 x){return uA+vec2(x.x,-x.y)*uZ;}
vec3 lightAt(vec2 x){
 vec2 lo=-BX-vec2(.5,1.6),hi=BX+vec2(1.6,.5);vec2 f=smoothstep(lo,lo+.45,x)*(1.-smoothstep(hi-.45,hi,x));float k=f.x*f.y;if(k<=0.)return vec3(1);
 float s=shd(vec3(x,.003)),a=occ(vec3(x,.002),vec3(0,0,1));vec3 l=vec3(s);
#ifdef GLASS
 vec2 cu=(x-uCE.xy)/(uCE.zw-uCE.xy);vec3 cg=(textureLod(uCa,cu,.5).rgb*.5+textureLod(uCa,cu,2.2).rgb*.5)*CAUS;l+=CTINT*cg/(1.+.42*cg);a=mix(a,1.,.55);
#endif
 vec3 c=(vec3(1.-SHK)+SHK*l)*mix(.52,1.,a);return mix(vec3(1),c,k);}
vec3 desk(vec2 x){return bg(scr(x))*lightAt(x);}
#ifdef GLASS
vec3 under(vec2 x,vec2 q){float g=smoothstep(-.55,.55,-dot(q,normalize(L.xy)));vec2 cu=(x-uCE.xy)/(uCE.zw-uCE.xy);return bg(scr(x))*(mix(.62,1.02,g)+textureLod(uCa,cu,3.2).rgb*.16);}
#endif
vec4 leg(vec2 x,float lo){vec4 k=textureLod(uI,vec2(x.x,-x.y)/(2.*uLE)+.5,uLo+lo);return vec4(lin(k.rgb/max(k.a,1e-3)),k.a);}
float grain(vec2 p){return vn(p*118.)*.6+vn(p*251.+9.)*.4-.5;}
vec3 lit(vec3 n,vec3 d,vec3 al,float sh,float ao,float ro,float sp){
 float nl=sat(dot(n,L));vec3 am=mix(vec3(.31,.285,.27),vec3(.50,.505,.52),n.z*.5+.5)+vec3(.25,.235,.22)*sat(dot(n,normalize(vec3(.15,-.85,.45))));
 vec3 c=al*(vec3(1.,.965,.915)*.84*nl*sh+am*ao*mix(vec3(1),al*.5+.62,1.-ao));
 vec3 h=normalize(L-d);float nh=sat(dot(n,h)),a=ro*ro,dd=nh*nh*(a*a-1.)+1.;float D=a*a/(3.14*dd*dd);float F=.04+.96*pow(1.-sat(dot(-d,n)),5.);
 c+=vec3(1.,.97,.93)*min(D*.05*nl*sh*sp,1.2);c+=env(reflect(d,n))*F*sp*.42*ao;c*=LIT;return c/(1.+.10*c*c);}
/* 불투명 재질 */
vec3 solid(vec3 p,vec3 d,int id){
 vec3 n=nrm(p,id);vec3 al;float ro=.5,sp=.55,gr=1.;
 if(id>=0){vec4 b=uKB[id],D=uKD[id],C=uKC[id];vec3 q=vec3(p.xy-b.xy,p.z-D.w+pr(id));al=C.rgb;
  if(C.w>.5){ro=C.w>1.5?.20:.27;sp=C.w>1.5?1.3:1.15;gr=.12;}
  float g=grain(q.xy+vec2(q.z*.7+float(id)*3.1,q.z));n=normalize(n+gr*.085*vec3(g,grain(q.yx*1.03+4.7),0.));al*=1.+gr*.05*g;
  if(n.z>.55&&q.z>D.x*.62){vec4 k=leg(p.xy,0.);al=mix(al,k.rgb,k.a);}
 }else if(id==-2){al=TCOL;ro=.42;sp=.7;float g=grain(p.xy);n=normalize(n+.05*vec3(g,grain(p.yx+3.),0.));al*=1.+.03*g;
#ifdef PRINT
  if(n.z>.8){vec4 k=leg(p.xy,0.);al=mix(al,k.rgb,k.a);}
#endif
 }else{al=KCOL;ro=.46;sp=.7;
#ifdef KNOB
  vec2 q=p.xy-KNOB.xy;float cs=cos(uR),sn=sin(uR);vec2 r=vec2(cs*q.x-sn*q.y,sn*q.x+cs*q.y);float g=grain(r);n=normalize(n+.07*vec3(g,grain(r.yx+3.),0.));if(n.z>.6){float l=rbox(r-vec2(0.,KNOB.z*.66),vec2(.017,.155),.016);al=mix(al,vec3(.02,.018,.017),smoothstep(.006,-.006,l));}
#endif
 }
 float sh=dot(n,L)>0.?shd(p+n*.006):0.,ao=occ(p,n);return lit(n,d,al,sh,ao,ro,sp);}
#ifdef GLASS
/* 물결 높이 */
float ring(float r,float a,float s){float f=a*.62;return s*sin(34.*(r-f))*exp(-a*1.15)*smoothstep(f+.05,f-.10,r)*exp(-r*.8);}
float wh(vec2 x,int id){float t=uT+float(id)*1.37;float a=mod(t,4.1);vec2 c=.10*vec2(sin(float(id)*2.1),cos(float(id)*3.7));float h=ring(length(x-c),a,.017);float w=uW[id>>2][id&3];if(w>=0.)h+=ring(length(x),w*1.25,.034);
 h+=.0024*(sin(dot(x,vec2(13.,7.))+t*2.1)+sin(dot(x,vec2(-8.,15.))-t*1.7)+sin(dot(x,vec2(17.,-11.))+t*1.3));return h;}
vec2 wg(vec2 x,int id){vec2 e=vec2(.006,0);return vec2(wh(x+e.xy,id)-wh(x-e.xy,id),wh(x+e.yx,id)-wh(x-e.yx,id))/.012;}
float wl(vec2 x,int id){vec2 e=vec2(.020,0);return(wh(x+e.xy,id)+wh(x-e.xy,id)+wh(x+e.yx,id)+wh(x-e.yx,id)-4.*wh(x,id))/.0004;}
vec3 glass(vec3 p,vec3 d,int id){
 vec4 b=uKB[id],D=uKD[id],C=uKC[id];vec3 off=vec3(b.xy,D.w-pr(id)),q=p-off,n=nrm(p,id);
 float F=.04+.96*pow(1.-sat(dot(-d,n)),5.);vec3 rf=reflect(d,n);vec3 acc=env(rf)*F;float nl=sat(dot(n,L));
 vec3 h=normalize(L-d);acc+=vec3(1.,.97,.93)*.9*pow(sat(dot(n,h)),240.);
 vec3 tp=vec3(1.-F),r=refract(d,n,1./1.5),a=q-n*.005;
 // 서리 유리
 if(C.w<2.5){float s=0.;for(int i=0;i<36;i++){float e=-cap(a+r*s,b.zw,D);if(e<.0015&&i>2)break;s+=max(e,.004);}vec3 x=a+r*s;vec2 g=x.xy+b.xy+r.xy/max(-r.z,.25)*max(x.z+off.z,0.);
  float lo=log2(uZ*.15*uRes.x/S.x);vec3 bk=(bgl(scr(g),lo)+bgl(scr(g+vec2(.07,.05)),lo)+bgl(scr(g+vec2(-.06,.07)),lo)+bgl(scr(g+vec2(.01,-.08)),lo))*.25;
  float ao=occ(p,n),sh=nl>0.?shd(p+n*.006):0.;float gl=sat(-dot(q.xy,L.xy)/.34);float dp=sat(q.z/D.x);
  vec3 T=exp(-(1.-C.rgb)*(.25+s)*1.9);vec3 sc=mix(C.rgb,vec3(1),.30)*(.40+.34*nl*sh+.38*gl*gl*(1.-.4*dp)+.10*dp);
  float ed=smoothstep(.0,.17,-rbox(q.xy-vec2(0.,.022),b.zw-D.y,.12));vec3 c=mix(bk*T*1.22+C.rgb*.05,sc,.36+.14*dp);c=mix(c*vec3(.90,.97,.96),c,ed);
  vec3 m=a+r*max((a.z-.20)/max(-r.z,.2),0.);float pl=length((m.xy-vec2(0.,.05))*vec2(1.,1.12))-.13;c=mix(c,vec3(.93,.985,.975)*(.72+.3*sh),.60*smoothstep(.20,-.12,pl)*smoothstep(.86,.98,n.z));
  if(n.z>.55&&q.z>D.x*.62){vec4 k=leg(p.xy,0.);c=mix(c,k.rgb*(.6+.5*sh),k.a);}
  return acc*.85+tp*c*mix(.62,1.,ao)+vec3(1.)*.10*pow(sat(dot(n,h)),26.)*sh;}
 bool wt=C.w>3.5;float dist=0.;bool tf=n.z>.90,dn=!tf;vec3 x=r;
 for(int k=0;k<6;k++){
  if(wt&&!dn&&r.z<-.05&&a.z>.36){vec3 m=a+r*((a.z-.36)/-r.z);if(cap(m,b.zw,D)<-.035){dn=true;vec2 g=wg(m.xy,id);vec3 wn=normalize(vec3(-g,1.));acc+=tp*env(reflect(r,wn))*(.045+.30*pow(1.-sat(dot(-r,wn)),4.));acc+=tp*vec3(1.,.98,.95)*.8*pow(sat(dot(reflect(r,wn),L)),60.);
    vec4 kk=leg(m.xy+b.xy-g*.02,0.);vec3 r2=refract(r,wn,1./1.10);if(dot(r2,r2)>.5)r=normalize(r2);a=m;
    acc+=tp*kk.a*kk.rgb*.9;tp*=1.-kk.a;}}
  float s=0.;for(int i=0;i<44;i++){float e=-cap(a+r*s,b.zw,D);if(e<.0012&&i>2)break;s+=max(e,.0025)*.95;}
  if(!wt&&!dn&&r.z<-.05){float g=(a.z-.20)/-r.z;if(g>0.&&g<s){dn=true;vec3 m=a+r*g;vec4 kk=leg(m.xy+b.xy,0.);if(kk.a>.01){float gn=grain(m.xy*vec2(.35,1.6)+float(id));vec2 lx=m.xy+b.xy,le=vec2(.016,0.);vec2 bv=vec2(leg(lx+le.xy,1.2).a-leg(lx-le.xy,1.2).a,leg(lx+le.yx,1.2).a-leg(lx-le.yx,1.2).a);vec3 gnv=normalize(vec3(gn*.26-bv*.55+m.xy*vec2(-.55,.50)+vec2(-.16,.10),1.));vec3 ge=env(reflect(r,gnv));acc+=tp*kk.a*vec3(1.,.66,.22)*(ge*.86+.03);tp*=1.-kk.a;}}}
  dist+=s;a+=r*s;vec3 g=a+off;if(g.z<.012||a.z<.016){break;}
  vec3 m=-normalize(vec3(1,-1,-1)*cap(a+vec3(1,-1,-1)*.0014,b.zw,D)+vec3(-1,-1,1)*cap(a+vec3(-1,-1,1)*.0014,b.zw,D)+vec3(-1,1,-1)*cap(a+vec3(-1,1,-1)*.0014,b.zw,D)+vec3(1)*cap(a+vec3(1)*.0014,b.zw,D));
  x=refract(r,m,1.5);if(dot(x,x)<.5||k==5){r=reflect(r,m);a+=m*.005;x=r;continue;}
  float f=.04+.96*pow(1.-sat(dot(x,-m)),5.);if(x.z>-.03){return acc+tp*(1.-f)*env(x)*exp(-(1.-C.rgb)*dist*1.6);}
  a+=x*((g.z)/-x.z);tp*=1.-f;break;}
 vec2 fx=a.xy+b.xy;vec3 c=max(abs(a.x)-b.z,abs(a.y)-b.w)<0.?under(fx,a.xy):desk(fx);
 if(wt&&max(abs(a.x)-b.z,abs(a.y)-b.w)<0.){float cs=clamp(1.-wl(a.xy*1.02,id)*.046,.50,2.9);vec3 aq=mix(bg(scr(fx)),vec3(.30,.70,.84),.62);c=aq*(.36+.60*cs);}
 return acc+tp*c*exp(-(1.-C.rgb)*dist*1.6);}
#endif
vec3 shade(vec2 w){
 if(w.x<-BX.x-.7||w.x>BX.x+1.8||w.y<-BX.y-1.8||w.y>BX.y+.9)return bg(scr(w));
 if(abs(w.x)>BX.x+.12||w.y>BX.y+ZM*TA+.15||w.y<-BX.y-.12)return desk(w);
 vec3 d=normalize(vec3(w*PK+vec2(0.,TA),-1.));vec3 o=vec3(w,0.)+d*(ZM/d.z);float t=0.;int id=-1;bool hit=false;
 for(int i=0;i<84;i++){vec3 p=o+d*t;if(p.z<0.)break;float s=map(p,id);if(s<.0009){hit=true;break;}t+=s*.93;}
 if(!hit)return desk(w);vec3 p=o+d*t;
#ifdef GLASS
 if(id>=0)return glass(p,d,id);
#endif
 return solid(p,d,id);}
void main(){vec2 P=px();vec3 c=vec3(0);for(int a=0;a<4;a++){vec2 j=(vec2(float(a%2)+.25*float(a/2),float(a/2)+.25*float(1-a%2))+.12)/2.-.5;vec2 w=(P+j*S.x/uRes.x-uA)/uZ;w.y=-w.y;c+=min(shade(w),1.35);}done(min(c*.25,1.));}`;

/* 유리를 지난 빛이 바닥에 맺히는 무늬: 빛알을 직접 쏘아 쌓는다 */
const PHVS = `
uniform vec4 uCE;uniform vec2 uLE;uniform float uS;uniform int uG,uWv;uniform sampler2D uI;out vec3 vC;
float hh(float n){return fract(sin(n)*43758.5453);}
vec3 gn(vec3 a,vec2 b,vec4 D){vec2 e=vec2(1.,-1.)*.0014;return normalize(e.xyy*cap(a+e.xyy,b,D)+e.yyx*cap(a+e.yyx,b,D)+e.yxy*cap(a+e.yxy,b,D)+e.xxx*cap(a+e.xxx,b,D));}
void main(){gl_PointSize=1.;gl_Position=vec4(3.,3.,0.,1.);vC=vec3(0);int M=uG*uG,k=gl_VertexID/M,j=gl_VertexID%M;float ix=float(j%uG),iy=float(j/uG);
 vec4 b=uKB[k],D=uKD[k],C=uKC[k];float e1=hh(ix*12.9+iy*78.2+uS),e2=hh(ix*39.3+iy*11.1+uS*1.7),e3=hh(ix*7.7+iy*53.9+uS*2.3),e4=hh(ix*91.7+iy*3.3+uS*3.1);
 vec2 u=(vec2(ix+e1,iy+e2))/float(uG);vec3 lc=normalize(LCAU);vec2 sf=abs(lc.xy/lc.z)*(D.x+.03);vec2 W=2.*b.zw+sf+.06;vec3 o=vec3(vec2(-b.z-sf.x-.03,-b.w-.03)+u*W,D.x+.03);float ar=W.x*W.y;
 vec2 dj=.085*sqrt(e3)*vec2(cos(e4*6.283),sin(e4*6.283));vec3 r=-normalize(lc+vec3(dj,0.));
 float s=0.;bool hit=false;for(int i=0;i<44;i++){vec3 p=o+r*s;if(p.z<0.)break;float e=cap(p,b.zw,D);if(e<.001){hit=true;break;}s+=e*.95;}if(!hit)return;
 vec3 a=o+r*s,n=gn(a,b.zw,D);float w=1.-(.04+.96*pow(1.-sat(dot(-r,n)),5.));float io=1.485+.022*float(uWv);r=refract(r,n,1./io);a-=n*.005;float ds=0.;bool ok=false,gp=false;
 for(int q=0;q<5;q++){float t=0.;for(int i=0;i<40;i++){float e=-cap(a+r*t,b.zw,D);if(e<.0012&&i>2)break;t+=max(e,.0025)*.95;}
  if(C.w<3.5&&!gp&&r.z<0.){float g=(a.z-.20)/-r.z;if(g>0.&&g<t){gp=true;vec2 m=(a+r*g).xy+b.xy;if(textureLod(uI,vec2(m.x,-m.y)/(2.*uLE)+.5,1.).a>.5)return;}}
  a+=r*t;ds+=t;if(a.z<.016){ok=true;break;}vec3 m=-gn(a,b.zw,D);vec3 x=refract(r,m,io);if(dot(x,x)<.5){r=reflect(r,m);a+=m*.005;continue;}
  w*=1.-(.04+.96*pow(1.-sat(dot(x,-m)),5.));if(x.z>-.02)return;a+=x*((a.z+D.w)/-x.z);ok=true;break;}
 if(!ok)return;vec2 f=(a.xy+b.xy-uCE.xy)/(uCE.zw-uCE.xy);gl_Position=vec4(f*2.-1.,0.,1.);
 vC=(uWv==0?vec3(1,0,0):uWv==1?vec3(0,1,0):vec3(0,0,1))*w*ar*exp(-(1.-C.rgb)*ds*2.4);}`;

async function caustics(gl, S, ce) {
  const g = gl.g, w = Math.round((ce[2] - ce[0]) * 140), h = Math.round((ce[3] - ce[1]) * 140), t = g.createTexture();
  g.bindTexture(g.TEXTURE_2D, t); g.texImage2D(g.TEXTURE_2D, 0, g.RGBA16F, w, h, 0, g.RGBA, g.HALF_FLOAT, null);
  g.texParameteri(g.TEXTURE_2D, g.TEXTURE_MIN_FILTER, g.LINEAR_MIPMAP_LINEAR); g.texParameteri(g.TEXTURE_2D, g.TEXTURE_MAG_FILTER, g.LINEAR); g.texParameteri(g.TEXTURE_2D, g.TEXTURE_WRAP_S, g.CLAMP_TO_EDGE); g.texParameteri(g.TEXTURE_2D, g.TEXTURE_WRAP_T, g.CLAMP_TO_EDGE);
  const f = g.createFramebuffer(); g.bindFramebuffer(g.FRAMEBUFFER, f); g.framebufferTexture2D(g.FRAMEBUFFER, g.COLOR_ATTACHMENT0, g.TEXTURE_2D, t, 0); g.viewport(0, 0, w, h); g.clearColor(0, 0, 0, 0); g.clear(g.COLOR_BUFFER_BIT);
  const head = HEAD.replace('out vec4 O;', ''), cut = head.indexOf('vec2 px()');
  const p = await progA(gl, head.slice(0, cut) + S.def + CAP + PHVS, '#version 300 es\nprecision highp float;in vec3 vC;uniform float uQ;out vec4 O;void main(){O=vec4(vC*uQ,1.);}');
  g.bindFramebuffer(g.FRAMEBUFFER, f); g.viewport(0, 0, w, h); g.useProgram(p); const u = n => g.getUniformLocation(p, n), G = 360, P = 6;
  g.uniform4fv(u('uKB'), S.KB); g.uniform4fv(u('uKC'), S.KC); g.uniform4fv(u('uKD'), S.KD); g.uniform4fv(u('uK'), new Float32Array(20)); g.uniform4f(u('uCE'), ...ce); g.uniform2f(u('uLE'), ...S.LE); g.uniform1i(u('uG'), G);
  g.activeTexture(g.TEXTURE0); g.bindTexture(g.TEXTURE_2D, S.leg); g.uniform1i(u('uI'), 0); g.uniform1f(u('uQ'), 140 * 140 / (G * G * P));
  g.enable(g.BLEND); g.blendFunc(g.ONE, g.ONE);
  for (let a = 0; a < P; a++) for (let v = 0; v < 3; v++) { g.uniform1f(u('uS'), a * 17.3 + v * 5.1); g.uniform1i(u('uWv'), v); g.drawArrays(g.POINTS, 0, G * G * S.n); if (v === 2) { g.flush(); await new Promise(r => setTimeout(r, 40)); } }
  g.disable(g.BLEND); g.bindFramebuffer(g.FRAMEBUFFER, null); g.bindTexture(g.TEXTURE_2D, t); g.generateMipmap(g.TEXTURE_2D); return t;
}

/* 각인 그리기 */
function icon(g, name, x, y, size, color, sw = 1.8) {
  g.save(); g.translate(x - size / 2, y - size / 2); g.scale(size / 24, size / 24); g.strokeStyle = g.fillStyle = color; g.lineWidth = sw; g.lineCap = g.lineJoin = 'round';
  for (const [t, a] of ICONS[name]) { let p; if (t === 'path') p = new Path2D(a.d); else { p = new Path2D(); const v = k => +a[k] || 0;
    if (t === 'circle') p.arc(v('cx'), v('cy'), v('r'), 0, 7); if (t === 'rect') p.roundRect(v('x'), v('y'), v('width'), v('height'), v('rx')); if (t === 'line') { p.moveTo(v('x1'), v('y1')); p.lineTo(v('x2'), v('y2')); }
    if (t === 'ellipse') p.ellipse(v('cx'), v('cy'), v('rx'), v('ry'), 0, 0, 7); if (t === 'polygon' || t === 'polyline') { const n = a.points.trim().split(/[\s,]+/).map(Number); for (let i = 0; i < n.length; i += 2) p[i ? 'lineTo' : 'moveTo'](n[i], n[i + 1]); if (t === 'polygon') p.closePath(); } }
    if (name === 'play' || name === 'pause' || name.startsWith('skip')) g.fill(p); g.stroke(p); }
  g.restore();
}
const hex = h => { const n = parseInt(h.slice(1), 16); return [n >> 16, n >> 8 & 255, n & 255].map(v => Math.pow(v / 255, 2.2)); };
const f1 = v => Number(v).toFixed(4), v2 = a => `vec2(${a.map(f1)})`, v3 = a => `vec3(${a.map(f1)})`, v4 = a => `vec4(${a.map(f1)})`;
const plain = (a, b, c, glow) => { const k = mk(), g = k.getContext('2d'), q = g.createLinearGradient(0, 0, W, H); q.addColorStop(0, a); q.addColorStop(.55, b); q.addColorStop(1, c); g.fillStyle = q; g.fillRect(0, 0, W, H); if (glow) { const r = g.createRadialGradient(420, 120, 0, 420, 120, 1300); r.addColorStop(0, glow); r.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = r; g.fillRect(0, 0, W, H); }
  const d = g.getImageData(0, 0, W, H), z = d.data; let s = 7; for (let i = 0; i < z.length; i += 4) { s = (s * 16807) % 2147483647; const n = (s / 2147483647 - .5) * 5; z[i] += n; z[i + 1] += n; z[i + 2] += n; } g.putImageData(d, 0, 0); return k; };

let AC; function sound(freq) {
  AC ??= new AudioContext(); const t = AC.currentTime, o = AC.createGain(); o.connect(AC.destination);
  if (freq) { o.gain.setValueAtTime(0, t); o.gain.linearRampToValueAtTime(.16, t + .008); o.gain.exponentialRampToValueAtTime(.0004, t + 1.5); for (const [k, a] of [[1, 1], [2, .32], [3, .12], [4.01, .05]]) { const s = AC.createOscillator(), q = AC.createGain(); s.frequency.value = freq * k; q.gain.value = a; s.connect(q).connect(o); s.start(t); s.stop(t + 1.6); } }
  else { const n = AC.createBuffer(1, 2400, AC.sampleRate), d = n.getChannelData(0); for (let i = 0; i < 2400; i++) d[i] = (Math.random() * 2 - 1) * Math.exp(-i / 260); const s = AC.createBufferSource(), q = AC.createBiquadFilter(); s.buffer = n; q.type = 'bandpass'; q.frequency.value = 1250; q.Q.value = .9; o.gain.value = .5; s.connect(q).connect(o); s.start(t); }
}

/* 독 하나 */
function dock(c) {
  const n = c.keys.length, TA = .36, PK = .03;
  c.keys.forEach(k => { k.h ??= .475; k.w ??= .475; k.y ??= 0; k.D ??= c.D ?? [.54, .115, .035, .03]; k.mat ??= c.mat ?? 0; k.col ??= c.col; k.ink ??= c.ink ?? '#1f1d1b'; });
  const flat = f => { const a = new Float32Array(n * 4); c.keys.forEach((k, i) => a.set(f(k), i * 4)); return a; };
  const S = { hero: 1.92, loop: 6.6, cfg: c, n, KB: flat(k => [k.x, k.y, k.w, k.h]), KD: flat(k => k.D), LE: [c.BX[0] + .3, c.BX[1] + .3], P: new Float32Array(20), V: new Float32Array(20), Hv: new Float32Array(20), W: new Float32Array(20).fill(-1), rot: 0, rt: 0, z: 0 };
  S.KC = flat(k => [...hex(k.col), k.mat]);
  const glass = c.keys.some(k => k.mat >= 2 && k.mat < 5), beam = c.keys.some(k => k.mat >= 3 && k.mat < 5);
  S.def = `#define N ${n}\n#define TRAY ${c.tray ? c.tray.type : 0}\n#define EDGE ${f1(c.edge ?? .07)}\n#define ZM ${f1(c.ZM ?? .66)}\n#define SHK ${f1(c.shk ?? .52)}\n#define LIT ${f1(c.lit ?? .93)}\n#define CAUS ${f1(beam ? c.caus ?? 1 : 0)}\nconst vec3 LDIR=${v3(c.L ?? [-.56, .56, .86])},LCAU=${v3(c.LC ?? [-.80, .52, .40])},CTINT=${v3(c.ct ?? [1, 1, 1])};\nconst vec2 BX=${v2(c.BX)};\nconst vec3 TCOL=${v3(hex(c.tray?.col ?? '#e6dbcb'))},KCOL=${v3(hex(c.knob?.col ?? '#e8dfd0'))};\n`
    + (c.tray ? `const vec2 TB=${v2(c.tray.b)},TC=${v2(c.tray.c ?? [0, 0])};const float TR=${f1(c.tray.r)},TH=${f1(c.tray.h)},TF=${f1(c.tray.f ?? .05)},RIM=${f1(c.tray.rim ?? .1)};\n` : '')
    + (c.round ? '#define ROUND\n' : '') + (glass ? '#define GLASS\n' : '') + (c.notch ? `#define NOTCH ${c.notch}\n` : '') + (c.knob ? `#define KNOB ${v4([...c.knob.at, c.knob.r, c.tray?.type === 2 ? c.tray.h - .01 : 0])}\n#define PRINT\n` : '');
  S.drawLeg = ko => { const pu = 256, k = S.lc ??= mk(Math.round(S.LE[0] * 2 * pu), Math.round(S.LE[1] * 2 * pu)), g = k.getContext('2d'); g.clearRect(0, 0, k.width, k.height); const X = x => (x + S.LE[0]) * pu, Y = y => (S.LE[1] - y) * pu;
    c.keys.forEach(q => { const x = X(q.x), y = Y(q.y + (q.oy ?? .022)), s = (q.is ?? c.is ?? .40) * pu; if (q.draw) return q.draw(g, x, y, pu, S); if (!q.icon) return;
      if (ko && !q.small) { const t = q.ko ?? q.name, z = (t.length > 3 ? .185 : t.length > 2 ? .215 : .25) * (c.ks ?? 1) * pu; text(g, t, x, y + z * .36, z, c.kw ?? 620, q.ink, 'center'); } else icon(g, q.icon, x, y, s, q.ink, q.sw ?? c.sw ?? 1.75); });
    c.print?.(g, X, Y, pu); };
  S.init = async (gl, A) => {
    S.base = desktop(c.bg(A), { dark: c.dark }); S.bgt = gl.tex(S.base); S.drawLeg(MODE.ko); S.lk = MODE.ko; S.leg = PM(gl, () => gl.tex(S.lc, { wrap: gl.g.CLAMP_TO_EDGE }));
    S.ce = [-c.BX[0] - .4, -c.BX[1] - 1.7, c.BX[0] + 1.7, c.BX[1] + .4]; S.ca = beam ? await caustics(gl, S, S.ce) : S.leg; S.p = await progA(gl, VS, HEAD + S.def + CAP + DOCKFS); S.sig = ''; };
  S.aim = (k, z, A) => c.notch && k.h > 1 ? S.pos({ ...k, y: k.y - .95 }, z, A) : S.pos(k, z, A);
  S.pos = (k, z, A) => { const h = k.D[3] + k.D[0]; return [A[0] + z * k.x / (1 - PK * h), A[1] - z * (k.y + TA * h) / (1 - PK * h)]; };
  S.view = snap => { const g = MODE.real ? 1 : 0; S.z = snap ? g : S.z + (g - S.z) * .14; if (Math.abs(S.z - g) < .001) S.z = g; const R = c.real ?? { Z: 74, A: [960, 962] }; return [Math.exp(mix(Math.log(c.Z), Math.log(R.Z), S.z)), [mix(c.A[0], R.A[0], S.z), mix(c.A[1], R.A[1], S.z)]]; };
  S.frame = (gl, o, t, m, snap) => {
    const [Z, A] = S.view(snap), dt0 = S.last === undefined || t < S.last ? 1 / 60 : t - S.last, dt = dt0 > .2 ? 1 / 60 : dt0; S.last = t;
    if (S.lk !== MODE.ko || S.dirty) { S.drawLeg(MODE.ko); PM(gl, () => gl.upd(S.leg, S.lc)); S.lk = MODE.ko; S.dirty = 0; S.sig = ''; }
    const D = c.demo.map(i => i === 'knob' ? [A[0] + Z * (c.knob.at[0] + .25), A[1] - Z * (c.knob.at[1] + .3)] : S.aim(c.keys[i], Z, A)), out = [A[0] + Math.min(900 - 0, Z * (c.BX[0] + .6)), A[1] - Z * (c.BX[1] + 1.25)], q = .21 * Z, qy = .27 * Z;
    const path = [[0, ...out], [.45, ...out], [1.45, D[0][0] + q, D[0][1] + qy], [2.75, D[0][0] + q, D[0][1] + qy], [3.55, D[1][0] + q, D[1][1] + qy], [4.95, D[1][0] + q, D[1][1] + qy], [6.1, ...out], [6.6, ...out]], cp = along(path, t), cu = m.on ? [m.x, m.y] : cp;
    let hov = -1; c.keys.forEach((k, i) => { const p = S.pos(k, Z, A); if (Math.abs(cu[0] - p[0]) < k.w * Z * 1.02 && cu[1] > p[1] - k.h * Z * .95 && cu[1] < p[1] + (k.h + .2) * Z) if (hov < 0 || !c.notch || i >= c.notch) hov = i; });
    const kp = c.knob && [A[0] + Z * c.knob.at[0], A[1] - Z * (c.knob.at[1] + .3)], onK = kp && Math.hypot(cu[0] - kp[0], cu[1] - kp[1]) < c.knob.r * Z * 1.05; if (onK) hov = -1;
    const auto = i => !m.on && ((c.demo[0] === i && t > 1.72 && t < 2.02) || (c.demo[1] === i && t > 3.85 && t < 4.15));
    if (m.down && !S.pd) { S.act = onK ? 'knob' : hov; S.dx = m.x; S.r0 = S.rt; if (hov >= 0) { if (MODE.snd) sound(c.keys[hov].hz); c.keys[hov].tap?.(S); } } if (!m.down) S.act = -1; S.pd = m.down;
    if (c.knob) { if (S.act === 'knob') S.rt = clamp(S.r0 + (m.x - S.dx) / 160, -2.35, 2.35); else if (!m.on) S.rt = 1.55 * ss(3.7, 4.7, t) - 1.55 * ss(5.6, 6.4, t) + .25; S.rot += (S.rt - S.rot) * Math.min(1, dt * 16); }
    const st = Math.max(1, Math.round(dt * 600)), hh = dt / st; for (let i = 0; i < n; i++) { const dn = (m.down && S.act === i) || auto(i), k = c.keys[i]; if (dn && !S['d' + i]) S.W[i] = 0; S['d' + i] = dn; const tg = dn ? k.dp ?? c.dp ?? .15 : 0; for (let j = 0; j < st; j++) { S.V[i] += ((tg - S.P[i]) * 1500 - S.V[i] * (dn ? 70 : 38)) * hh; S.P[i] += S.V[i] * hh; } if (Math.abs(S.P[i] - tg) < 2e-4 && Math.abs(S.V[i]) < .004) { S.P[i] = tg; S.V[i] = 0; } if (S.W[i] >= 0) S.W[i] += dt; S.Hv[i] += ((hov === i ? 1 : 0) - S.Hv[i]) * Math.min(1, dt * 14); }
    const sig = [Z.toFixed(2), A, S.rot.toFixed(3), ...S.P].join(); if (sig !== S.sig || c.alive || snap) { S.sig = sig; gl.draw(S.p, { uBg: S.bgt, uI: S.leg, uCa: S.ca, uKB: S.KB, uKC: S.KC, uKD: S.KD, uK: S.P, uW: S.W, uZ: Z, uA: A, uR: S.rot, uLE: S.LE, uCE: S.ce, uLo: Math.max(0, Math.log2(256 / (Z * gl.cv.width / W)) - .35), uT: t }); }
    clock(o, S.base.ink);
    for (let i = 0; i <= n; i++) { const isK = i === n, a = isK ? (S.ka = (S.ka ?? 0) + ((onK || S.act === 'knob' ? 1 : 0) - (S.ka ?? 0)) * Math.min(1, dt * 14)) : S.Hv[i]; if (a < .05 || isK && !c.knob) continue; const k = isK ? null : c.keys[i], p = isK ? [kp[0], kp[1] - Z * (c.knob.r + .28)] : S.pos(k, Z, A), nm = isK ? `소리 ${Math.round((S.rot + 2.35) / 4.7 * 100)}` : k.name, fs = MODE.real ? 19 : 24, y = (isK ? p[1] : p[1] - (k.h + .14) * Z) - 12 + 8 * (1 - a);
      o.globalAlpha = ss(.2, .9, a); o.font = `600 ${fs}px ${FONT}`; const w = o.measureText(nm).width + fs * 1.6; rr(o, p[0] - w / 2, y - fs * 1.3, w, fs * 1.85, fs * .92); o.fillStyle = c.dark ? 'rgba(38,35,35,.94)' : 'rgba(252,250,247,.97)'; o.shadowColor = 'rgba(30,24,18,.28)'; o.shadowBlur = 14; o.shadowOffsetY = 3; o.fill(); o.shadowColor = 'transparent'; o.shadowBlur = 0; o.shadowOffsetY = 0; text(o, nm, p[0], y, fs, 600, c.dark ? '#f1ebe4' : '#26322f', 'center'); o.globalAlpha = 1; }
    if (!m.on) cursor(o, cp[0], cp[1], auto(c.demo[0]) || auto(c.demo[1]) ? 1 : 0);
  };
  SCENES.push(S);
}
