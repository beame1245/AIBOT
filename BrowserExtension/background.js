const DB_NAME = "DeepDesktopAIExtension";
const DB_VERSION = 1;

function openDb() {
  return new Promise((resolve, reject) => {
    const request = indexedDB.open(DB_NAME, DB_VERSION);
    request.onupgradeneeded = () => {
      const db = request.result;
      if (!db.objectStoreNames.contains("conversations")) {
        const store = db.createObjectStore("conversations", { keyPath: "id", autoIncrement: true });
        store.createIndex("updatedAt", "updatedAt");
      }
      if (!db.objectStoreNames.contains("messages")) {
        const store = db.createObjectStore("messages", { keyPath: "id", autoIncrement: true });
        store.createIndex("conversationId", "conversationId");
      }
    };
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
  });
}
function valueOf(request) {
  return new Promise((resolve, reject) => {
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
  });
}
async function listChats() {
  const db = await openDb();
  try {
    const tx = db.transaction("conversations", "readonly");
    return (await valueOf(tx.objectStore("conversations").getAll())).sort((a,b) => b.updatedAt-a.updatedAt);
  } finally { db.close(); }
}
async function createChat() {
  const db = await openDb(), now = Date.now();
  try {
    return await new Promise((resolve,reject) => {
      const tx = db.transaction("conversations","readwrite");
      const req = tx.objectStore("conversations").add({title:"New chat",createdAt:now,updatedAt:now});
      req.onsuccess = () => resolve({id:req.result,title:"New chat",createdAt:now,updatedAt:now});
      req.onerror = () => reject(req.error);
    });
  } finally { db.close(); }
}
async function getMessages(id) {
  const db = await openDb();
  try {
    const tx = db.transaction("messages","readonly");
    return await valueOf(tx.objectStore("messages").index("conversationId").getAll(IDBKeyRange.only(Number(id))));
  } finally { db.close(); }
}
async function addMessage(id,role,content) {
  const db = await openDb(), now = Date.now();
  try {
    return await new Promise((resolve,reject) => {
      const tx = db.transaction(["messages","conversations"],"readwrite");
      const add = tx.objectStore("messages").add({conversationId:Number(id),role,content,createdAt:now});
      const chats = tx.objectStore("conversations"), get = chats.get(Number(id));
      let messageId;
      add.onsuccess = () => { messageId = add.result; };
      get.onsuccess = () => { if(get.result){get.result.updatedAt=now;chats.put(get.result);} };
      tx.oncomplete = () => resolve({id:messageId,conversationId:Number(id),role,content,createdAt:now});
      tx.onerror = () => reject(tx.error);
    });
  } finally { db.close(); }
}
async function updateTitle(id,title) {
  const db = await openDb();
  try {
    const tx = db.transaction("conversations","readwrite"), store=tx.objectStore("conversations"), req=store.get(Number(id));
    req.onsuccess = () => { if(req.result){req.result.title=String(title).slice(0,80);req.result.updatedAt=Date.now();store.put(req.result);} };
    await new Promise((resolve,reject)=>{tx.oncomplete=resolve;tx.onerror=()=>reject(tx.error);});
  } finally { db.close(); }
}
async function removeMessages(id) {
  const db = await openDb();
  try {
    const tx = db.transaction("messages","readwrite");
    const req = tx.objectStore("messages").index("conversationId").openKeyCursor(IDBKeyRange.only(Number(id)));
    req.onsuccess = () => { const cursor=req.result; if(cursor){cursor.delete();cursor.continue();} };
    await new Promise((resolve,reject)=>{tx.oncomplete=resolve;tx.onerror=()=>reject(tx.error);});
  } finally { db.close(); }
}
async function deleteChat(id) {
  await removeMessages(id);
  const db=await openDb();
  try {
    const tx=db.transaction("conversations","readwrite");tx.objectStore("conversations").delete(Number(id));
    await new Promise((resolve,reject)=>{tx.oncomplete=resolve;tx.onerror=()=>reject(tx.error);});
  } finally { db.close(); }
}
async function toggleActiveTab() {
  const tabs=await chrome.tabs.query({active:true,lastFocusedWindow:true}), tab=tabs[0];
  if(!tab?.id || !/^https?:/.test(tab.url||"")) return;
  try { await chrome.tabs.sendMessage(tab.id,{type:"DDAI_TOGGLE"}); } catch {}
}
chrome.action.onClicked.addListener(() => void toggleActiveTab());

async function localOllamaStatus() {
  let response;
  try {
    response = await fetch("http://127.0.0.1:11434/api/tags", { method: "GET", cache: "no-store" });
  } catch (error) {
    throw new Error("Cannot reach Ollama at 127.0.0.1:11434. Start Ollama and allow this extension origin using LOCAL-AI.md. " + (error?.message || ""));
  }
  if (!response.ok) throw new Error("Ollama returned HTTP " + response.status + ".");
  const data = await response.json();
  return (data.models || []).map(model => model.name).filter(Boolean);
}

chrome.runtime.onMessage.addListener((message,sender,sendResponse) => {
  const work = {
    "db:list":()=>listChats(),
    "db:create":()=>createChat(),
    "db:getMessages":()=>getMessages(message.conversationId),
    "db:addMessage":()=>addMessage(message.conversationId,message.role,message.content),
    "db:updateTitle":()=>updateTitle(message.conversationId,message.title),
    "db:clear":()=>removeMessages(message.conversationId),
    "db:delete":()=>deleteChat(message.conversationId),
    "ollama:status":()=>localOllamaStatus()
  }[message?.type];
  if(!work) return false;
  work().then(value=>sendResponse({ok:true,value}),error=>sendResponse({ok:false,error:error?.message||"Database error"}));
  return true;
});

async function streamWithProvider(port, messages, controller) {
  try {
    const stored = await chrome.storage.local.get("ddaiSettings");
    const settings = Object.assign({
      provider: "ollama",
      apiBaseUrl: "http://127.0.0.1:11434/v1",
      model: "qwen3.5:4b",
      apiKey: ""
    }, stored.ddaiSettings || {});
    const isLocal = settings.provider !== "openai";
    let base = isLocal ? "http://127.0.0.1:11434/v1" : String(settings.apiBaseUrl || "");
    while (base.endsWith("/")) base = base.slice(0, -1);
    if (!isLocal && !settings.apiKey) throw new Error("No API key configured. Choose Local AI mode or enter a provider key in Settings.");
    const endpoint = base + "/chat/completions";
    const requestBody = {
      model: settings.model || (isLocal ? "qwen3.5:4b" : "gpt-4o-mini"),
      stream: true,
      messages: [{ role: "system", content: "You are a helpful assistant. Answer in the language used by the user. Be clear, accurate, and concise. Use Markdown when helpful." }, ...messages]
    };
    // Qwen3.5 can spend many tokens in its separate thinking channel.
    // Disable that channel in local Ollama mode so the overlay receives user-facing content.
    if (isLocal) requestBody.reasoning_effort = "none";

    const response = await fetch(endpoint, {
      method: "POST",
      signal: controller.signal,
      headers: {
        "Content-Type": "application/json",
        "Authorization": "Bearer " + (isLocal ? "ollama" : settings.apiKey),
        "Accept": "text/event-stream"
      },
      body: JSON.stringify(requestBody)
    });
    if (!response.ok) {
      const detail = (await response.text()).slice(0, 1200);
      if (isLocal && response.status === 404) {
        throw new Error("Model not found. Run ollama pull " + settings.model + " in PowerShell, then retry.");
      }
      throw new Error((isLocal ? "Local Ollama" : "AI provider") + " returned HTTP " + response.status + ". " + detail);
    }
    if (!response.body) throw new Error("Streaming response body is unavailable.");
    const reader = response.body.getReader();
    const decoder = new TextDecoder();
    let buffer = "";
    while (true) {
      const part = await reader.read();
      if (part.done) break;
      buffer += decoder.decode(part.value, { stream: true });
      const lines = buffer.split(/\r?\n/);
      buffer = lines.pop() || "";
      for (const line of lines) {
        if (!line.startsWith("data:")) continue;
        const data = line.slice(5).trim();
        if (!data || data === "[DONE]") continue;
        try {
          const delta = JSON.parse(data).choices?.[0]?.delta?.content;
          if (typeof delta === "string" && delta) port.postMessage({ type: "delta", content: delta });
        } catch {}
      }
    }
    if (buffer.startsWith("data:")) {
      const data = buffer.slice(5).trim();
      if (data && data !== "[DONE]") {
        try {
          const delta = JSON.parse(data).choices?.[0]?.delta?.content;
          if (typeof delta === "string" && delta) port.postMessage({ type: "delta", content: delta });
        } catch {}
      }
    }
    port.postMessage({ type: "done" });
  } catch (error) {
    if (error?.name !== "AbortError") {
      try { port.postMessage({ type: "error", error: error?.message || "Unknown provider error." }); } catch {}
    }
  }
}
chrome.runtime.onConnect.addListener(port => {
  if (port.name !== "ddai-ai-stream") return;
  const controller = new AbortController();
  let started = false;
  port.onMessage.addListener(message => {
    // Heartbeat messages reset Chrome MV3's service-worker idle timer.
    if (message?.type === "ping") {
      try { port.postMessage({ type: "pong", at: message.at }); } catch {}
      return;
    }
    if (started || message?.type !== "start") return;
    started = true;
    void streamWithProvider(port, message.messages || [], controller);
  });
  port.onDisconnect.addListener(() => controller.abort());
});
