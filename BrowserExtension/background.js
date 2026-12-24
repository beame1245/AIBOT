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
chrome.runtime.onMessage.addListener((message,sender,sendResponse) => {
  const work = {
    "db:list":()=>listChats(),
    "db:create":()=>createChat(),
    "db:getMessages":()=>getMessages(message.conversationId),
    "db:addMessage":()=>addMessage(message.conversationId,message.role,message.content),
    "db:updateTitle":()=>updateTitle(message.conversationId,message.title),
    "db:clear":()=>removeMessages(message.conversationId),
    "db:delete":()=>deleteChat(message.conversationId)
  }[message?.type];
  if(!work) return false;
  work().then(value=>sendResponse({ok:true,value}),error=>sendResponse({ok:false,error:error?.message||"Database error"}));
  return true;
});
