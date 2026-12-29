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
 await host('app:Practice');await until(()=>js("sel?.mode==='shapes'"));
 assert.equal(els.live.hidden,false);assert.equal(els.wheel.hidden,true);
 const old=js('sel.token');els.align.children[3].click();await until(()=>js('sel.undo&&!waiting'));
 js("for(let i=0;i<51;i++){$('slide').value=i;slideInput()}");
 await until(()=>js('sel.x===50&&!waiting'));els.revert.click();await until(()=>js('sel.x===null&&!waiting'));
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
const timer=setTimeout(()=>{child.kill();process.exit(2)},23000);
test().catch(e=>{console.error(e);process.exitCode=1}).finally(()=>{clearTimeout(timer);child.stdin.end('quit\n');setTimeout(()=>process.exit(),250)});
