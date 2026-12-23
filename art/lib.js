/* 공통: 화면 크기, 셰이더, 바탕화면 그리기 */
const W=1920,H=1080,FONT='"Pretendard Variable",Pretendard,"Noto Sans KR",sans-serif';
const clamp=(x,a=0,b=1)=>Math.min(b,Math.max(a,x)), mix=(a,b,t)=>a+(b-a)*t;
const ss=(a,b,x)=>{const t=clamp((x-a)/(b-a));return t*t*(3-2*t)};
const spring=(t,f=2.2,z=5)=>t<=0?0:1-Math.exp(-z*t)*Math.cos(f*2*Math.PI*t);
function rr(c,x,y,w,h,r){c.beginPath();c.roundRect(x,y,w,h,r)}
function mk(w=W,h=H){const c=document.createElement('canvas');c.width=w;c.height=h;return c}
function text(c,s,x,y,size,weight,color,align='left'){c.font=`${weight} ${size}px ${FONT}`;c.fillStyle=color;c.textAlign=align;c.textBaseline='alphabetic';c.fillText(s,x,y)}
/* 바탕화면 + 작업표시줄 */
function desktop(img,{dark=false}={}){const c=mk(),g=c.getContext('2d');g.drawImage(img,0,0,W,H);
  const th=56,y=H-th;g.save();g.beginPath();g.rect(0,y,W,th);g.clip();g.filter='blur(26px)';g.drawImage(img,0,0,W,H);g.restore();
  g.fillStyle=dark?'rgba(28,32,38,.72)':'rgba(243,245,247,.76)';g.fillRect(0,y,W,th);g.fillStyle=dark?'rgba(255,255,255,.08)':'rgba(0,0,0,.07)';g.fillRect(0,y,W,1);
  const ink=dark?'#e8ecef':'#39424a',cx=W/2-6*26;
  for(let i=0;i<6;i++){const x=cx+i*52,yy=y+28;g.strokeStyle=ink;g.fillStyle=ink;g.lineWidth=2;g.lineJoin=g.lineCap='round';
    if(i==0){for(const[a,b]of[[-9,-9],[1,-9],[-9,1],[1,1]])g.fillRect(x+a,yy+b,8,8)}
    if(i==1){g.beginPath();g.arc(x-1,yy-1,7,0,7);g.moveTo(x+4,yy+4);g.lineTo(x+9,yy+9);g.stroke()}
    if(i==2){g.beginPath();g.moveTo(x-10,yy+7);g.lineTo(x-10,yy-7);g.lineTo(x-3,yy-7);g.lineTo(x,yy-4);g.lineTo(x+10,yy-4);g.lineTo(x+10,yy+7);g.closePath();g.stroke()}
    if(i==3){g.beginPath();g.arc(x,yy,9,0,7);g.moveTo(x-9,yy);g.lineTo(x+9,yy);g.stroke();g.beginPath();g.ellipse(x,yy,4,9,0,0,7);g.stroke()}
    if(i==4){rr(g,x-8,yy-10,16,20,2);g.stroke();g.beginPath();for(const k of[-4,0,4]){g.moveTo(x-4,yy+k);g.lineTo(x+4,yy+k)}g.stroke()}
    if(i==5){g.beginPath();g.ellipse(x-5,yy+6,4,3,0,0,7);g.fill();g.beginPath();g.moveTo(x-1.5,yy+6);g.lineTo(x-1.5,yy-9);g.lineTo(x+7,yy-6);g.stroke()}}
  c.ink=ink;return c}
function clock(c,ink,a='오후 10:24',b='2026-12-23'){text(c,a,W-26,H-32,15,500,ink,'right');text(c,b,W-26,H-12,15,500,ink,'right')}
function cursor(c,x,y,down=0){c.save();c.translate(x,y);c.scale(1.5-.12*down,1.5-.12*down);c.shadowColor='rgba(0,0,0,.35)';c.shadowBlur=5;c.shadowOffsetY=2;c.beginPath();c.moveTo(0,0);c.lineTo(0,19);c.lineTo(4.6,14.8);c.lineTo(7.7,21.7);c.lineTo(10.9,20.3);c.lineTo(7.9,13.6);c.lineTo(14,13.4);c.closePath();c.fillStyle='#fff';c.fill();c.shadowColor='transparent';c.lineWidth=1.1;c.strokeStyle='#1d2226';c.stroke();c.restore()}
/* WebGL */
const VS=`#version 300 es
void main(){vec2 p=vec2((gl_VertexID<<1)&2,gl_VertexID&2);gl_Position=vec4(p*2.-1.,0,1);}`;
const HEAD=`#version 300 es
precision highp float;precision highp sampler2DArray;
uniform vec2 uRes;uniform float uT;uniform vec3 uM;uniform sampler2D uBg;out vec4 O;
const vec2 S=vec2(1920.,1080.);
#define sat(x) clamp(x,0.,1.)
vec3 lin(vec3 c){return pow(c,vec3(2.2));}vec3 srgb(vec3 c){return pow(max(c,0.),vec3(1./2.2));}
vec3 bg(vec2 P){return lin(textureLod(uBg,P/S,0.).rgb);}
vec3 bgl(vec2 P,float l){return lin(textureLod(uBg,P/S,l).rgb);}
float rbox(vec2 p,vec2 b,float r){vec2 q=abs(p)-b+r;return length(max(q,0.))+min(max(q.x,q.y),0.)-r;}
float h1(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
float vn(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h1(i),h1(i+vec2(1,0)),f.x),mix(h1(i+vec2(0,1)),h1(i+vec2(1,1)),f.x),f.y);}
vec2 px(){return vec2(gl_FragCoord.x,uRes.y-gl_FragCoord.y)*S.x/uRes.x;}
void done(vec3 c){O=vec4(srgb(c)+(h1(gl_FragCoord.xy)-.5)/255.,1.);}
`;
class GL{
  constructor(cv){this.cv=cv;const g=this.g=cv.getContext('webgl2',{antialias:false,preserveDrawingBuffer:true,powerPreference:'high-performance'});if(!g)throw Error('WebGL2');
    this.fl=g.getExtension('EXT_color_buffer_float');g.getExtension('OES_texture_float_linear');this.an=g.getExtension('EXT_texture_filter_anisotropic');g.bindVertexArray(g.createVertexArray())}
  prog(fs,raw){const g=this.g,p=g.createProgram();for(const[t,s]of[[g.VERTEX_SHADER,VS],[g.FRAGMENT_SHADER,raw?fs:HEAD+fs]]){const h=g.createShader(t);g.shaderSource(h,s);g.compileShader(h);if(!g.getShaderParameter(h,g.COMPILE_STATUS))throw Error(g.getShaderInfoLog(h));g.attachShader(p,h)}
    g.linkProgram(p);if(!g.getProgramParameter(p,g.LINK_STATUS))throw Error(g.getProgramInfoLog(p));p.u={};return p}
  tex(src,{mip=true,wrap}={}){const g=this.g,t=g.createTexture();g.bindTexture(g.TEXTURE_2D,t);g.texImage2D(g.TEXTURE_2D,0,g.RGBA,g.RGBA,g.UNSIGNED_BYTE,src);this.par(g.TEXTURE_2D,mip,wrap);return t}
  par(k,mip,wrap){const g=this.g;if(mip)g.generateMipmap(k);g.texParameteri(k,g.TEXTURE_MIN_FILTER,mip?g.LINEAR_MIPMAP_LINEAR:g.LINEAR);g.texParameteri(k,g.TEXTURE_MAG_FILTER,g.LINEAR);const w=wrap||g.MIRRORED_REPEAT;g.texParameteri(k,g.TEXTURE_WRAP_S,w);g.texParameteri(k,g.TEXTURE_WRAP_T,w);if(this.an&&mip)g.texParameterf(k,this.an.TEXTURE_MAX_ANISOTROPY_EXT,8)}
  upd(t,src,mip=true){const g=this.g;g.bindTexture(g.TEXTURE_2D,t);g.texImage2D(g.TEXTURE_2D,0,g.RGBA,g.RGBA,g.UNSIGNED_BYTE,src);if(mip)g.generateMipmap(g.TEXTURE_2D)}
  arr(cs){const g=this.g,t=g.createTexture(),k=g.TEXTURE_2D_ARRAY;g.bindTexture(k,t);g.texImage3D(k,0,g.RGBA,cs[0].width,cs[0].height,cs.length,0,g.RGBA,g.UNSIGNED_BYTE,null);cs.forEach((c,i)=>g.texSubImage3D(k,0,0,0,i,c.width,c.height,1,g.RGBA,g.UNSIGNED_BYTE,c));this.par(k,true,g.CLAMP_TO_EDGE);t.k=k;return t}
  ftex(w,h){const g=this.g,t=g.createTexture();g.bindTexture(g.TEXTURE_2D,t);g.texImage2D(g.TEXTURE_2D,0,g.RGBA32F,w,h,0,g.RGBA,g.FLOAT,null);this.par(g.TEXTURE_2D,false,g.CLAMP_TO_EDGE);const f=g.createFramebuffer();g.bindFramebuffer(g.FRAMEBUFFER,f);g.framebufferTexture2D(g.FRAMEBUFFER,g.COLOR_ATTACHMENT0,g.TEXTURE_2D,t,0);g.clearColor(0,0,0,0);g.clear(g.COLOR_BUFFER_BIT);g.bindFramebuffer(g.FRAMEBUFFER,null);return{t,f,w,h}}
  draw(p,un,to){const g=this.g;g.useProgram(p);g.bindFramebuffer(g.FRAMEBUFFER,to?to.f:null);const w=to?to.w:this.cv.width,h=to?to.h:this.cv.height;g.viewport(0,0,w,h);let n=0;un={uRes:[w,h],...un};
    for(const k in un){const l=p.u[k]??=g.getUniformLocation(p,k);if(!l)continue;const v=un[k];
      if(v instanceof WebGLTexture){g.activeTexture(g.TEXTURE0+n);g.bindTexture(v.k||g.TEXTURE_2D,v);g.uniform1i(l,n++)}
      else if(typeof v==='number')g.uniform1f(l,v);else if(v instanceof Float32Array)g.uniform4fv(l,v);else g['uniform'+v.length+'f'](l,...v)}
    g.drawArrays(g.TRIANGLES,0,3)}
}
const SCENES=[];
