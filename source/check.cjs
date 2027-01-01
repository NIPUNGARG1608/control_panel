﻿// Integration test. Requires Windows, Node 22+ and Chrome or Edge. Uses an isolated browser profile.
const fs=require('node:fs'),cp=require('node:child_process'),path=require('node:path'),os=require('node:os'),assert=require('node:assert/strict');
const wait=t=>new Promise(r=>setTimeout(r,t));
async function until(f){for(let i=0;i<100;i++){const v=await f();if(v)return v;await wait(90)}throw Error("Timeout "+f)}
const child=cp.spawn(process.argv[2],[],{windowsHide:true,stdio:['pipe','pipe','inherit']});
const lines=require('readline').createInterface({input:child.stdout})[Symbol.asyncIterator]();
async function host(s){if(s)child.stdin.write(s+'\n');const line=await lines.next();assert(!line.done,'Host closed');return line.value}
let browser,socket;
const dir=fs.mkdtempSync(path.join(os.tmpdir(),'PadTest-'));
async function run(){
 const url=await host(),bits=await host(),addr=new URL(url);
 let QR;try{QR=require(path.join(path.dirname(process.execPath),'node_modules/npm/node_modules/qrcode-terminal/vendor/QRCode'))}catch{}
 if(QR){let qr=new QR(4,1);qr.addData(url);qr.makeImpl(false,0);let expected=qr.modules.flat().map(Number).join('');assert.equal([...expected].filter((v,i)=>v!==bits[i]).length,0,'QR mismatch');console.log('QR matrix matches independent encoder')}
 else console.log('Independent QR check skipped, qrcode-terminal missing');
 let page=await fetch(addr.origin);assert.equal(page.status,200);assert((await page.text()).includes('ControlPad'));
 console.log('HTTP passed');const exe=['C:/Program Files/Google/Chrome/Application/chrome.exe','C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].reverse().find(x=>fs.existsSync(x));
 browser=cp.spawn(exe,['--user-data-dir='+dir,'--remote-debugging-port=0','--disable-background-networking','--disable-extensions','--no-first-run','--no-default-browser-check','--headless=new','--disable-gpu','about:blank'],{windowsHide:true,stdio:'ignore'});
 const file=path.join(dir,'DevToolsActivePort');console.log('Starting isolated browser');
 browser.on('exit',n=>console.log('browser exit',n));const port=await until(()=>fs.existsSync(file)&&fs.readFileSync(file,'utf8').split('\n')[0]);
 console.log("Opened test profile");let target=(await (await fetch('http://127.0.0.1:'+port+'/json/list')).json()).find(t=>t.type==='page');
 socket=new WebSocket(target.webSocketDebuggerUrl);
 await new Promise((r,j)=>{socket.onopen=r;socket.onerror=j});
 console.log('Browser attached');let id=0,pending=new Map();
 socket.onmessage=({data})=>{let m=JSON.parse(data);if(m.id){pending.get(m.id)(m);pending.delete(m.id)}
 if(m.method==='Network.loadingFailed'||m.method==='Network.responseReceived'||m.method==='Network.requestWillBeSent')console.log(m.method,m.params?.request?.url?.split('#')[0],m.params.errorText);if(m.method==='Runtime.exceptionThrown')console.log(m.params.exceptionDetails.exception.description)};
 const call=(method,params={})=>new Promise((r,j)=>{pending.set(++id,m=>m.error?j(Error(m.error.message)):r(m.result));socket.send(JSON.stringify({method,id,params}))});
 async function js(expression){let r=await call('Runtime.evaluate',{expression,returnByValue:true,awaitPromise:true,userGesture:true});if(r.exceptionDetails)throw Error(r.exceptionDetails.exception.description);return r.result.value}
 await call('Runtime.enable');await call('Page.enable');
 await call('Emulation.setDeviceMetricsOverride',{width:390,height:844,deviceScaleFactor:1,mobile:true});
 if(process.env.CP_PREVIEW){
   const frameId=(await call('Page.getFrameTree')).frameTree.frame.id;
   const html=fs.readFileSync(path.join(__dirname,'pad.html'),'utf8').replace("history.replaceState(null,'','/');",'').replace('connect();\n</script>', '</script>');
   await call('Page.setDocumentContent',{frameId,html});
   await js("host='Laptop';state={app:'Practice',extra:[],keys:[],common:[],selection:{mode:'shapes',token:'mock',count:3,x:null,y:null,mx:140,my:20,vertical:false}};load();edit(false);$('gate').hidden=true;main.hidden=false;$('chip').textContent=host;$('chip').className='on';true");
   assert(await js("!$('live').hidden&&document.body.scrollWidth<=innerWidth"));
   fs.writeFileSync(process.env.CP_PREVIEW,Buffer.from((await call('Page.captureScreenshot')).data,'base64'));
   return
 }
 console.log('Loading controller');await call('Page.navigate',{url});await until(async()=>await host('status')==='Confirm');
 console.log("Request pending");const code=await host('match');assert.equal(await until(()=>js("document.getElementById('code')?.textContent.replace(/ /g,'')")),code);
 assert.equal(await js("location.hash"),"");
 assert.equal(await host('approve:wrong'),'Confirm');
 assert.equal(await js('new Promise(r=>{let x=new WebSocket("ws://"+location.host+"/pad");x.onopen=()=>x.send("join:'+addr.hash.slice(1)+'");x.onclose=()=>r("closed");x.onmessage=e=>r(JSON.parse(e.data).status)})'),'denied');
 assert.equal(await host('approve:'+code),'Connected');
 await until(()=>js("document.querySelector('main')?.hidden===false"));
 assert.equal(await js("state.app"),'Excel');
 assert(await js("document.body.scrollWidth<=innerWidth"));
 if(process.env.CP_TEST_PHONE)fs.writeFileSync(process.env.CP_TEST_PHONE,Buffer.from((await call('Page.captureScreenshot')).data,'base64'));
 console.log('Approval, second phone rejection and mobile display passed');
 await js("document.querySelector('.pad').click();$('plus').click();send('do:'+state.context+':arbitrary');send('do:old:save');send('do:'+state.context+':slideforward')");
 await wait(350);assert.equal(await host('history'),'sum,nextsheet');
 await js("$('edit').click();$('macroName').value='Style';$('first').value='bold';$('second').value='italic';$('add').click();document.querySelector('.pad').click()");
 await wait(500);assert.equal(await host('history'),'sum,nextsheet,bold,italic');
 await js("ws.close()");await until(()=>js("!main.hidden && ws.readyState===1 && state?.app==='Excel'"));
 assert.equal(await js("document.querySelector('.pad').textContent.includes('Style')"),true);
 console.log('Action allowlist, context check, dial, two-step shortcut, reconnect and layout persistence passed');
 for(const p of ['PowerPoint','Word','Notepad','Browser','Illustrator','Resolve','Desktop','VS Code','Photoshop','Acrobat','Figma','VLC','Spotify','Notion','Excel']){
   await host('app:'+p);await until(()=>js("state?.app==='"+p+"'"));
   assert(await js("available.every(k=>labels[k]&&(state.keys.includes(k)||state.common.includes(k)||fav.Desktop.split(' ').includes(k)))"));
   assert(await js("dial.slice(1,3).every(k=>available.includes(k))"));
   assert(await js("document.body.scrollWidth<=innerWidth"));
 }
 await host('app:Browser');await host('address:https://reader.example/article');
 await until(()=>js('state?.app==="Browser"&&state.scope'));
 await js("$('mode').value='Read';$('mode').dispatchEvent(new Event('change'));$('scrollDown').click()");
 await until(async()=>(await host('history')).endsWith(',scroll.down'));
 assert(await js("mode==='Read'&&document.body.scrollWidth<=innerWidth"));
 await host('address:https://github.com/example/demo');await until(()=>js("state.app==='GitHub'&&mode==='Auto'"));
 await host('address:https://reader.example/next');await until(()=>js("state.app==='Browser'&&mode==='Read'"));
 console.log('Browser layout switching, persistence and scroll button passed');
 await host('app:Practice');await until(()=>js("sel?.mode==='shapes'"));
 assert(await js("!$('live').hidden && $('wheel').hidden && !main.hidden && document.body.scrollWidth<=innerWidth"));
 if(process.env.CP_LIVE)fs.writeFileSync(process.env.CP_LIVE,Buffer.from((await call('Page.captureScreenshot')).data,'base64'));
 await js("$('align-top').click()");await until(()=>js("sel.undo && !waiting"));
 await js("for(let i=0;i<50;i++){$('slide').value=i;slideInput()}");
 await until(()=>js("sel.x===49&&!waiting"));await js("$('revert').click()");await until(()=>js("sel.x===null&&!waiting"));
 await host('text');await until(()=>js("sel?.mode==='text'"));
 await js("$('slide').value=76;slideInput()");await until(()=>js("sel.size===76"));
 await js("$('heavy').click()");await until(()=>js("sel.bold===-1"));
 console.log('Live spacing, alignment, restore, text size and weight passed');
 await js("$('leave').click()");await until(async()=>await host('status')==='Ready');
 assert.notEqual(await host('url'),url);console.log('Desktop profiles, disconnect, invite rotation passed');
 await js('location.hash='+JSON.stringify(addr.hash));await until(()=>js("document.getElementById('message')?.textContent==='Pairing unavailable'"));
 console.log('Retired QR refused');
}
const watchdog=setTimeout(()=>{console.error('Test timeout');browser?.kill();child.kill();process.exit(1)},55000);
run().catch(e=>{console.error(e);process.exitCode=1}).finally(async()=>{
 clearTimeout(watchdog);socket?.close();child.stdin.end('quit\n');browser?.kill();await wait(500);
 if(path.dirname(dir)===os.tmpdir()&&path.basename(dir).startsWith('PadTest-')){
 try{fs.rmSync(dir,{recursive:true,force:true,maxRetries:3})}catch{}}
});









