const $=s=>document.querySelector(s),canvas=$('canvas'),body=document.body;
const gl=canvas.getContext('webgl2',{depth:false,alpha:false,antialias:false,powerPreference:'high-performance'});
const fail=e=>{console.error(e);delete body.dataset.ready;body.dataset.failed='1';$('#status').textContent=e.message||e;};
canvas.addEventListener('webglcontextlost',()=>fail('Graphics context lost. Reload to restart First Light.'));
let loaded=0;
async function load(url){
 const r=await fetch(url);
 if(!r.ok)throw Error('Could not load '+url+'. Reload to try again.');
 const data=new Uint8Array(await r.arrayBuffer());
 loaded+=data.length;$('#fill').style.transform='scaleX('+Math.min(.98,loaded/35100000)+')';
 if(url.endsWith('.bin')&&data[0]===31&&data[1]===139)return new Response(new Blob([data]).stream().pipeThrough(new DecompressionStream('gzip'))).arrayBuffer();
 if(url.endsWith('.bin'))return data.buffer;
 if(url.endsWith('.webp'))return createImageBitmap(new Blob([data],{type:'image/webp'}));
 return JSON.parse(new TextDecoder().decode(data));
}
const textures={},programs={},frames={},batches=[];
function compile(name,pair){
 const p=gl.createProgram();
 for(let i=0;i<2;i++){
  let s=gl.createShader(i?gl.FRAGMENT_SHADER:gl.VERTEX_SHADER);gl.shaderSource(s,pair[i]);gl.compileShader(s);gl.attachShader(p,s);gl.deleteShader(s);
 }
 gl.linkProgram(p);programs[name]={p,uniforms:{},inputs:[]};
}
function link(){
 for(let [name,{p,uniforms,inputs}] of Object.entries(programs)){
  if(!gl.getProgramParameter(p,gl.LINK_STATUS))throw Error(name+' shader failed. '+gl.getProgramInfoLog(p));
  gl.useProgram(p);
  const index=gl.getUniformBlockIndex(p,'Scene');if(index!==gl.INVALID_INDEX)gl.uniformBlockBinding(p,index,0);
  for(let i=0;i<gl.getProgramParameter(p,gl.ACTIVE_UNIFORMS);i++){
   let key=gl.getActiveUniform(p,i).name;const loc=uniforms[key]=gl.getUniformLocation(p,key);
   if(textures[key]){gl.uniform1i(loc,inputs.length);inputs.push(key)}
  }
 }
}
function bind(name,w=width,h=height){
 const {p,uniforms,inputs}=programs[name];gl.useProgram(p);
 inputs.forEach((key,i)=>{const {target,t}=textures[key];gl.activeTexture(gl.TEXTURE0+i);gl.bindTexture(target,t)});

 if(uniforms.sizePx)gl.uniform2f(uniforms.sizePx,w,h);
 return uniforms;
}
const T=gl?.TEXTURE_2D,D=gl?.TEXTURE_3D,A=gl?.TEXTURE_2D_ARRAY;
function tex(key,target,linear=true,repeat=false,mips=false){
 const t=gl.createTexture();textures[key]={t,target};gl.bindTexture(target,t);
 let f=linear?gl.LINEAR:gl.NEAREST;
 gl.texParameteri(target,gl.TEXTURE_MIN_FILTER,mips?gl.LINEAR_MIPMAP_LINEAR:f);gl.texParameteri(target,gl.TEXTURE_MAG_FILTER,f);
 for(let dir of [gl.TEXTURE_WRAP_S,gl.TEXTURE_WRAP_T,gl.TEXTURE_WRAP_R])gl.texParameteri(target,dir,repeat?gl.REPEAT:gl.CLAMP_TO_EDGE);
 return t;
}
function target(key,w,h,colors,depth,keep=false){
 const f=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,f);frames[key]={f,w,h};
 gl.drawBuffers(colors.length?colors.map((c,i)=>{
  let t=tex(c,T,c!=="lattice");gl.texStorage2D(T,1,c==="lattice"?gl.RGBA32F:gl.RGBA16F,w,h);gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0+i,T,t,0);return gl.COLOR_ATTACHMENT0+i;
 }):[gl.NONE]);
 if(depth){
  if(!keep){
   tex(depth,T,depth==='sm');gl.texStorage2D(T,1,gl.DEPTH_COMPONENT24,w,h);
   if(depth==='sm')gl.texParameteri(T,gl.TEXTURE_COMPARE_MODE,gl.COMPARE_REF_TO_TEXTURE);
  }
  gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.DEPTH_ATTACHMENT,T,textures[depth].t,0);
 }
 if(!colors.length)gl.readBuffer(gl.NONE);
 if(gl.checkFramebufferStatus(gl.FRAMEBUFFER)!==gl.FRAMEBUFFER_COMPLETE)throw Error('Unsupported graphics format for '+key);
}
function begin(key){
 let {f,w,h}=frames[key]||{f:null,w:width,h:height};gl.bindFramebuffer(gl.FRAMEBUFFER,f);gl.viewport(0,0,w,h);
}
function wind(){
 const n=64,data=new Uint8Array(n*n*n*4);
 let seed=831;
 for(const size of [4,8,16,32]){
  const grid=Float32Array.from({length:size**3*4},()=>{seed=(Math.imul(seed,1664525)+1013904223)>>>0;return (seed/4294967296-.5)});
  const cells=Array.from({length:n},(_,i)=>{let a=(i+.5)*size/n,j=Math.floor(a),t=a-j;return [j,(j+1)%size,t*t*(3-2*t)]});
  const strength=({4:.51,8:.278,16:.142,32:.07})[size]*355;
  let index=0;
  for(const z of cells)for(const y of cells)for(const x of cells)for(let c=0;c<4;c++){
   let val=0;
   for(let k=0;k<2;k++)for(let j=0;j<2;j++){
    let o=(z[k]*size+y[j])*size*4+c;
    val+=(grid[o+4*x[0]]*(1-x[2])+grid[o+4*x[1]]*x[2])*(j?y[2]:1-y[2])*(k?z[2]:1-z[2]);
   }
   data[index]=Math.max(0,Math.min(255,Math.round((size===4?128:data[index])+val*strength)));index++;
  }
 }
 tex('wind',D,true,true);gl.texImage3D(D,0,gl.RGBA8,n,n,n,0,gl.RGBA,gl.UNSIGNED_BYTE,data);
}
function buffer(target,data,usage=gl.STATIC_DRAW){
 const b=gl.createBuffer();gl.bindBuffer(target,b);gl.bufferData(target,data,usage);return b;
}
const B=gl?.ARRAY_BUFFER;
function attrib(i,n,stride,offset,div=0){
 gl.enableVertexAttribArray(i);gl.vertexAttribPointer(i,n,gl.FLOAT,false,stride*4,offset*4);gl.vertexAttribDivisor(i,div);
}
function meshes(buf){
 let r=new DataView(buf),u=new Uint8Array(buf),at=0;
 function int(){let a=r.getUint32(at,true);at+=4;return a}
 const half=Float32Array.from({length:65536},(_,v)=>((v&32768)?-1:1)*((v&1023)/1024+(v&31744?1:0))*2**(Math.max(1,(v>>10)&31)-15));
 function array(n,m,scaled){
  let data=new Float32Array(n*m),meta=at;if(scaled)at+=m*8;
  for(let j=0;j<m;j++){
   let lo=scaled?r.getFloat32(meta+8*j,true):0,scale=scaled?r.getFloat32(meta+8*j+4,true):0;
   let val=0;
   for(let i=0;i<n;i++){
    val=(val+u[at+i]+(u[at+n+i]<<8))&65535;data[i*m+j]=scaled?lo+val*scale:half[val];
   }
   at+=2*n;
  }
  return data;
 }
 const count=int();
 for(let l=0;l<count;l++){
  let k=int(),n=int(),m=int(),a=int(),v=array(n,12,true),idx=n<65536?new Uint16Array(m):new Uint32Array(m),last=0;
  for(let i=0;i<m;i++)idx[i]=last=(last+u[at+i]+(u[at+m+i]<<8)+(u[at+2*m+i]<<16)+(u[at+3*m+i]<<24))>>>0;
  at+=4*m;
  const inst=array(a,20,false);
  const cull=[2,3,4,15,16,18,22].includes(k),moving=k>=9&&k<=12;
  const vertices=buffer(B,v),indices=buffer(gl.ELEMENT_ARRAY_BUFFER,idx);
  function stream(){
   const vao=gl.createVertexArray();
   gl.bindVertexArray(vao);
   gl.bindBuffer(B,vertices);gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER,indices);
   attrib(0,3,12,0);attrib(1,3,12,3);attrib(2,4,12,6);attrib(3,2,12,10);
   const ib=buffer(B,cull?inst.byteLength:inst,cull||moving?gl.DYNAMIC_DRAW:gl.STATIC_DRAW);
   for(let i=0;i<5;i++)attrib(4+i,4,20,i*4,1);
   gl.bindVertexArray(null);
   return {vao,ib,count:cull?0:a,ranges:cull?new Int32Array(a*2):null,end:0};
  }
  const view=stream(),shadow=cull?stream():view;
  const batch={type:n<65536?gl.UNSIGNED_SHORT:gl.UNSIGNED_INT,k,m,a,view,shadow,ib:view.ib,vao:view.vao,moving};
  if(cull){
   const lo=[Infinity,Infinity,Infinity],hi=lo.map(x=>-x);
   for(let i=0;i<n;i++)for(let j=0;j<3;j++){let x=v[12*i+j];lo[j]=Math.min(lo[j],x);hi[j]=Math.max(hi[j],x)}
   const center=lo.map((x,i)=>(x+hi[i])*.5),extent=lo.map((x,i)=>center[i]-x),spheres=new Float32Array(a*4);
   for(let i=0;i<a;i++){
    let o=i*20;
    for(let j=0;j<3;j++){
     spheres[4*i+j]=inst[o+12+j]+center[0]*inst[o+j]+center[1]*inst[o+j+4]+center[2]*inst[o+j+8];

    }
    let r=0;
    for(let j=0;j<3;j++){let b=o+j*4;r+=extent[j]**2*(inst[b]**2+inst[b+1]**2+inst[b+2]**2)}
    spheres[4*i+3]=Math.sqrt(r)*1.08+(k===4?4:k===3?.44:.32);
   }
   // Adjacent foliage instances were planted in clusters. Their bounds let
   // us accept or reject whole runs without changing the order of draws.
   const boxes=new Float64Array(6*Math.ceil(a/64));
   for(let start=0,b=0;start<a;start+=64,b+=6){
    let x0=Infinity,y0=Infinity,z0=Infinity,x1=-Infinity,y1=-Infinity,z1=-Infinity;
    for(let i=start;i<Math.min(a,start+64);i++){
     const o=4*i,x=spheres[o],y=spheres[o+1],z=spheres[o+2],r=spheres[o+3];
     x0=Math.min(x0,x-r);y0=Math.min(y0,y-r);z0=Math.min(z0,z-r);
     x1=Math.max(x1,x+r);y1=Math.max(y1,y+r);z1=Math.max(z1,z+r);
    }
    boxes.set([(x0+x1)/2,(y0+y1)/2,(z0+z1)/2,(x1-x0)/2,(y1-y0)/2,(z1-z0)/2],b);
   }
   Object.assign(batch,{inst,spheres,boxes,tmp:new Float32Array(inst.length)});
  }
  batch.fixed=k===1||k===2||k===4||k===17||k===18;
  batch.casts=!(k>=5&&k<=8||k>=19||k===15&&m<400);
  batches.push(batch);
 }
 gl.bindVertexArray(null);
 if(at!==u.length)throw Error('Invalid mesh data');
}
let uniforms,pose,runtime,simulation,ubo,width,height;
let time=0,boot=false,hold=false,paused=false,dirty=true,orbitX=0,orbitY=0,zoom=0,seek=false;
async function bootRuntime(){
 const {dotnet}=await import('./dotnet.js');
 runtime=await dotnet.create();
 const assembly=runtime.getConfig().mainAssemblyName;
 const api=await runtime.getAssemblyExports(assembly);
 simulation=api.Browser;
 if(!simulation?.Frame)throw Error('First Light simulation unavailable');
}
function camera(){
 const offset=simulation.Frame(time,width/height,Number(boot)+2*Number(hold)+4*Number(seek),orbitX,orbitY,zoom)>>>2;
 seek=false;
 // Reacquire WASM views after simulation in case the managed heap grew.
 const heap=runtime.localHeapViewF32();
 const u=uniforms=heap.subarray(offset,offset+72);
 pose=heap.subarray(offset+72,offset+960);
 const guideData=heap.subarray(offset+960,offset+960+128*39*3);
 gl.bindBuffer(gl.UNIFORM_BUFFER,ubo);gl.bufferSubData(gl.UNIFORM_BUFFER,0,u);
 gl.activeTexture(gl.TEXTURE0);gl.bindTexture(T,textures.guides.t);
 gl.texSubImage2D(T,0,0,0,128,39,gl.RGB,gl.FLOAT,guideData);
 let j=0;
 for(let batch of batches)if(batch.moving){
  gl.bindBuffer(B,batch.ib);gl.bufferSubData(B,0,pose,j,16);j+=16;
 }
}
function planes(offset){
 let a=uniforms,p=new Float32Array(24);
 for(let i=0;i<6;i++){
  for(let j=0;j<4;j++){
   let k=offset+4*j;p[4*i+j]=(i===4?0:a[k+3])+(i%2?-1:1)*a[k+(i>>1)];
  }
  const o=i*4,r=Math.hypot(p[o],p[o+1],p[o+2]);for(let j=0;j<4;j++)p[o+j]/=r;
 }
 return p;
}
// Each pass owns its instance stream. Reusing the same GPU buffer for both
// passes would stall the GPU and copy millions of unchanged floats per frame.
let lastCone=false;
const matrices=[new Float32Array(16),new Float32Array(16)];
// Shadow receivers include every point on each visible ray (also for
// volumetric light). Extrude that cone toward the sun. Pair opposite
// signs to obtain the silhouette planes parallel to the light direction.
function receivers(){
 const p=planes(0),u=uniforms,extra=[],s=[];
 for(let i=0;i<4;i++){
  const o=4*i;
  s[i]=p[o]*u[36]+p[o+1]*u[37]+p[o+2]*u[38];
  if(s[i]>=0)extra.push(p[o],p[o+1],p[o+2],p[o+3]+.65);
 }
 for(let i=0;i<4;i++)if(s[i]>0)
  for(let j=0;j<4;j++)if(s[j]<0){
   const plane=[];
   for(let q=0;q<4;q++)plane.push(s[i]*p[4*j+q]-s[j]*p[4*i+q]);
   const r=Math.hypot(plane[0],plane[1],plane[2]);
   if(r>1e-5)extra.push(plane[0]/r,plane[1]/r,plane[2]/r,plane[3]/r+.65);
  }
 return extra;
}
function cullPass(shadow,viewMoved=false){
 const matrix=matrices[+shadow],offset=shadow?16:0;
 const cone=shadow&&time>17&&time<33;
 let changed=shadow&&(cone||lastCone);
 if(shadow)lastCone=cone;
 for(let i=0;i<16;i++)if(matrix[i]!==uniforms[i+offset]){changed=true;break}
 if(!changed&&(!viewMoved||time<=17))return false;
 matrix.set(uniforms.subarray(offset,offset+16));
 let p=planes(offset);
 // During a moving shadow projection both streams are redrawn anyway.
 // The stationary map must remain complete for arbitrary camera motion.
 const projected=shadow&&time>17?new Float32Array([...p,...receivers()]):p;
 for(const b of batches)if(b.spheres&&(!shadow||b.casts)){
  const fixedMap=shadow&&!cone&&b.fixed;
  if(fixedMap&&!changed)continue;
  visible(b,fixedMap?p:projected,shadow?b.shadow:b.view);
 }
 return changed;
}
function visible({inst,spheres,boxes,tmp,a},p,stream){
 let end=0,count=0,changed=false;
 const runs=stream.ranges;
 function span(begin,limit){
  if(begin===limit)return;
  if(runs[end]!==begin||runs[end+1]!==limit)changed=true;
  runs[end++]=begin;runs[end++]=limit;count+=limit-begin;
 }
 let begin=-1;
 for(let b=0,start=0;start<a;b+=6,start+=64){
  const stop=Math.min(start+64,a),x=boxes[b],y=boxes[b+1],z=boxes[b+2];
  let mask=0;
  for(let h=0;h<p.length;h+=4){
   const d=x*p[h]+y*p[h+1]+z*p[h+2]+p[h+3];
   const r=boxes[b+3]*Math.abs(p[h])+boxes[b+4]*Math.abs(p[h+1])+boxes[b+5]*Math.abs(p[h+2]);
   if(d < -r){mask=-1;break}
   if(d<r)mask|=1<<(h>>2);
  }
  if(mask===0){if(begin<0)begin=start;continue}
  if(mask===-1){if(begin>=0){span(begin,start);begin=-1}continue}
  for(let i=start;i<stop;i++){
   const o=i*4,X=spheres[o],Y=spheres[o+1],Z=spheres[o+2],r=spheres[o+3];
   let ok=true;
   for(let bits=mask;bits;bits&=bits-1){
    const h=(31-Math.clz32(bits&-bits))*4;
    if(X*p[h]+Y*p[h+1]+Z*p[h+2]+p[h+3]<-r){ok=false;break}
   }
   if(ok){if(begin<0)begin=i}
   else if(begin>=0){span(begin,i);begin=-1}
  }
 }
 if(begin>=0)span(begin,a);
 if(!changed&&end===stream.end)return;
 stream.count=count;stream.end=end;
 if(!count)return;
 gl.bindBuffer(B,stream.ib);
 if(end===2){gl.bufferSubData(B,0,inst,20*runs[0],20*count);return}
 let j=0;
 for(let i=0;i<end;i+=2){
  const start=runs[i]*20,stop=runs[i+1]*20;
  if(stop-start>=120){tmp.set(inst.subarray(start,stop),j);j+=stop-start}
  else for(let q=start;q<stop;q++)tmp[j++]=inst[q];
 }
 gl.bufferSubData(B,0,tmp,0,j);
}
function objects(shadow,mode=0){
 if(!shadow)begin('scene');
 if(mode!==2)gl.clear(gl.DEPTH_BUFFER_BIT|gl.COLOR_BUFFER_BIT);
 let u=bind(shadow?'cast':'geometry');
 gl.uniformMatrix4fv(u.chest,false,pose,864,16);
 for(const batch of batches){
  const {k,m}=batch;
  if(k===8||k===7&&uniforms[34]<0||shadow&&!batch.casts)continue;
  if(mode && (mode===1)!==batch.fixed)continue;
  if(k===6&&uniforms[34]>7&&uniforms[33]<2.5&&Math.abs(uniforms[32])<4)continue;
  const {vao,count}=shadow?batch.shadow:batch.view;
  if(!count)continue;
  if(k===3)u=bind(shadow?'leafCast':'leaves');
  if(k===7)u=bind('motes');
  if(u.k)gl.uniform1f(u.k,k);gl.bindVertexArray(vao);
  gl.drawElementsInstanced(gl.TRIANGLES,m,batch.type,0,count);
  if(k===7||k===3)u=bind(shadow?'cast':'geometry');
 }
}
let cacheValid=false;
function render(){
 camera();const shifted=cullPass(true,cullPass(false));
 gl.enable(gl.DEPTH_TEST);gl.depthMask(true);gl.depthFunc(gl.LESS);
 gl.enable(gl.POLYGON_OFFSET_FILL);gl.polygonOffset(1.6,1.5);
 // Cache only rigid casters with a stationary sun. Copy the exact depth
 // before drawing every animated caster at its current pose.
 if(time<=17||time>=33){
  if(shifted||!cacheValid){
   begin('staticShadow');objects(true,1);cacheValid=true;
  }
  begin('shadow');
  gl.bindFramebuffer(gl.READ_FRAMEBUFFER,frames.staticShadow.f);
  gl.blitFramebuffer(0,0,2048,2048,0,0,2048,2048,gl.DEPTH_BUFFER_BIT,gl.NEAREST);
  objects(true,2);
 }else{
  cacheValid=false;begin('shadow');objects(true);
 }
 gl.disable(gl.POLYGON_OFFSET_FILL);objects(false);
 const hasWater=!!(time>=16||zoom>0||orbitX);
 if(hasWater){
  begin('water');gl.clear(gl.COLOR_BUFFER_BIT);
  gl.depthMask(false);gl.depthFunc(gl.LEQUAL);gl.enable(gl.BLEND);gl.blendFunc(gl.ONE,gl.ONE);
  bind('liquid');
  for(const {vao,k,m,a,type} of batches)if(k===8){
   gl.bindVertexArray(vao);gl.drawElementsInstanced(gl.TRIANGLES,m,type,0,a);
  }
  gl.disable(gl.BLEND);
 }
 gl.bindVertexArray(null);gl.disable(gl.DEPTH_TEST);
 function draw(){gl.drawArrays(gl.TRIANGLES,0,3)}
 begin('fog');bind(hasWater?'fog':'fogDry',width/2,height/2);draw();
 begin('light');bind(hasWater?'light':'lightDry');draw();
 begin('bright');bind('bright');draw();
 for(let i=0;i<2;i++){
  textures.src=textures[i?'temp':'bloom'];begin(i?'bright':'blur');
  const u=bind('blur',width/4,height/4);gl.uniform2f(u.axis,i?0:height/806,i?height/806:0);draw();
 }
 begin();bind('grade');draw();
}
const resolution=$('#resolution');
function renderWidth(){
 const physical=canvas.getBoundingClientRect().width*devicePixelRatio;
 const max=Math.min(gl.getParameter(gl.MAX_TEXTURE_SIZE),gl.getParameter(gl.MAX_VIEWPORT_DIMS)[0],4096);
 const requested=Number(resolution.value)||Math.max(innerWidth<850?1280:1920,physical);
 return 4*Math.floor(Math.min(requested,max)/4);
}
function allocate(w){
 if(w===width)return;
 if(width){
  gl.bindFramebuffer(gl.FRAMEBUFFER,null);
  for(const key of ['scene','water','fog','light','bright','blur'])gl.deleteFramebuffer(frames[key].f);
  for(const key of ['norms','tex','dep','fluid','fogLayer','airLayer','hdr','bloom','temp'])gl.deleteTexture(textures[key].t);
 }
 gl.activeTexture(gl.TEXTURE0);
 width=canvas.width=w;height=canvas.height=Math.round(w*.42/4)*4;
 if(!frames.staticShadow)target('staticShadow',2048,2048,[],'staticDepth');
 if(!frames.shadow)target('shadow',2048,2048,[],'sm');
 target('scene',width,height,['norms','tex'],'dep');
 target('water',width,height,['fluid'],'dep',true);
 target('fog',width/2,height/2,['fogLayer','airLayer']);
 target('light',width,height,['hdr']);
 target('bright',width/4,height/4,['bloom']);target('blur',width/4,height/4,['temp']);textures.src=textures.bloom;
}
async function run(){
 if(!gl||!(gl.getExtension('EXT_color_buffer_float')||gl.getExtension('EXT_color_buffer_half_float')))throw Error('This scene needs WebGL 2 with floating-point render targets. Try a browser with hardware acceleration enabled.');
 const engine=bootRuntime();
 const data=Promise.all(['packed','spray','basin','pano'].map(name=>load(name+'.bin')));
 const maps=Promise.all(Array.from({length:28},(_,i)=>load(i+'.webp')));
 // Compute the same four noise hashes once per lattice cell. Retain the
 // procedural path on hardware with only half-float framebuffer support.
 const lookup=!!gl.getExtension('EXT_color_buffer_float');
 for(const [name,pair] of Object.entries(await load('shaders.json'))){
  if(!lookup){
   if(name==='lattice')continue;
   pair[1]=pair[1].replace(/uniform sampler2D lattice;[\s\S]*?\n}\n/,'').replaceAll('airNoise(','noise(');
  }
  compile(name,pair);
 }
 allocate(renderWidth());
 wind();
 const [packed,spray,basin,pano]=await data;
 $('#status').textContent='Preparing the light…';

 meshes(packed);
 ubo=buffer(gl.UNIFORM_BUFFER,288,gl.DYNAMIC_DRAW);gl.bindBufferBase(gl.UNIFORM_BUFFER,0,ubo);
 tex('guides',T,false);gl.texStorage2D(T,1,gl.RGB32F,128,39);
 tex('source',D);gl.texImage3D(D,0,gl.RGBA8,224,152,144,0,gl.RGBA,gl.UNSIGNED_BYTE,new Uint8Array(spray));
 tex('heights',T);gl.texImage2D(T,0,gl.R16F,512,512,0,gl.RED,gl.FLOAT,new Float32Array(basin));
 tex('pano',T,true,true,true);gl.texImage2D(T,0,gl.RGBA16F,1024,512,0,gl.RGBA,gl.HALF_FLOAT,new Uint16Array(pano));gl.generateMipmap(T);
 tex('atlas',A,true,true,true);gl.texStorage3D(A,11,gl.RGBA8,1024,1024,28);
 (await maps).forEach((img,i)=>{gl.texSubImage3D(A,0,0,0,i,1024,1024,1,gl.RGBA,gl.UNSIGNED_BYTE,img);img.close()});gl.generateMipmap(A);
 await engine;
 if(lookup)target('lookup',256,256,['lattice']);
 link();
 if(lookup){begin('lookup');bind('lattice');gl.drawArrays(gl.TRIANGLES,0,3)}
 render();
 const err=gl.getError();if(err)throw Error('WebGL initialization failed ('+err+')');
 $('#fill').style.transform='scaleX(1)';
 body.dataset.ready='1';console.info('First Light',runtime.getConfig().mainAssemblyName,gl.drawingBufferWidth,gl.drawingBufferHeight);
 const resize=()=>{clearTimeout(wait);wait=setTimeout(()=>{
  if(renderWidth()===width)return;
  try{allocate(renderWidth());dirty=true;last=0}catch(error){fail(error)}
 },130)};
 let wait;
 new ResizeObserver(resize).observe(canvas);
 window.addEventListener('resize',resize);document.addEventListener('fullscreenchange',resize);
 resolution.onchange=()=>{resize();reveal();canvas.focus()};
 resolution.onfocus=()=>{clearTimeout(timer);body.classList.remove('quiet')};
 resolution.onblur=reveal;
 resize();reveal();requestAnimationFrame(tick);
}
let last=0,report=0,framesDrawn=0,timer;
function tick(now){
 if(!paused&&last)time+=Math.min(.1,(now-last)/1000);
 last=now;
 if(!paused||dirty){try{render()}catch(error){fail(error);return}dirty=false;framesDrawn++}
 if(now-report>900){
  $('#fps').textContent=Math.round(1000*framesDrawn/(now-report))+' FPS  ·  '+width+' × '+height+'  ·  '+time.toFixed(1)+' s';report=now;framesDrawn=0;
 }
 requestAnimationFrame(tick);
}
function reveal(){clearTimeout(timer);body.classList.remove('quiet');timer=setTimeout(()=>{if(!paused&&document.activeElement!==resolution)body.classList.add('quiet')},2400)}
function key(k){
 reveal();dirty=true;
 if(k===' '){paused=!paused;last=0}
 if('r123456c'.includes(k))orbitX=orbitY=zoom=0;
 if('r123456'.includes(k)){
  time=({r:0,1:0,2:13.43,3:23,4:31,5:10.85,6:25.35})[k];
  seek=true;boot=k==='5';hold=k==='6';paused=false;last=0;
 }
 $('#pause').textContent=paused?'Play':'Pause';
 if(k==='p')$('#fps').hidden=!$('#fps').hidden;
 if(k==='f'){if(document.fullscreenElement)document.exitFullscreen();else document.documentElement.requestFullscreen?.()}
}
document.addEventListener('keydown',e=>{if(e.target!==resolution&&!e.repeat&&!e.ctrlKey&&!e.metaKey&&['r','1','2','3','4','5','6','c',' ','f','p'].includes(e.key.toLowerCase())){e.preventDefault();key(e.key.toLowerCase())}});
document.querySelectorAll('button').forEach(btn=>btn.onclick=()=>{key(btn.dataset.key);canvas.focus()});
let pointer;
canvas.onpointerdown=e=>{pointer=e.pointerId;canvas.setPointerCapture(pointer);reveal()};
canvas.onlostpointercapture=()=>pointer=null;
document.onpointerdown=reveal;
document.onpointermove=e=>{reveal();if(e.pointerId===pointer){orbitX+=e.movementX*.006;orbitY=Math.min(1.15,Math.max(-1.15,orbitY+e.movementY*.005));dirty=true}};
canvas.onwheel=e=>{e.preventDefault();zoom=Math.max(-2.4,Math.min(1.4,zoom+e.deltaY*.003));dirty=true};
document.addEventListener('visibilitychange',()=>{last=0});
run().catch(fail);
