// node sprites.mjs : 견본 1번 엔진으로 투명 배경 키캡 그림을 뽑는다
import fs from 'fs';
import path from 'path';
import { createRequire } from 'module';
import { fileURLToPath } from 'url';
const require = createRequire(import.meta.url);
const { chromium } = require(process.env.PLAYWRIGHT || path.join(process.env.APPDATA || '', 'npm/node_modules/playwright')); // 크롬과 playwright가 있어야 한다
process.chdir(path.dirname(fileURLToPath(import.meta.url)));
const OUT = 'res'; fs.mkdirSync(OUT, { recursive: true });

/* 각인 그림: Lucide(ISC) 선 그림을 WPF가 읽는 경로 글자로 바꾼다 */
const LU = 'art/lucide/';
const LIST = `folder:폴더 globe:인터넷 file-text:문서 music:음악 calendar:일정 pencil:메모 settings:설정 search:검색 mail:메일 message-circle:대화 phone:전화 camera:사진기 image:사진 film:영화 video:영상 mic:녹음 headphones:헤드폰 volume-2:소리 play:재생 piano:건반 guitar:기타 drum:드럼 presentation:발표 monitor:화면 book-open:책 graduation-cap:학교 school:교실 users:사람들 user:사람 clipboard-list:명단 clipboard-check:확인 calculator:계산기 table:표 chart-column:그래프 printer:인쇄 scissors:캡처 download:다운로드 cloud:클라우드 hard-drive:저장소 lock:잠금 key-round:열쇠 timer:타이머 clock:시계 alarm-clock:알람 bell:알림 star:별 heart:하트 house:집 coffee:커피 gamepad-2:게임 trophy:트로피 volleyball:공 shopping-cart:장보기 map-pin:지도 sun:해 moon:달 sparkles:반짝 bot:로봇 code:코드 terminal:터미널 palette:그림판 power:전원 layout-grid:모음`.split(/\s+/).map(s => s.split(':'));
const n4 = v => +(+v).toFixed(4);
const toPath = ([t, a]) => { const v = k => +a[k] || 0;
  if (t === 'path') return a.d;
  if (t === 'circle' || t === 'ellipse') { const rx = v('r') || v('rx'), ry = v('r') || v('ry'), x = v('cx'), y = v('cy'); return `M${x - rx} ${y}A${rx} ${ry} 0 1 0 ${x + rx} ${y}A${rx} ${ry} 0 1 0 ${x - rx} ${y}Z`; }
  if (t === 'rect') { const x = v('x'), y = v('y'), w = v('width'), h = v('height'), r = Math.min(v('rx') || v('ry'), w / 2, h / 2); return r ? `M${n4(x + r)} ${y}H${n4(x + w - r)}A${r} ${r} 0 0 1 ${x + w} ${n4(y + r)}V${n4(y + h - r)}A${r} ${r} 0 0 1 ${n4(x + w - r)} ${y + h}H${n4(x + r)}A${r} ${r} 0 0 1 ${x} ${n4(y + h - r)}V${n4(y + r)}A${r} ${r} 0 0 1 ${n4(x + r)} ${y}Z` : `M${x} ${y}H${x + w}V${y + h}H${x}Z`; }
  if (t === 'line') return `M${v('x1')} ${v('y1')}L${v('x2')} ${v('y2')}`;
  const p = a.points.trim().split(/[\s,]+/); let s = ''; for (let i = 0; i < p.length; i += 2) s += (i ? 'L' : 'M') + p[i] + ' ' + p[i + 1]; return s + (t === 'polygon' ? 'Z' : ''); };
/* 줄여 쓴 경로 숫자(0 01-2 등)를 풀어 쓴다 */
const spread = d => d.replace(/([MmLlHhVvCcSsQqTtAaZz])([^MmLlHhVvCcSsQqTtAaZz]*)/g, (_, c, r) => {
  const o = []; let s = r; const arc = c === 'a' || c === 'A';
  while ((s = s.replace(/^[\s,]+/, ''))) { const m = arc && (o.length % 7 === 3 || o.length % 7 === 4) ? s.match(/^[01]/) : s.match(/^[-+]?(\d*\.\d+|\d+\.?)(e[-+]?\d+)?/i); if (!m) throw Error(d); o.push(m[0]); s = s.slice(m[0].length); }
  return c + o.join(' '); });
const nodes = {}; const lines = [];
for (const [n, ko] of LIST) {
  let a; if (n === 'music') a = [['path', { d: 'M9 18V5l12-2v13' }], ['circle', { cx: '6', cy: '18', r: '3' }], ['circle', { cx: '18', cy: '16', r: '3' }]];
  else { const f = LU + n + '.mjs'; if (!fs.existsSync(f)) { console.log('없는 그림', n); continue; } const s = fs.readFileSync(f, 'utf8'), i = s.indexOf('= ['); if (i < 0) { console.log('다른 형식', n); continue; } a = new Function('return ' + s.slice(i + 2, s.indexOf('];', i) + 1))(); }
  nodes[n] = a; lines.push(`${n}|${ko}|${a.map(toPath).map(d => spread(d).replace(/^m(\S+) (\S+)(?: (?=\S))?/, (_, x, y) => `M${x} ${y}l`).replace(/^(M\S+ \S+)l(?=[A-Za-z]|$)/, '$1')).join(' ')}`);
}
fs.writeFileSync(`${OUT}/icons.txt`, lines.join('\n'));
console.log('각인 그림', lines.length);

/* 엔진을 투명 배경용으로 고친다 */
const sub = (s, a, b) => { if (!s.includes(a)) throw Error('못 찾음: ' + a); return s.replaceAll(a, b); };
const pick = (s, a) => { const i = s.indexOf(a); return s.slice(i, s.indexOf('\n', i)); };
let lib = fs.readFileSync('art/lib.js', 'utf8'), eng = fs.readFileSync('art/engine.js', 'utf8'); const win = fs.readFileSync('art/win.js', 'utf8');
lib = sub(lib, 'vec3 bg(vec2 P){return lin(textureLod(uBg,P/S,0.).rgb);}', 'uniform float uBG,uMode;vec3 bg(vec2 P){return vec3(uBG);}');
lib = sub(lib, '+(h1(gl_FragCoord.xy)-.5)/255.', '');
eng = sub(eng, 'TA=.36,PK=.03;', 'TA=.36,PK=0.;');
eng = sub(eng, 'vec3 desk(vec2 x){return bg(scr(x))*lightAt(x);}', 'vec3 desk(vec2 x){return uMode>1.5?bg(scr(x)):bg(scr(x))*lightAt(x);}');
eng = sub(eng, 'float s=shd(vec3(x,.003)),a=occ(vec3(x,.002),vec3(0,0,1));', 'float s=shd(vec3(x,.003)),oo=0.,ow=1.;int ok_;for(int i=0;i<6;i++){float h=.012+.085*float(i);float z=max(h-map(vec3(x,.002+h),ok_),0.);oo+=z*z/h*ow*1.15;ow*=.80;}float a=exp(-oo*2.9);'); // 그림자 끝을 부드럽게
eng = sub(eng, 'vec3 shade(vec2 w){', 'vec3 shade(vec2 w){if(uMode<1.5)return desk(w);');
const html = `<!doctype html><meta charset=utf8><body style="margin:0;background:#fff"><script>${lib}\n${pick(win, 'const PM =')}\nconst ICONS=${JSON.stringify(nodes)};\n${eng}
const COL={cream:['#e8dece','#1f1d1b'],sage:['#b3caae','#1f1d1b'],apricot:['#e5b295','#1f1d1b'],butter:['#ecd894','#1f1d1b'],sky:['#b5cbd8','#1f1d1b'],charcoal:['#4d4745','#f3ece4'],m0:['#000000'],m1:['#9e9e9e'],m2:['#e0e0e0'],white:['#f3efe7'],wine:['#7d4a50'],navy:['#44546b'],lavender:['#c6bfdc']};
const U=160,SS=2,cv=mk(1920,1080),gl=new GL(cv);
function make(cols){const n=cols.length;dock({bg:()=>mk(),col:'#e8dece',Z:U*SS,A:[0,0],BX:[n/2,.5],keys:cols.map((c,i)=>({x:i-(n-1)/2,col:COL[c][0]}))});const S=SCENES.pop();S.p=gl.prog(S.def+CAP+DOCKFS);S.t=gl.tex(mk(8,8));return S;}
/* 흰 바탕과 검은 바탕을 비교해 투명도를 얻는다 */
function grab(S,mode,x0,y1,w,h,press){const Z=U*SS,pw=w*Z,ph=h*Z;S.P.set(press||new Float32Array(20));const A=[-x0*Z,y1*Z],R=[];
  for(const b of[1,0]){gl.draw(S.p,{uBG:b,uMode:mode,uI:S.t,uCa:S.t,uKB:S.KB,uKC:S.KC,uKD:S.KD,uK:S.P,uW:S.W,uZ:Z,uA:A,uR:0,uLE:S.LE,uCE:S.ce||[0,0,1,1],uLo:0,uT:0});const c=mk(pw,ph),g=c.getContext('2d',{willReadFrequently:true});g.drawImage(cv,0,0);R.push(g.getImageData(0,0,pw,ph).data);}
  const [a,b]=R,W2=Math.round(w*U),H2=Math.round(h*U),o=new ImageData(W2,H2),q=o.data;
  for(let y=0;y<H2;y++)for(let x=0;x<W2;x++){let r=0,g=0,l=0,al=0;for(let j=0;j<SS;j++)for(let i=0;i<SS;i++){const k=((y*SS+j)*pw+x*SS+i)*4;r+=b[k];g+=b[k+1];l+=b[k+2];al+=255-((a[k]-b[k])+(a[k+1]-b[k+1])+(a[k+2]-b[k+2]))/3;}
    const n=SS*SS,k=(y*W2+x)*4,f=al/255;if(al<=.5)continue;q[k]=Math.min(255,r/f);q[k+1]=Math.min(255,g/f);q[k+2]=Math.min(255,l/f);q[k+3]=al/n;}
  return o;}
const png=c=>c.toDataURL('image/png').slice(22);
/* 색마다 가로 7단계 눌림, 세로는 왼쪽에 이웃이 없을 때와 있을 때 */
function atlas(col,F=11){const c=mk(U*F,250*U/200*2),g=c.getContext('2d');c.height=2*Math.round(1.25*U);
  const A=make([col,'cream']),B=make(['cream',col,'cream']);
  for(let f=0;f<F;f++){const p=new Float32Array(20);p[0]=.20*f/(F-1);g.putImageData(grab(A,2,-1,.74,1,1.25,p),f*U,0);const r=new Float32Array(20);r[1]=p[0];g.putImageData(grab(B,2,-.5,.74,1,1.25,r),f*U,Math.round(1.25*U));}return png(c);}
function shadow(n){const S=make(Array(n).fill('cream')),L=.7,R=1.5,w=n+L+R,h=2.6,c=mk(Math.round(w*U),Math.round(h*U)),g=c.getContext('2d');
  /* 화면보다 넓어 나눠 찍는다 */
  for(let x=0;x<w-1e-6;x+=1){const ww=Math.min(1,w-x);g.putImageData(grab(S,1,-n/2-L+x,.95,Math.round(ww*U)/U,h,null),Math.round(x*U),0);}const s=mk(c.width,c.height),q=s.getContext('2d');q.filter='blur(7px)';q.drawImage(c,0,0);return png(s);}
function appIcon(size){const A=make(['sage']),im=grab(A,2,-.5,.74,1,1.25,null),k=mk(im.width,im.height);k.getContext('2d').putImageData(im,0,0);const g=k.getContext('2d');icon(g,'layout-grid',.5*U,(.74-.022-.36*.55)*U,.42*U,'#262321',size<40?2.6:1.9);
  const d=k.getContext('2d').getImageData(0,0,k.width,k.height).data;let a=1e4,b=0,l=1e4,r=0;for(let y=0;y<k.height;y++)for(let x=0;x<k.width;x++)if(d[(y*k.width+x)*4+3]>40){a=Math.min(a,y);b=Math.max(b,y);l=Math.min(l,x);r=Math.max(r,x);}
  const h=b-a+1,w=r-l+1,s=size*(size<40?1:.96)/Math.max(w,h);let src=k,sx=l,sy=a,sw=w,sh=h;while(sw*s/ s>size*2*1.01&&sw>size*2){const t=mk(Math.round(sw/2),Math.round(sh/2)),q=t.getContext('2d');q.imageSmoothingQuality='high';q.drawImage(src,sx,sy,sw,sh,0,0,t.width,t.height);src=t;sx=sy=0;sw=t.width;sh=t.height;}
  const o=mk(size,size),q=o.getContext('2d');q.imageSmoothingQuality='high';q.drawImage(src,sx,sy,sw,sh,(size-w*s)/2,(size-h*s)/2,w*s,h*s);return png(o);}
</script>`;
fs.mkdirSync('tmp', { recursive: true }); fs.writeFileSync('tmp/sprite.html', html);
const browser = await chromium.launch({ channel: 'chrome', headless: true, args: ['--use-angle=d3d11', '--enable-gpu', '--ignore-gpu-blocklist', '--force-color-profile=srgb'] });
const page = await browser.newPage({ viewport: { width: 1920, height: 1080 } });
page.on('console', m => console.log('>', m.text().slice(0, 500))); page.on('pageerror', e => console.log('ERR', e.message.slice(0, 500)));
await page.goto('file:///' + path.resolve('tmp/sprite.html').replace(/\\/g, '/'));
const save = (n, b) => { const d = Buffer.from(b, 'base64'); fs.writeFileSync(`${OUT}/${n}.png`, d); console.log(n, (d.length / 1024).toFixed(0) + 'KB'); };
/* 색은 프로그램이 밝기 3장(검정, 중간, 밝음)을 섞어 만든다 */
for (const c of ['m0', 'm1', 'm2']) save('key_' + c, await page.evaluate(k => atlas(k), c));
if (process.argv.includes('--compare')) { fs.mkdirSync('tmp/cmp', { recursive: true }); for (const c of ['cream', 'sage', 'charcoal', 'white', 'wine', 'navy', 'lavender']) fs.writeFileSync('tmp/cmp/' + c + '.png', Buffer.from(await page.evaluate(k => atlas(k), c), 'base64')); }
save('shadow1', await page.evaluate(() => shadow(1))); save('shadow5', await page.evaluate(() => shadow(5)));
const sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256], ic = []; for (const s of sizes) ic.push(Buffer.from(await page.evaluate(k => appIcon(k), s), 'base64'));
const head = Buffer.alloc(6 + 16 * sizes.length); head.writeUInt16LE(1, 2); head.writeUInt16LE(sizes.length, 4); let off = head.length;
sizes.forEach((s, i) => { const p = 6 + 16 * i; head[p] = head[p + 1] = s % 256; head.writeUInt16LE(1, p + 4); head.writeUInt16LE(32, p + 6); head.writeUInt32LE(ic[i].length, p + 8); head.writeUInt32LE(off, p + 12); off += ic[i].length; });
fs.writeFileSync(`${OUT}/app.ico`, Buffer.concat([head, ...ic])); fs.writeFileSync('tmp/icon256.png', ic.at(-1)); fs.writeFileSync('tmp/icon32.png', ic[3]);
await browser.close();
