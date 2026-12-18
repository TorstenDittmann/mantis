const {chromium}=require('playwright-core');
const [url='http://127.0.0.1:8080/',pixels='2560']=process.argv.slice(2);
(async()=>{
 const browser=await chromium.launch({channel:'chrome',headless:true,args:['--use-angle=metal','--enable-gpu','--disable-background-timer-throttling']});
 try{
 const page=await browser.newPage({viewport:{width:+pixels/2,height:Math.round(pixels*.3)},deviceScaleFactor:2});
 page.on('console',m=>{if(!/GPU stall/.test(m.text()))console.log(m.text().slice(0,420))});page.on('pageerror',e=>console.log(String(e.stack).slice(0,550)));
 page.on('response',r=>{if(r.status()>=400)console.log(r.url(),r.status())});
 await page.goto(url,{waitUntil:'domcontentloaded',timeout:120000});
 await page.waitForFunction(()=>document.body.dataset.ready||document.body.dataset.failed,null,{timeout:150000});
 if(await page.locator('body').getAttribute('data-failed'))throw Error(await page.locator('body').innerText());
 await page.evaluate(async()=>{
  const raf=()=>new Promise(resolve=>requestAnimationFrame(resolve));
  for(const t of [0,2,7,14,21,23,25.35,30,35]){
   time=t;seek=true;hold=t===25.35;paused=false;last=0;
   for(let j=0;j<18;j++)await raf();

    paused=true;dirty=false;time=t;seek=true;
    let pix=new Uint8Array(4),times=[];
    function drain(){gl.readPixels(0,0,1,1,gl.RGBA,gl.UNSIGNED_BYTE,pix)}
    for(let j=0;j<5;j++){time+=1/60;render()}drain();
    let start=performance.now(),prev=start;
    for(let q=0;q<6;q++){
     for(let i=0;i<12;i++){time+=1/60;render()}
     drain();let next=performance.now();times.push((next-prev)/12);prev=next;
    }
    const error=gl.getError();
    if(error)throw new Error('WebGL error '+error);
    console.log(t+' s', (72000/(prev-start)).toFixed(1)+' FPS', 'ms/frame by batch',JSON.stringify(times.map(x=>+x.toFixed(1))));

   }
 });
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
