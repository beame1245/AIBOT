(() => {
  if (window.__DDAI_LOADED__) return;
  window.__DDAI_LOADED__ = true;
  let host, root, panel, list, messages, input, status;
  let config = { apiBaseUrl: "https://api.openai.com/v1", model: "gpt-4o-mini", apiKey: "" };
  let chatId = null, history = [], active = false, busy = false, controller = null;
  const fence = String.fromCharCode(96).repeat(3);
  const css = ":host{all:initial}#p{position:fixed;z-index:2147483647;right:20px;top:52px;width:540px;height:min(660px,calc(100vh - 72px));min-width:330px;min-height:390px;max-width:calc(100vw - 16px);max-height:calc(100vh - 16px);resize:both;overflow:hidden;display:none;pointer-events:auto;background:#111827;color:#f3f4f6;border:1px solid #64748b;border-radius:14px;box-shadow:0 16px 50px #0008;font:13px/1.45 Segoe UI,Arial,sans-serif;box-sizing:border-box}#p *{box-sizing:border-box}.layout{height:100%;display:grid;grid-template-columns:130px 1fr}.side{background:#0b1220;padding:10px;display:flex;flex-direction:column;min-height:0;border-right:1px solid #263244}.brand{font-weight:800;color:#a5b4fc;font-size:11px;margin:5px 2px}.muted{color:#94a3b8;font-size:10px;margin:3px}.list{flex:1;overflow:auto;margin-top:8px}.chat{display:block;width:100%;text-align:left;background:transparent;color:#cbd5e1;border:0;border-radius:6px;padding:8px;font-size:11px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;cursor:pointer}.chat.active{background:#26344d}.main{display:flex;flex-direction:column;min-width:0;min-height:0;padding:11px}.head{display:flex;justify-content:space-between;align-items:center;cursor:move;padding-bottom:9px}.title{font-size:17px;font-weight:700}.btn{background:#273449;color:#e5e7eb;border:1px solid #475569;border-radius:7px;padding:6px 9px;cursor:pointer;font-size:11px}.primary{background:#526fe5!important;color:white!important}#messages{flex:1;min-height:0;overflow:auto}.msg{background:#1b2638;border:1px solid #2b394f;border-radius:9px;padding:10px;margin:0 0 9px;overflow-wrap:anywhere}.role{font-size:9px;font-weight:800;color:#a5b4fc;margin-bottom:6px}.body{white-space:pre-wrap;color:#e5e7eb;line-height:1.55}.body pre{white-space:pre;overflow:auto;background:#0b1220;border:1px solid #334155;border-radius:6px;padding:9px;color:#e2e8f0}.composer{display:flex;gap:7px;background:#1b2638;border:1px solid #475569;border-radius:9px;padding:8px;margin-top:8px}#input{flex:1;min-width:0;min-height:48px;max-height:110px;resize:vertical;background:transparent;color:white;border:0;outline:none;font:13px Segoe UI,Arial}#status{font-size:9px;color:#94a3b8;padding-top:5px}#settings{display:none;position:absolute;inset:0;background:#0b1220;padding:18px;overflow:auto}label{display:block;margin:12px 0 5px;color:#cbd5e1;font-size:11px}label input{display:block;width:100%;padding:9px;margin-top:5px;background:#111827;color:#fff;border:1px solid #475569;border-radius:6px}.warning{padding:9px;background:#292217;border:1px solid #66512c;color:#fcdca1;font-size:10px;border-radius:6px;margin-top:12px}.actions{display:flex;justify-content:flex-end;gap:6px;margin-top:15px}";
  const el = (tag, cls, text) => { const n=document.createElement(tag); if(cls)n.className=cls; if(text!==undefined)n.textContent=text; return n; };
  async function db(type, extra={}) { const r=await chrome.runtime.sendMessage(Object.assign({type},extra)); if(!r||!r.ok)throw new Error(r&&r.error||"Local storage error"); return r.value; }
  function say(t){if(status)status.textContent=t;}
  function busyState(v){busy=v;root.getElementById("send").disabled=v;root.getElementById("cancel").disabled=!v;}
  function build(){
    if(host||!document.documentElement)return;
    host=el("div");host.style.cssText="all:initial;position:fixed;inset:0;z-index:2147483647;pointer-events:none";
    root=host.attachShadow({mode:"open"});const style=el("style");style.textContent=css;root.appendChild(style);
    panel=el("section");panel.id="p";
    panel.innerHTML='<div class="layout"><aside class="side"><div class="brand">DEEP DESKTOP AI</div><div class="muted">Browser overlay</div><button class="btn primary" id="new">+ New chat</button><div class="muted">RECENT CHATS</div><div class="list" id="list"></div><div class="muted">F9 · Show / hide</div></aside><main class="main"><div class="head" id="drag"><div><div class="title">Assistant</div><div class="muted">Inside this webpage</div></div><div><button class="btn" id="settings-open">Settings</button> <button class="btn" id="close">×</button></div></div><div id="messages"></div><div class="composer"><textarea id="input" placeholder="Message…" rows="2"></textarea><div><button class="btn primary" id="send">Send ↑</button><br><button class="btn" id="cancel">Cancel</button></div></div><div id="status">Ready</div></main></div><section id="settings"><div class="title">Settings</div><div class="muted">OpenAI-compatible Chat Completions endpoint</div><label>API base URL<input id="api-url" type="url"></label><label>Model<input id="model" type="text"></label><label>API key<input id="api-key" type="password" autocomplete="off"></label><div class="warning">API key is stored in this browser profile. It is sent to your provider only when you press Send. Browser storage is not Windows Credential Manager. Do not use a shared browser profile.</div><div class="actions"><button class="btn" id="settings-cancel">Cancel</button><button class="btn primary" id="settings-save">Save</button></div></section>';
    root.appendChild(panel);document.documentElement.appendChild(host);
    list=root.getElementById("list");messages=root.getElementById("messages");input=root.getElementById("input");status=root.getElementById("status");
    root.getElementById("new").onclick=()=>void newChat();
    root.getElementById("settings-open").onclick=openSettings;
    root.getElementById("close").onclick=hide;
    root.getElementById("send").onclick=()=>void send();
    root.getElementById("cancel").onclick=()=>controller&&controller.abort();
    root.getElementById("settings-cancel").onclick=()=>root.getElementById("settings").style.display="none";
    root.getElementById("settings-save").onclick=()=>void saveSettings();
    input.addEventListener("keydown",e=>{if(e.key==="Enter"&&e.ctrlKey){e.preventDefault();void send();}else if(e.key==="Escape"&&busy){e.preventDefault();controller.abort();}});
    root.getElementById("drag").addEventListener("pointerdown",drag);
    busyState(false);
  }
  function drag(e){if(e.target.closest("button"))return;const r=panel.getBoundingClientRect(),x=e.clientX,y=e.clientY,l=r.left,t=r.top;const move=v=>{panel.style.left=Math.max(0,l+v.clientX-x)+"px";panel.style.top=Math.max(0,t+v.clientY-y)+"px";panel.style.right="auto";};const end=()=>{window.removeEventListener("pointermove",move,true);window.removeEventListener("pointerup",end,true);};window.addEventListener("pointermove",move,true);window.addEventListener("pointerup",end,true);}
  function show(){build();active=true;panel.style.display="block";void refresh();setTimeout(()=>input.focus(),0);}
  function hide(){if(panel)panel.style.display="none";active=false;}
  function toggle(){active?hide():show();}
  function openSettings(){const v=root.getElementById("settings");v.style.display="block";root.getElementById("api-url").value=config.apiBaseUrl;root.getElementById("model").value=config.model;root.getElementById("api-key").value=config.apiKey;}
  async function saveSettings(){const url=root.getElementById("api-url").value.trim().replace(/\/+$/,""),model=root.getElementById("model").value.trim(),apiKey=root.getElementById("api-key").value.trim();try{const u=new URL(url);if(!["http:","https:"].includes(u.protocol))throw 0;}catch{say("Invalid API URL");return;}if(!model){say("Model is required");return;}config=Object.assign({},config,{apiBaseUrl:url,model,apiKey});await chrome.storage.local.set({ddaiSettings:config});root.getElementById("settings").style.display="none";say(apiKey?"Settings saved":"Add an API key in Settings");}
  async function loadSettings(){try{const v=await chrome.storage.local.get("ddaiSettings");config=Object.assign({},config,v.ddaiSettings||{});}catch{}}
  function renderList(items){list.replaceChildren();items.forEach(c=>{const b=el("button","chat"+(c.id===chatId?" active":""),c.title||"New chat");b.onclick=()=>void selectChat(c.id);list.appendChild(b);});}
  async function refreshList(){renderList(await db("db:list"));}
  async function refresh(){try{const items=await db("db:list");renderList(items);if(!chatId&&items.length)await selectChat(items[0].id);if(!items.length)await newChat();}catch(e){say("History error: "+e.message);}}
  async function newChat(){try{const c=await db("db:create");chatId=c.id;history=[];render();await refreshList();say("New chat");input.focus();}catch(e){say(e.message);}}
  async function selectChat(id){chatId=Number(id);history=await db("db:getMessages",{conversationId:chatId});history.sort((a,b)=>a.createdAt-b.createdAt);render();await refreshList();say("Ready");}
  function render(){messages.replaceChildren();history.forEach(m=>{const card=el("article","msg");card.appendChild(el("div","role",m.role==="assistant"?"ASSISTANT":"YOU"));const body=el("div","body");let code=false,lines=[];String(m.content||"").split("\n").forEach(line=>{if(line.trim().startsWith(fence)){if(code){const pre=el("pre");pre.textContent=lines.join("\n");body.appendChild(pre);lines=[];}code=!code;}else if(code)lines.push(line);else body.appendChild(document.createTextNode(line+"\n"));});if(code){const pre=el("pre");pre.textContent=lines.join("\n");body.appendChild(pre);}card.appendChild(body);messages.appendChild(card);});messages.scrollTop=messages.scrollHeight;}
  function stream(items,onDelta,signal){
    return new Promise((resolve,reject)=>{
      const port=chrome.runtime.connect({name:"ddai-ai-stream"});
      let settled=false;
      const fail=error=>{if(settled)return;settled=true;try{port.disconnect();}catch{};reject(error);};
      port.onMessage.addListener(message=>{
        if(message.type==="delta") onDelta(message.content||"");
        else if(message.type==="done"){settled=true;port.disconnect();resolve();}
        else if(message.type==="error") fail(new Error(message.error||"AI provider request failed."));
      });
      port.onDisconnect.addListener(()=>{
        if(!settled) fail(signal.aborted?new DOMException("Request cancelled","AbortError"):new Error("AI connection closed unexpectedly."));
      });
      if(signal.aborted){fail(new DOMException("Request cancelled","AbortError"));return;}
      signal.addEventListener("abort",()=>{if(!settled)fail(new DOMException("Request cancelled","AbortError"));},{once:true});
      port.postMessage({type:"start",messages:items.map(m=>({role:m.role,content:m.content}))});
    });
  }

  async function send(){const prompt=input.value.trim();if(!prompt||busy)return;if(!config.apiKey){openSettings();say("Add an API key in Settings");return;}if(!chatId)await newChat();if(!chatId)return;const id=chatId;input.value="";busyState(true);controller=new AbortController();let answer=null;try{const user=await db("db:addMessage",{conversationId:id,role:"user",content:prompt});history.push(user);const chats=await db("db:list"),current=chats.find(c=>c.id===id);if(!current||current.title==="New chat")await db("db:updateTitle",{conversationId:id,title:prompt.slice(0,42)});const ctx=history.slice(-24);answer={role:"assistant",content:"",createdAt:Date.now()};history.push(answer);render();say("Thinking…");await stream(ctx,d=>{answer.content+=d;render();},controller.signal);if(!answer.content)answer.content="(Empty response)";Object.assign(answer,await db("db:addMessage",{conversationId:id,role:"assistant",content:answer.content}));say("Ready");await refreshList();render();}catch(e){if(e.name==="AbortError"){say("Cancelled");if(answer&&answer.content)await db("db:addMessage",{conversationId:id,role:"assistant",content:answer.content+"\n\nRequest cancelled."});else if(answer)history.pop();}else{say("Request failed");if(answer&&!answer.content)history.pop();history.push({role:"assistant",content:"Error: "+e.message,createdAt:Date.now()});}render();await refreshList();}finally{controller=null;busyState(false);}}
  chrome.runtime.onMessage.addListener(m=>{if(m&&m.type==="DDAI_TOGGLE")toggle();});
  window.addEventListener("keydown",e=>{if(e.key==="F9"&&!e.altKey&&!e.ctrlKey&&!e.metaKey){e.preventDefault();e.stopPropagation();toggle();}},true);
  void loadSettings();build();void refresh();
})();
