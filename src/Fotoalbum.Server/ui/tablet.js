"use strict";

function tabletSection() {
  return `<div class="sec"><h2>Tablet s Androidem</h2>
    <p>Jen v domácí síti. Nové spárování nahradí předchozí tablet.</p>
    <div class="row"><button id="pairTablet" class="b small solid">Připojit tablet</button>
    <button id="stopTablet" class="b small">Vypnout přístup z tabletu</button></div>
    <div id="tabletCode" role="status"></div></div>`;
}

function wireTablet() {
  const box = $("tabletCode");
  $("pairTablet").onclick = async () => {
    try {
      const r = await api("POST", "/api/tablet/pair", {});
      box.innerHTML = `<p>Ve Fotokronice na tabletu načtěte tento kód. Platí 5 minut. PC ${esc(r.address)}</p>
        <img alt="Jednorázový párovací kód" width="300" src="data:image/png;base64,${r.qr}">`;
      box.scrollIntoView({ block:"nearest" });
      const image = box.querySelector("img");
      setTimeout(() => image.remove(), 300000);
    } catch (e) { fail(e); }
  };
  $("stopTablet").onclick = async () => {
    try { await api("POST", "/api/tablet/stop", {}); box.textContent = "Přístup vypnut. Pro další připojení načtěte nový kód."; }
    catch (e) { fail(e); }
  };
}

const tabletSpeech = !!window.Fotokronika?.available();
const googleSpeech = tabletSpeech && !!Fotokronika.google?.();
const speechLabel = googleSpeech ? "Google" : "Služba Androidu";
const useTabletSpeech = () => tabletSpeech && (!S.ai?.hasKey || localStorage.getItem("speech") !== "pc");

function tabletSettings() {
  if (R.on || R.pending) return;
  const native = useTabletSpeech();
  modal(`<h3>Kde přepisovat hlas?</h3>
    <p>${!tabletSpeech ? "V tabletu není dostupná služba řeči."
      : speechLabel + " může zpracovat hlas přes internet. Po pauze se diktování samo ukončí."}</p>
    <div class="col">
    ${tabletSpeech ? '<button class="b" data-a="android">'+(native ? "✓ " : "")+speechLabel+'</button>' : ""}
    ${S.ai?.hasKey ? '<button class="b" data-a="pc">'+(!native ? "✓ " : "")+'Přes počítač a AI</button>' : "<p>Pro přepis přes PC nastavte klíč AI na počítači.</p>"}
    <button class="b" data-a="back">Zpět</button></div>`, action => {
      if (action === "back") return;
      localStorage.setItem("speech", action);
      updateView(); renderButtons();
      toast(action === "pc" ? "Přepis přes počítač" : "Hlas přepisuje " + speechLabel);
    });
}

const tabletCalls = new Map();
let tabletId = 0;
function tabletRequest(method, path, body, signal) {
  return new Promise((resolve,reject) => {
    const id = ++tabletId;
    const abort = () => { tabletCalls.delete(id); reject(new DOMException("Zrušeno", "AbortError")); };
    if (signal?.aborted) return abort();
    signal?.addEventListener("abort",abort,{once:true});
    tabletCalls.set(id, (text,error) => {
      signal?.removeEventListener("abort",abort);
      if (error) return reject(new Error(error));
      try { resolve(text ? JSON.parse(text) : null); } catch (e) { reject(e); }
    });
    Fotokronika.request(id,path,method,body ? JSON.stringify(body) : null);
  });
}
function tabletAnswer(id,text,error) {
  tabletCalls.get(id)?.(text,error);
  tabletCalls.delete(id);
}

function tabletStart(receive,p) {
  if (!googleSpeech && !Fotokronika.offline() && localStorage.getItem("speech") !== "android") {
    tabletSettings();
    return false;
  }
  R.mode = !receive && S.ai?.hasKey && p.source === "ai" && !isDirty() && S.saved.trim() ? "fix" : "append";
  R.receive = receive; R.target = p;
  R.on = true; R.started = performance.now();
  R.queue = new Promise(done => { R.native = done; });
  R.timer = setInterval(() => {
    if (performance.now()-R.started > 90000) { Fotokronika.stop(); clearInterval(R.timer); }
    if (!receive) { renderCaption(false); renderButtons(); }
  },500);
  if (!receive) renderAll(false);
  Fotokronika.start();
  return true;
}
function tabletSpoken(text,error) {
  if (!R.native) return;
  const done = R.native, receive = R.receive;
  R.native = R.receive = null; R.on = false;
  clearInterval(R.timer);
  try {
    if (error) toast(error,null,6500);
    if (receive) {
      if (text) {
        receive.value = [receive.value,text].filter(Boolean).join(" ");
        receive.update(receive.value);
      }
      receive.finish(receive.value);
    } else {
      if (text && R.target === S.cur) appendDictation(text,R.mode);
      renderAll(false);
    }
  } finally { done(); }
}

function tabletBack() {
  if ($("reader")?.classList.contains("expanded")) return $("exitScreen").click();
  if (R.on) return recStop();
  if (B.intro) return $("introBack")?.click();
  if ($("modalHost").innerHTML) {
    $("modalHost").querySelector('[data-a="back"],[data-a="cancel"],[data-a="stay"],[data-a="keep"]')?.click();
    return;
  }
  document.dispatchEvent(new KeyboardEvent("keydown",{key:"Escape",bubbles:true}));
}

function tabletKeys() {
  const click = id => () => $(id)?.click();
  const keys = Array(6).fill(null);
  if (R.on) { keys[1]=["Stop",recStop]; return keys; }
  const opts = [...$("modalHost").querySelectorAll("[data-a]")];
  if (opts.length) {
    opts.slice(0,6).forEach((b,i) => { keys[dlgSlots(opts.length)[i]]=[b.dataset.k || b.textContent.trim().slice(0,12),()=>b.click()]; });
    return keys;
  }
  if ($("modalHost").innerHTML || B.intro || $("work").hidden) return keys;
  if (picking()) {
    ["Vlevo","Nahoru","Vpravo","Zpět","Dolů","Otevřít"].forEach((t,i) => { keys[i]=[t,()=>command(Object.keys(COMMANDS)[i])]; });
  } else {
    const read = S.view !== "work";
    const ids = read ? ["readerPrev","autoPlay","readerNext","readerBack","fullScreen","tvButton"]
      : ["prev","mic","next","undo","ai","ok"];
    const titles = read ? ["Zpět",B.autoplay?"Stop":"Přehrát","Další","Alba","Celá",tv.active?"TV stop":"TV"]
      : ["Zpět","Diktovat","Další","Vrátit","Opravit",noCaption()?"Přeskočit":"Schválit"];
    ids.forEach((id,i) => { if ($(id) && !$(id).disabled && !$(id).closest("[hidden]")) keys[i]=[titles[i],click(id)]; });
  }
  return keys;
}
function tabletKey(i) { tabletKeys()[i]?.[1](); }
if (window.Fotokronika) {
  setInterval(() => Fotokronika.labels(tabletKeys().map(k => k?.[0].replaceAll("|"," ") || "").join("|")),350);
}
