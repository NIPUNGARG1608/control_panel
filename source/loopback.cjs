// Loopback integration with the real phone JS, an in-memory DOM and live WebSocket.
const fs=require('fs'),path=require('path'),cp=require('child_process'),assert=require('assert/strict'),vm=require('vm');
const modules=path.join(path.dirname(process.execPath),'node_modules/npm/node_modules');
const {WebSocket}=require(path.join(modules,'undici'));
const child=cp.spawn(process.argv[2],[],{windowsHide:true,stdio:['pipe','pipe','inherit']});
const lines=require('readline').createInterface({input:child.stdout})[Symbol.asyncIterator]();
async function host(s){if(s)child.stdin.write(s+'\n');const line=await lines.next();assert(!line.done,'Host exited');return line.value}
const wait=t=>new Promise(r=>setTimeout(r,t));
async function until(f){for(let i=0;i<80;i++){if(await f())return;await wait(50)}throw Error('Timeout '+f)}
class El{
 constructor(){this.style={setProperty(){}};this.children=[];this.dataset={};this.classList={toggle(){}}}
 append(...a){this.children.push(...a)}
 add(a){this.append(a)}
 replaceChildren(){this.children=[]}
 click(){if(!this.disabled)this.onclick()}
}
async function test(){
 const url=new URL(await host()),bits=await host();
 const QR=require(path.join(modules,'qrcode-terminal/vendor/QRCode'));let qr=new QR(4,1);qr.addData(url.href);qr.makeImpl(false,0);assert.equal(qr.modules.flat().map(Number).join(''),bits);
 let html=await (await fetch(url.origin)).text(),els={};
 for(const [,id] of html.matchAll(/\bid="(\w+)"/g))els[id]=new El();
 const main=new El(),document={getElementById:id=>els[id],querySelector:()=>main,addEventListener(){},createElement:()=>new El(),createTextNode:t=>t,documentElement:new El()};
 class Client extends WebSocket{constructor(target){super(target,{headers:{Origin:url.origin}})}}
 function probe(hello){return new Promise((r,j)=>{const x=new Client('ws://'+url.host+'/pad');x.onopen=()=>x.send(hello);x.onmessage=e=>{r(JSON.parse(e.data).status);x.close()};x.onerror=()=>j(Error('Probe connection failed'))})}
 assert.equal(await probe('join:wrong'),'denied');
 const invite='join:'+url.hash.slice(1);
 const store=new Map(),storage={setItem:(k,v)=>store.set(k,v),getItem:k=>store.get(k),removeItem:k=>store.delete(k)};
 let ctx=vm.createContext({location:url,document,WebSocket:Client,sessionStorage:storage,localStorage:storage,window:{addEventListener(){},scrollTo(){}},history:{replaceState(){url.hash=''}},navigator:{},setTimeout,setInterval,clearTimeout,Option:El,console});
 const js=s=>vm.runInContext(s,ctx);
 js(html.split('<script>')[1].split('</script>')[0]);
 await until(()=>els.code.textContent);
 assert.equal(els.code.textContent.replace(' ',''),await host('match'));
 assert.equal(await probe(invite),'denied');assert.equal(await host('approve:wrong'),'Confirm');
 await host('approve:'+await host('match'));await until(()=>js('state?.app==="Excel"'));
 console.log('QR, HTTP, phone JS, second device exclusion, approval passed');
 els.plus.click();await until(async()=>await host('history')==='nextsheet');
 const site=async(url,profile)=>{
   await host('address:'+url);await until(()=>js('state.app')===profile);
   assert(!js('JSON.stringify(state)').includes('PrivateDemo'));
   assert(js('available.every(id=>labels[id]&&(state.keys.includes(id)||state.common.includes(id)||["previous","play","next","mute","louder","softer"].includes(id)))'));
   assert(js('dial.slice(1,3).every(id=>available.includes(id))'));
 };
 await host('app:Browser');await until(()=>js('state.app==="Browser"'));
 await site('https://www.canva.com/','Canva home');
 await site('https://www.canva.com/design/PrivateDemo/Test_ab-1/edit?token=secret#page=8','Canva');
 assert(!js('JSON.stringify(state)').includes('secret'));
 assert(!els.move.hidden&&els.wheel.hidden);
 js("act('rectangle')");await until(async()=>await host('history')==='nextsheet,rectangle');
 els.fast.click();els.east.click();await until(async()=>await host('history')==='nextsheet,rectangle,fasteast');
 els.touch.setPointerCapture=()=>{};
 els.fine.click();
 els.touch.onpointerdown({pointerId:1,clientX:1,clientY:2,target:{id:'touch'}});
 els.touch.onpointermove({pointerId:1,clientX:4,clientY:42});
 els.touch.onpointerup({pointerId:1});
 await until(async()=>(await host('history')).endsWith(',south'));
 const first=js('state.context');
 await host('address:canva.com/design/PrivateDemo2/edit');
 js("send('do:'+state.context+':duplicate')");
 await until(()=>js('state.context')!==first);
 assert.equal(js("state.app"),'Canva');
 await host('focus:type');js("act('circle')");await wait(140);
 await host('focus:toolbar');js("act('duplicate')");await wait(140);
 await host('focus:page');js("send('do:'+state.context+':notarealkey')");await wait(140);
 assert.equal(await host('history'),'nextsheet,rectangle,fasteast,south');
 await site('www.canva.com/design/PrivateDemo/token/view','Canva home');
 await site('https://canva.com.bad.test/design/PrivateDemo/edit','Browser');
 for(const spoof of ['https://canva.com@invalid.test/design/PrivateDemo/edit','https://invalid.test/?next=www.canva.com/design/PrivateDemo/edit','http://canva.com/design/PrivateDemo/edit','canva.com:8080/design/PrivateDemo/edit','https://docs.google.com/presentation/d/PrivateDemo/view','https://www.youtube.com/results?search_query=watch']){
   await host('address:'+spoof);await wait(385);assert.equal(js('state.app'),'Browser');
 }
 await site('docs.google.com/document/u/1/d/PrivateDemo/edit','Google Docs');
 await site('docs.google.com/presentation/d/PrivateDemo/edit#slide=id.test','Google Slides');
 assert(!els.move.hidden);
 await site('https://docs.google.com/spreadsheets/d/PrivateDemo/edit?gid=0','Google Sheets');
 await site('youtube.com/watch?v=PrivateDemo&t=4','YouTube');els.plus.click();
 await until(async()=>(await host('history')).endsWith(',skip'));
 els.prevTab.click();await until(async()=>(await host('history')).endsWith(',prevtab'));
 await host('web:off');await until(()=>js('state.app==="Browser"'));
 await host('web:on');await until(()=>js('state.app==="YouTube"'));
 console.log('Canva, Google editors, YouTube, privacy, focus and stale tab checks passed');
 for(const [url,profile,id] of [
   ['www.figma.com/design/PrivateDemo/Art','Figma','autolayout'],
   ['github.com/example/PrivateDemo','GitHub','files'],
   ['www.notion.so/work/PrivateDemo-0123456789abcdef0123456789abcdef','Notion','inline'],
   ['open.spotify.com/album/PrivateDemo','Spotify Web','playlists'],
   ['youtube.com/shorts/PrivateDemo','YouTube','video']
 ]){
   await site(url,profile);js("act('"+id+"')");await until(async()=>(await host('history')).endsWith(','+id));
 }
 await site('www.figma.com.evil.example/design/PrivateDemo/x','Browser');
 const change=async url=>{
   const before=js('state.context');await host('address:'+url);await until(()=>js('state.context')!==before);
 };
 const choose=m=>{els.mode.value=m;els.mode.onchange();assert.equal(js('mode'),m);assert(js('layout.shown.every(id=>available.includes(id)&&labels[id])'))};
 await change('https://one.example/PrivateDemo?private=doNotLeak');
 assert(!/one.example|PrivateDemo|doNotLeak/.test(js('JSON.stringify(state)')));
 const scope=js('state.scope');assert.match(scope,/^[0-9A-F]{24}$/);
 for(const mode of ['Media','Edit','Read','Navigate','Auto','Present'])choose(mode);
 els.edit.click();els.nickname.value='Talks';els.done.click();
 els.plus.click();await until(async()=>(await host('history')).endsWith(',common.pagedown'));
 const event={pointerId:1,clientY:50,button:0};
 for(const s of [els.scrollUp,els.scrollDown,els.scrollStrip])s.setPointerCapture=()=>{};
 els.scrollUp.onpointerdown(event);els.scrollUp.onpointerup(event);
 await until(async()=>(await host('history')).endsWith(',scroll.up'));
 els.scrollStrip.onpointerdown(event);els.scrollStrip.onpointermove({...event,clientY:25});els.scrollStrip.onpointerup(event);
 await until(async()=>(await host('history')).endsWith(',scroll.down'));
 const stale=js('state.context');els.scrollUp.onpointerdown(event);
 await until(async()=>(await host('history')).endsWith(',scroll.up,scroll.up'));
 await change('two.example/other');assert(js('scrolling===null'));
 assert.notEqual(js('state.scope'),scope);assert.equal(js('mode'),'Auto');assert.notEqual(els.app.textContent,'Talks');
 const before=await host('history');
 js("send('do:"+stale+":scroll.down')");js("send('do:'+state.context+':scroll.bad')");
 await host('focus:toolbar');js("act('common.copy')");await wait(490);assert.equal(await host('history'),before);
 await host('focus:page');await change('one.example/different');
 assert.equal(js('state.scope'),scope);assert.equal(js('mode'),'Present');assert.equal(els.app.textContent,'Talks');
 console.log('Site scopes, mode persistence, button hold, swipe, stale scroll and keyboard guards passed');
 for(const [app,id] of [['VS Code','palette'],['Photoshop','newcopy'],['VLC','jumpback'],['Acrobat','startdoc'],['Spotify','shuffle'],['Figma','fit'],['Notion','inline']]){
   await host('app:'+app);await until(()=>js('state.app')===app);
   assert(js('layout.shown.every(id=>labels[id]&&available.includes(id))&&dial.slice(1,3).every(id=>available.includes(id))'));
   js("act('"+id+"')");await until(async()=>(await host('history')).endsWith(','+id));
 }
 await host('app:Desktop');await until(()=>js('state.app==="Desktop"'));
 choose('Edit');const appId=js('state.scope');
 await host('exe:other');await until(()=>js('state.scope')!==appId);assert.equal(js('mode'),'Auto');
 await host('exe:sample');await until(()=>js('state.scope')===appId);assert.equal(js('mode'),'Edit');
 const untouched=await host('history');await host('focus:password');js("act('common.copy')");await wait(170);
 await host('exe:cmd');await until(()=>js('state.limited'));assert(els.toolbox.hidden);
 js("act('common.undo');act('scroll.up')");await wait(200);assert.equal(await host('history'),untouched);
 await host('focus:page');console.log('Desktop profiles, app-specific layouts and limited windows passed');
 await host('app:Practice');await until(()=>js("sel?.mode==='shapes'"));
 assert.equal(els.live.hidden,false);assert.equal(els.wheel.hidden,true);
 const old=js('sel.token');els.align.children[3].click();await until(()=>js('sel.undo&&!waiting'));
 js("for(let i=0;i<51;i++){$('slide').value=i;slideInput()}");
 await until(()=>js('sel.x===50&&!waiting'));await until(()=>!els.revert.disabled);els.revert.click();await until(()=>js('sel.x===null&&!waiting'));
 els.vertical.click();js("$('slide').value=12;slideInput()");await until(()=>js('sel.y===12&&!waiting'));
 js("pushEdit('gy.500')");await until(()=>js("!waiting"));assert.equal(js('sel.y'),12);
 console.log('Alignment, continuous adjustment, restore, vertical axis and overflow rejection passed');
 await host('text');await until(()=>js("sel?.mode==='text'"));
 assert.notEqual(js('sel.token'),old);
 js("act('pp."+old+".size.18')");await wait(400);assert.equal(js('sel.size'),48);
 js("$('slide').value=76;slideInput()");await until(()=>js('sel.size===76'));els.heavy.click();await until(()=>js("sel.bold===-1"));
 els.slant.click();await until(()=>js("sel.italic===-1"));els.revert.click();await until(()=>js('sel.italic===0&&!waiting'));
 console.log('Text size, weight, italic, undo and stale selection rejection passed');
 js('ws.close()');await until(()=>js("ws.readyState===1&&sel?.size===76"));
 els.leave.click();await until(async()=>await host('status')==='Ready');
 assert.equal(await probe(invite),'denied');console.log('Reconnect, disconnect and retired invite rejection passed');
}
const timer=setTimeout(()=>{child.kill();process.exit(2)},65000);
test().catch(e=>{console.error(e);process.exitCode=1}).finally(()=>{clearTimeout(timer);child.stdin.end('quit\n');setTimeout(()=>process.exit(),250)});
