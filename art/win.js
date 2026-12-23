/* 리퀴드 글래스 창: 세 가지 방식이 같은 굴절 계산을 쓴다 */
const WINFS = `uniform sampler2D uW;uniform vec2 uC,uB,uLag;uniform float uK,uScroll,uNear;uniform vec2 uTex;
const vec2 LD=vec2(-.55,-.835);
vec4 tx(vec2 q){vec2 u=(q+uB)/(2.*uB);if(u.x<0.||u.y<0.||u.x>1.||u.y>1.)return vec4(0);vec4 c=textureLod(uW,u,0.);return vec4(lin(c.rgb/max(c.a,1e-3)),c.a);}
// 끌 때 가장자리가 살짝 늦게 따라오는 젤리 변형
vec2 jelly(vec2 q){vec2 n=q/uB;float r=dot(n,n)*.5;return q+uLag*(r-.25)*.85;}
float smn(float a,float b,float k){float h=max(k-abs(a-b),0.)/k;return min(a,b)-h*h*k*.25;}
vec3 under(vec2 P);
float shape(vec2 q);
float wid(vec2 q);
vec2 gr(vec2 q){vec2 e=vec2(1.,0);return vec2(shape(q+e.xy)-shape(q-e.xy),shape(q+e.yx)-shape(q-e.yx))*.5;}
// 볼록한 유리 단면
vec3 glass(vec2 P,vec2 q,float d,float w,float depth,float frost,float tint){
 vec2 g=gr(q);float t=sat(-d/w);float a=1.-t;float sl=min(a*a*a*pow(max(1.-a*a*a*a,1e-3),-.75),3.2);
 vec3 n=normalize(vec3(g*sl,1.));vec3 c;
 for(int i=0;i<3;i++){float ior=1.46+.035*float(i);vec3 r=refract(vec3(0,0,-1),n,1./ior);vec2 o=r.xy/max(-r.z,.15)*depth;c[i]=under(P+o)[i];}
 if(frost>0.){vec3 r=refract(vec3(0,0,-1),n,1./1.47);vec2 o=r.xy/max(-r.z,.15)*depth;vec3 s=vec3(0);for(int i=0;i<8;i++){float an=float(i)*.7854+h1(gl_FragCoord.xy)*.8;s+=under(P+o+vec2(cos(an),sin(an))*9.*(1.+float(i%2)));}c=mix(c,s/8.,frost);}
 c=mix(c,vec3(.93,.96,.97),tint);
 float l=dot(normalize(g+1e-5),LD);
 float band=smoothstep(.10,.30,1.-t)*smoothstep(.95,.62,1.-t);
 c+=vec3(1.)*(.13*band*sat(l)+.07*band*sat(-l));c*=1.-.16*smoothstep(.45,1.,1.-t)*sat(.25-l);
 float line=smoothstep(-2.6,-1.2,d)*smoothstep(.4,-.5,d);c+=vec3(1.)*line*(.16+.74*pow(sat(l),1.6)+.52*pow(sat(-l),2.2));
 return c;}
vec3 drop(vec3 c,vec2 q,float s,float o){float d=shape(q-vec2(0.,s*.55));return c*(1.-o*exp(-pow(max(d,0.)/s,2.)*1.3)*smoothstep(-s,0.,d+s));}
`;
const PM = (gl, f) => { const g = gl.g; g.pixelStorei(g.UNPACK_PREMULTIPLY_ALPHA_WEBGL, true); const r = f(); g.pixelStorei(g.UNPACK_PREMULTIPLY_ALPHA_WEBGL, false); return r; };
function winState(x, y) { return { c: [x, y], v: [0, 0], e: [x, y], ev: [0, 0], last: -1 }; }
function winStep(s, target, t, stiff = 260, damp = 26) {
  let dt = s.last < 0 || t < s.last ? 1 / 30 : t - s.last; if (dt > .2) dt = 1 / 30; s.last = t;
  const n = Math.max(1, Math.round(dt * 480)), h = dt / n;
  for (let i = 0; i < n; i++) for (let k = 0; k < 2; k++) {
    s.v[k] += ((target[k] - s.c[k]) * stiff - s.v[k] * damp) * h; s.c[k] += s.v[k] * h;
    s.ev[k] += ((s.c[k] - s.e[k]) * 210 - s.ev[k] * 11) * h; s.e[k] += s.ev[k] * h;
  }
  const L = [s.c[0] - s.e[0], s.c[1] - s.e[1]], m = Math.hypot(...L), k = m > 46 ? 46 / m : 1; return [L[0] * k, L[1] * k];
}
function along(P, t) { for (let i = 1; i < P.length; i++) if (t <= P[i][0]) { const a = P[i - 1], b = P[i], k = ss(a[0], b[0], t); return [mix(a[1], b[1], k), mix(a[2], b[2], k)]; } return P.at(-1).slice(1); }
/* 마우스로 직접 끌기 */
function dragged(self, m, auto, B, handle) {
  if (m.down && !self.g) { const dx = m.x - self.s.c[0], dy = m.y - self.s.c[1]; if (Math.abs(dx) < B[0] && dy > -B[1] && dy < (handle ?? B[1])) self.g = [dx, dy]; }
  if (!m.down) self.g = null;
  if (self.g) { self.hold = [clamp(m.x - self.g[0], 260, W - 260), clamp(m.y - self.g[1], 200, H - 200)]; self.free = 240; }
  if (self.free > 0) { if (!self.g) self.free--; return self.hold; }
  return auto;
}
const btns = (g, x, y, ink, gap = 52, s = 7) => { g.strokeStyle = ink; g.lineWidth = 2; g.lineCap = 'round'; g.beginPath(); g.moveTo(x - s, y); g.lineTo(x + s, y); g.rect(x + gap - s, y - s, s * 2, s * 2); g.moveTo(x + gap * 2 - s, y - s); g.lineTo(x + gap * 2 + s, y + s); g.moveTo(x + gap * 2 + s, y - s); g.lineTo(x + gap * 2 - s, y + s); g.stroke(); };

/* 1 유리 창틀 */
SCENES.push({ hero: 3.35, loop: 8, B: [560, 370], async init(gl, A) {
  const base = desktop(A.bg5), c = base.getContext('2d'); this.base = base;
  c.save(); c.shadowColor = 'rgba(10,24,28,.38)'; c.shadowBlur = 56; c.shadowOffsetY = 24; rr(c, 1010, 150, 720, 700, 14); c.fillStyle = '#fbfcfb'; c.fill(); c.restore();
  c.save(); rr(c, 1010, 150, 720, 700, 14); c.clip(); { const im = A.bg3, k = im.height * .82; c.drawImage(im, im.width * .5 - k * .52, im.height * .16, k * 720 / 700, k, 1010, 150, 720, 700); } c.restore();
  this.bg = gl.tex(base);
  const w = mk(1120, 740), g = w.getContext('2d'); g.fillStyle = '#fdfdfc'; g.fillRect(0, 0, 1120, 740); g.clearRect(0, 0, 1120, 62);
  text(g, '사진', 40, 41, 23, 600, '#12282d'); btns(g, 942, 33, '#12282d');
  const ph = [A.bg4, A.bg1, A.bg3, A.bg6, A.bg5]; const R = [[52, 92, 610, 360], [680, 92, 388, 172], [680, 280, 388, 172], [52, 470, 388, 220], [458, 470, 610, 220]];
  R.forEach(([x, y, a, b], i) => { g.save(); rr(g, x, y, a, b, 8); g.clip(); const im = ph[i], k = Math.max(a / im.width, b / im.height); g.drawImage(im, (im.width - a / k) / 2, (im.height - b / k) * .55, a / k, b / k, x, y, a, b); g.restore(); });
  this.w = PM(gl, () => gl.tex(w, { wrap: gl.g.CLAMP_TO_EDGE }));
  this.p = gl.prog(WINFS + `
vec3 under(vec2 P){return bg(P);}
const float FR=26.;const float TP=64.;
float inner(vec2 q){return rbox(q-vec2(0.,(TP-FR)*.5),uB-vec2(FR,(TP+FR)*.5),14.);}
float shape(vec2 q){return rbox(q,uB,38.);}
float wid(vec2 q){return 20.;}
float ring(vec2 q){return max(shape(q),-inner(q));}
vec2 gring(vec2 q){vec2 e=vec2(1.,0);return vec2(ring(q+e.xy)-ring(q-e.xy),ring(q+e.yx)-ring(q-e.yx))*.5;}
void main(){vec2 P=px();vec3 c=vec3(0);
 for(int a=0;a<4;a++){vec2 p=P+(vec2(a%2,a/2)-.5)*.5;vec2 q=jelly(p-uC);float d=shape(q),di=inner(q),dr=max(d,-di);vec3 b=under(p);
  b=drop(b,q,46.,.42);float ed=smoothstep(12.,0.,d)*step(0.,d);b*=1.-.10*ed;
  if(d<1.){vec3 f;if(di<.7){vec4 k=tx(q);f=k.rgb;f*=1.-.20*smoothstep(-16.,0.,di)*sat(.6-q.y/uB.y);}
   if(di>-.7){float w=13.;vec2 g=gring(q);float t=sat(-dr/w),x=1.-t;float sl=min(x*x*x*pow(max(1.-x*x*x*x,1e-3),-.75),3.4);vec3 n=normalize(vec3(g*sl,1.));vec3 u;
     for(int i=0;i<3;i++){vec3 r=refract(vec3(0,0,-1),n,1./(1.46+.04*float(i)));u[i]=under(p+r.xy/max(-r.z,.15)*46.)[i];}
     float top=smoothstep(-uB.y+TP+6.,-uB.y+TP-14.,q.y);float fl=top*smoothstep(.12,.5,-dr/w);if(fl>0.){vec3 so=vec3(0);for(int i=0;i<10;i++){float an=float(i)*2.4,ra=62.*sqrt((float(i)+.5)/10.);so+=bgl(p+vec2(cos(an),sin(an))*ra,4.);}u=mix(u,so*.1,fl);}u=mix(u,vec3(.90,.95,.96),.12+.26*top);
     float l=dot(normalize(g+1e-5),LD);u+=vec3(1.)*(.18*smoothstep(.2,.5,x)*smoothstep(.95,.6,x)*sat(l)+.08*smoothstep(.2,.5,x)*smoothstep(.95,.6,x)*sat(-l));u*=1.-.20*smoothstep(.5,1.,x)*sat(.3-l);
     u+=vec3(1.)*smoothstep(-2.6,-1.2,dr)*(.18+.74*pow(sat(l),1.5)+.50*pow(sat(-l),2.));
     vec4 k=tx(q);u=mix(u,k.rgb,k.a*step(q.y,-uB.y+TP-4.));f=di<.7?mix(f,u,smoothstep(-.7,.7,di)):u;}
   b=mix(f,b,smoothstep(-.7,.7,d));}
  c+=b;}
 done(min(c*.25,1.));}`); this.s = winState(700, 500); },
  path: [[0, 690, 500], [.8, 690, 500], [2.0, 960, 560], [2.7, 960, 560], [4.0, 1130, 450], [5.0, 1130, 450], [6.8, 690, 500], [8, 690, 500]],
  frame(gl, o, t, m) { const T = dragged(this, m, along(this.path, t), this.B), L = winStep(this.s, T, t);
    gl.draw(this.p, { uBg: this.bg, uW: this.w, uC: this.s.c, uB: this.B, uLag: L, uT: t }); clock(o, this.base.ink); if (!m.on && !(this.free > 0)) { const q = along(this.path, t); cursor(o, q[0] - 40, q[1] - 334); } } });

/* 2 떠 있는 물방울 조작부 */
SCENES.push({ hero: 3.1, loop: 9, B: [600, 410], async init(gl, A) {
  this.base = desktop(A.bg1); this.bg = gl.tex(this.base);
  const w = mk(1200, 2400), g = w.getContext('2d'); g.fillStyle = '#fbfcfb'; g.fillRect(0, 0, 1200, 2400);
  const cov = (im, x, y, a, b, r = 0, oy = .5) => { g.save(); rr(g, x, y, a, b, r); g.clip(); const k = Math.max(a / im.width, b / im.height); g.drawImage(im, (im.width - a / k) / 2, (im.height - b / k) * oy, a / k, b / k, x, y, a, b); g.restore(); };
  const ink = '#1c282b', sub = '#435155';
  cov(A.bg4, 0, 0, 1200, 560); text(g, '호수가 얼기 전에 들리는 소리', 110, 670, 54, 660, ink);
  ['물가의 소리는 기온이 내려갈수록 멀리 간다. 새벽에는 건너편', '새 소리가 바로 옆에서 나는 것처럼 들리기도 한다.', '바람이 멎으면 잔물결이 돌에 닿는 소리만 남는다.'].forEach((s, i) => text(g, s, 110, 750 + i * 50, 29, 400, sub));
  cov(A.bg5, 110, 920, 980, 470, 10); text(g, '녹음할 때 챙길 것', 110, 1490, 42, 650, ink);
  ['바람막이를 씌우고 손으로 만지지 않는다.', '시작하고 십 초는 말없이 기다린다.', '같은 자리에서 세 번 녹음한다.', '장소와 시간을 소리로 먼저 남긴다.'].forEach((s, i) => text(g, s, 110, 1560 + i * 54, 29, 400, sub));
  cov(A.bg3, 110, 1800, 480, 400, 10); cov(A.bg2, 610, 1800, 480, 400, 10);
  this.w = PM(gl, () => gl.tex(w, { wrap: gl.g.CLAMP_TO_EDGE }));
  this.p = gl.prog(WINFS + `uniform sampler2D uUi;
vec2 gq;
vec3 page(vec2 q){vec2 u=vec2((q.x+uB.x)/1200.,(q.y+uB.y+uScroll)/2400.);return lin(textureLod(uW,u,0.).rgb);}
vec3 under(vec2 P){vec2 q=P-uC;return rbox(q,uB,34.)<0.?page(q):bg(P);}
float shape(vec2 q){float y=-uB.y+52.;float d=rbox(q-vec2(-uB.x+168.,y),vec2(142.,30.),30.);
 float n=uNear;float x=uB.x-52.;float r=22.+3.*n;float gp=mix(56.,49.,n);
 float b=smn(smn(length(q-vec2(x,y))-r,length(q-vec2(x-gp,y))-r,mix(8.,30.,n)),length(q-vec2(x-2.*gp,y))-r,mix(8.,30.,n));
 float t=rbox(q-vec2(0.,uB.y-56.),vec2(236.,34.),34.);return min(min(d,b),t);}
float wid(vec2 q){return 21.;}
void main(){vec2 P=px();vec3 c=vec3(0);
 for(int a=0;a<4;a++){vec2 p=P+(vec2(a%2,a/2)-.5)*.5;vec2 q=jelly(p-uC);float d=rbox(q,uB,34.);vec3 b=bg(p);
  float s=rbox(q-vec2(0.,26.),uB,34.);b*=1.-.40*exp(-pow(max(s,0.)/52.,2.)*1.2);
  if(d<1.){vec3 f=page(q);float g=shape(q);if(g<34.){f*=1.-.26*exp(-pow(max(shape(q-vec2(0.,7.)),0.)/11.,2.));
    if(g<.8){vec2 pp=q+uC;vec3 u=glass(pp,q,g,21.,40.,.0,.16);u=mix(u,vec3(.96,.98,.98),.36*smoothstep(-5.,-20.,g));vec4 k=textureLod(uUi,(q+uB)/(2.*uB),0.);u=mix(u,lin(k.rgb/max(k.a,1e-3)),k.a);f=mix(u,f,smoothstep(-.7,.7,g));}}
   f+=vec3(1.)*.35*smoothstep(-2.2,-.8,d)*sat(dot(normalize(q),LD));b=mix(f,b,smoothstep(-.7,.7,d));}
  c+=b;}
 done(min(c*.25,1.));}`); this.ui = mk(1200, 820); this.ut = gl.tex(this.ui, { wrap: gl.g.CLAMP_TO_EDGE }); this.s = winState(960, 500); this.near = 0; },
  frame(gl, o, t, m) {
    const P = [[0, 1180, 640], [2.2, 1180, 640], [3.0, 1462, 160], [3.9, 1420, 150], [4.8, 1040, 220], [5.1, 1040, 220], [6.2, 900, 330], [6.8, 900, 330], [7.9, 1040, 220], [9, 1180, 640]], cp = along(P, t);
    const auto = t < 5.1 ? [960, 500] : [960 + cp[0] - 1040, 500 + cp[1] - 220].map((v, k) => t > 7.9 ? [960, 500][k] : v), T = dragged(this, m, auto, this.B), L = winStep(this.s, T, t);
    const cu = m.on ? [m.x, m.y] : cp, near = ss(170, 60, Math.hypot(cu[0] - (this.s.c[0] + this.B[0] - 104), cu[1] - (this.s.c[1] - this.B[1] + 52))); this.near += (near - this.near) * .16;
    const g = this.ui.getContext('2d'), y = 52, n = this.near, ink = '#10252a'; g.clearRect(0, 0, 1200, 820);
    g.strokeStyle = ink; g.lineWidth = 2.6; g.lineCap = g.lineJoin = 'round'; g.beginPath(); g.moveTo(62, y - 8); g.lineTo(54, y); g.lineTo(62, y + 8); g.moveTo(98, y - 8); g.lineTo(106, y); g.lineTo(98, y + 8); g.stroke(); text(g, '소리 산책', 146, y + 8, 22, 600, ink);
    const gp = mix(56, 49, n), x = 1148, s = 6 + n * 1.2; g.beginPath(); g.moveTo(x - 2 * gp - s, y); g.lineTo(x - 2 * gp + s, y); g.rect(x - gp - s, y - s, 2 * s, 2 * s); g.moveTo(x - s, y - s); g.lineTo(x + s, y + s); g.moveTo(x + s, y - s); g.lineTo(x - s, y + s); g.stroke();
    ['듣기', '저장', '공유', '글자'].forEach((s, i) => text(g, s, 600 + (i - 1.5) * 112, 772, 22, 600, ink, 'center')); PM(gl, () => gl.upd(this.ut, this.ui, false));
    const sc = 460 * (.5 - .5 * Math.cos(t / 9 * Math.PI * 2)) + 40;
    gl.draw(this.p, { uBg: this.bg, uW: this.w, uUi: this.ut, uC: this.s.c, uB: this.B, uLag: L, uT: t, uScroll: sc, uNear: n }); clock(o, this.base.ink); if (!m.on && !(this.free > 0)) cursor(o, cp[0], cp[1]); } });

/* 3 통유리 창 */
function clearWindow(gl, bgwin) {
  return gl.prog(WINFS + `
vec3 under(vec2 P){return bg(P);}
float shape(vec2 q){return rbox(q,uB,min(54.,min(uB.x,uB.y)));}
float wid(vec2 q){return 44.;}
vec3 soft(vec2 P){return mix(bgl(P,4.2),bgl(P+7.,5.),.5);}
void main(){vec2 P=px();vec3 c=vec3(0);vec2 q0=jelly(P-uC);if(shape(q0)>190.){done(bg(P));return;}
 for(int a=0;a<4;a++){vec2 p=P+(vec2(a%2,a/2)-.5)*.5;vec2 q=jelly(p-uC);float d=shape(q);vec3 b=bg(p);b=drop(b,q,52.,.40);
  float ca=smoothstep(26.,2.,abs(shape(q-vec2(10.,30.))-4.))*smoothstep(0.,6.,d)*sat(q.y/uB.y);b+=vec3(1.,.98,.93)*.16*ca*(b+.25);
  if(d<1.){vec3 u=glass(p,q,d,44.,78.,0.,.05);float in_=smoothstep(-14.,-58.,d);vec3 s=mix(soft(p),vec3(.95,.97,.975),uK);u=mix(u,s,in_*.93);
   float sw=dot(q,normalize(vec2(1.,.42)))+220.+uLag.x*9.;u+=vec3(1.)*.05*smoothstep(90.,40.,abs(sw))*in_;
   vec4 k=tx(q);u=mix(u,k.rgb,k.a);b=mix(u,b,smoothstep(-.7,.7,d));}
  c+=b;}
 done(min(c*.25,1.));}`);
}
SCENES.push({ hero: 3.2, loop: 8, B: [580, 385], async init(gl, A) {
  this.base = desktop(A.bg3); this.bg = gl.tex(this.base);
  const w = mk(1160, 770), g = w.getContext('2d'), ink = '#11222c', sub = '#33464f'; text(g, '수업 자료', 66, 82, 32, 660, ink); btns(g, 992, 70, ink, 50, 7);
  ['최근', '수업 자료', '악보', '녹음', '사진', '받은 파일'].forEach((s, i) => { if (i == 1) { rr(g, 52, 184, 200, 50, 14); g.fillStyle = 'rgba(255,255,255,.62)'; g.fill(); } text(g, s, 74, 163 + i * 54, 23, i == 1 ? 640 : 500, i == 1 ? ink : sub); });
  text(g, '이름', 330, 160, 19, 550, sub); text(g, '바꾼 날', 800, 160, 19, 550, sub); text(g, '크기', 1088, 160, 19, 550, sub, 'right');
  [['드럼 구조와 8비트 리듬', '12월 21일', '2.4MB'], ['여덟 마디 창작 활동지', '12월 18일', '860KB'], ['장면 음악 감상 자료', '12월 16일', '14.2MB'], ['1학년 연주 순서', '12월 11일', '48KB'], ['겨울 연주회 악보 모음', '12월 9일', '6.1MB'], ['가창 반주 음원', '12월 3일', '31.7MB'], ['새 학기 수업 계획', '11월 28일', '320KB']].forEach(([a, b, c], i) => {
    const y = 220 + i * 70; g.fillStyle = 'rgba(17,34,44,.13)'; g.fillRect(330, y - 41, 758, 1.5); g.strokeStyle = ink; g.lineWidth = 2; rr(g, 332, y - 22, 22, 28, 4); g.stroke(); g.beginPath(); g.moveTo(338, y - 12); g.lineTo(348, y - 12); g.moveTo(338, y - 5); g.lineTo(348, y - 5); g.stroke();
    text(g, a, 376, y, 25, 560, ink); text(g, b, 800, y, 21, 450, sub); text(g, c, 1088, y, 21, 450, sub, 'right'); });
  this.w = PM(gl, () => gl.tex(w, { wrap: gl.g.CLAMP_TO_EDGE })); this.p = clearWindow(gl); this.s = winState(820, 500); },
  path: [[0, 820, 490], [.8, 820, 490], [2.1, 1120, 560], [2.8, 1120, 560], [4.2, 760, 450], [5.2, 760, 450], [6.6, 820, 490], [8, 820, 490]],
  frame(gl, o, t, m) { const T = dragged(this, m, along(this.path, t), this.B), L = winStep(this.s, T, t);
    gl.draw(this.p, { uBg: this.bg, uW: this.w, uC: this.s.c, uB: this.B, uLag: L, uT: t, uK: .52 }); clock(o, this.base.ink); if (!m.on && !(this.free > 0)) { const q = along(this.path, t); cursor(o, q[0] + 60, q[1] - 318); } } });
