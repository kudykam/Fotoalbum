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
    if (performance.now()-R.started >= REC_MAX_MS) { Fotokronika.stop(); clearInterval(R.timer); }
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

/* Stream Deck na tabletu: stejný stav (deckState), stejné příkazy (command) a stejný vzhled tlačítek jako na PC (deckview.js).
   Každé tlačítko se vykreslí jako bitmapa 80×80 a pošle se do Androidu jen při změně. */
const deckActions = () => Object.keys(COMMANDS);
const deckSent = Array(6).fill("");
function tabletDeckDraw() {
  let st; try { st = JSON.parse(deckState()); } catch { return; }
  deckActions().forEach((action,i) => {
    const svg = deckKey(deckLook(action,st));
    if (svg === deckSent[i]) return;
    deckSent[i] = svg;
    const img = new Image();
    img.onload = () => {
      if (deckSent[i] !== svg) return;
      const c = document.createElement("canvas"); c.width = c.height = 80;
      const g = c.getContext("2d"); g.drawImage(img,0,0,80,80);
      const px = g.getImageData(0,0,80,80).data;
      let bin = ""; for (let k = 0; k < px.length; k++) bin += String.fromCharCode(px[k]);
      Fotokronika.image(i,btoa(bin));
    };
    img.src = "data:image/svg+xml;charset=utf-8," + encodeURIComponent(svg);
  });
}
function tabletKey(i) { command(deckActions()[i]); }
if (window.Fotokronika && Fotokronika.image) setInterval(tabletDeckDraw,350);

/* Přiblížení jen samotné fotky: dva prsty = zoom, jeden prst po přiblížení = posun, dvojité klepnutí = původní velikost.
   Celá stránka se nezvětšuje (viewport + touch-action). */
(function photoZoom() {
  if (typeof $ !== "function" || typeof document === "undefined") return;
  const st = $("stage"); if (!st) return;
  const pts = new Map(); let base = null, tapAt = 0, tapX = 0, tapY = 0, tapT = 0, moved = false, multi = false;
  const centre = () => { const r = st.getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2 }; };
  const list = () => [...pts.values()];
  function rebase() {
    const a = list(); if (!a.length) { base = null; return; }
    const mx = a.reduce((s, p) => s + p.x, 0) / a.length, my = a.reduce((s, p) => s + p.y, 0) / a.length;
    const d = a.length > 1 ? Math.hypot(a[0].x - a[1].x, a[0].y - a[1].y) : 0;
    const c = centre();
    base = { d, mx, my, s: Z.s, x: Z.x, y: Z.y, px: (mx - c.x - Z.x) / Z.s, py: (my - c.y - Z.y) / Z.s };
  }
  function limit() {
    if (Z.s <= 1.02) { Z.s = 1; Z.x = Z.y = 0; return; }
    Z.s = Math.min(Z.s, 6);
    const mx = st.clientWidth * (Z.s - 1) / 2, my = st.clientHeight * (Z.s - 1) / 2;
    Z.x = Math.max(-mx, Math.min(mx, Z.x)); Z.y = Math.max(-my, Math.min(my, Z.y));
  }
  function draw() { st.classList.toggle("zoomed", Z.s > 1); fitImage(); }
  st.addEventListener("pointerdown", e => {
    if (e.pointerType === "mouse" || e.target.closest("button") || !S.cur) return;
    pts.set(e.pointerId, { x: e.clientX, y: e.clientY });
    if (pts.size === 1) { moved = false; multi = false; tapX = e.clientX; tapY = e.clientY; tapT = Date.now(); }
    else { moved = true; multi = true; }
    st.classList.add("zooming"); rebase();
  });
  st.addEventListener("pointermove", e => {
    const p = pts.get(e.pointerId); if (!p || !base) return;
    p.x = e.clientX; p.y = e.clientY;
    if (Math.hypot(p.x - tapX, p.y - tapY) > 12) moved = true;
    const a = list(), c = centre();
    const mx = a.reduce((s, q) => s + q.x, 0) / a.length, my = a.reduce((s, q) => s + q.y, 0) / a.length;
    if (a.length > 1 && base.d > 10) {
      Z.s = Math.max(1, base.s * Math.hypot(a[0].x - a[1].x, a[0].y - a[1].y) / base.d);
      Z.x = mx - c.x - Z.s * base.px; Z.y = my - c.y - Z.s * base.py;
    } else if (Z.s > 1) { Z.x = base.x + mx - base.mx; Z.y = base.y + my - base.my; }
    else return;
    limit(); draw();
  });
  function up(e) {
    if (!pts.delete(e.pointerId)) return;
    if (e.type === "pointerup" && !pts.size && !moved) { // klepnutí; druhé v krátké době = zpět na původní velikost
      const now = Date.now();
      if (now - tapAt < 350 && Z.s > 1) { Z.s = 1; Z.x = Z.y = 0; st.classList.remove("zooming"); draw(); tapAt = 0; return; }
      tapAt = now;
    }
    if (!pts.size) st.classList.remove("zooming");
    const dx = e.clientX - tapX, dy = e.clientY - tapY;
    const swipe = e.type === "pointerup" && !pts.size && !multi && Z.s <= 1.02 && Date.now() - tapT < 900
      && Math.abs(dx) > 70 && Math.abs(dx) > 1.5 * Math.abs(dy);
    limit(); draw(); rebase();
    if (swipe) { if (dx < 0) forward(); else step(-1); } // doleva = stejně jako tlačítko Další (fotku bez popisku označí „bez popisku“), doprava = předchozí
  }
  st.addEventListener("pointerup", up); st.addEventListener("pointercancel", up);

  /* Myš (Windows, specifikace 2.20): kolečko přibližuje k místu kurzoru, tažení posouvá, dvojklik / Ctrl+0 vrátí původní velikost. */
  let wheelT = 0, drag = null;
  const reset = () => { Z.s = 1; Z.x = Z.y = 0; draw(); };
  st.addEventListener("wheel", e => {
    if (!S.cur || e.target.closest("button")) return;
    e.preventDefault();
    const c = centre(), ns = Math.max(1, Math.min(6, Z.s * (e.deltaY < 0 ? 1.2 : 1 / 1.2)));
    const px = (e.clientX - c.x - Z.x) / Z.s, py = (e.clientY - c.y - Z.y) / Z.s;
    Z.s = ns; Z.x = e.clientX - c.x - ns * px; Z.y = e.clientY - c.y - ns * py;
    st.classList.add("zooming"); clearTimeout(wheelT); wheelT = setTimeout(() => st.classList.remove("zooming"), 150);
    limit(); draw();
  }, { passive: false });
  st.addEventListener("pointerdown", e => {
    if (e.pointerType !== "mouse" || e.button !== 0 || Z.s <= 1 || e.target.closest("button")) return;
    drag = { id: e.pointerId, mx: e.clientX, my: e.clientY, x: Z.x, y: Z.y };
    st.setPointerCapture(e.pointerId); st.classList.add("zooming", "dragging"); e.preventDefault();
  });
  st.addEventListener("pointermove", e => {
    if (!drag || e.pointerId !== drag.id) return;
    Z.x = drag.x + e.clientX - drag.mx; Z.y = drag.y + e.clientY - drag.my; limit(); draw();
  });
  const dragEnd = e => { if (drag && e.pointerId === drag.id) { drag = null; st.classList.remove("zooming", "dragging"); } };
  st.addEventListener("pointerup", dragEnd); st.addEventListener("pointercancel", dragEnd);
  st.addEventListener("dblclick", e => { if (e.target.closest("button") || Z.s <= 1) return; reset(); });
  document.addEventListener("keydown", e => {
    if (e.ctrlKey && (e.key === "0" || e.code === "Numpad0") && Z.s > 1 && !$("modalHost").innerHTML) { e.preventDefault(); reset(); }
  });
})();

/* Čtení na tabletu: tah prstem vlevo / vpravo listuje fotkami, dva prsty přibližují, jeden prst po přiblížení posouvá,
   dvojité klepnutí vrátí původní velikost. Platí pro fotku ve čtení (kniha i celá plocha). */
(function readerGestures() {
  if (typeof document === "undefined") return; // readerStep je z reading.js (načítá se později), volá se až při tahu
  const pts = new Map(); let el = null, G = { s: 1, x: 0, y: 0 }, base = null, t0 = 0, x0 = 0, y0 = 0, multi = false, tapAt = 0;
  const target = e => e.target.closest?.(".reader-photo-fit, .reader-image");
  const centre = () => { const r = el.parentElement.getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2 }; };
  const list = () => [...pts.values()];
  const draw = () => { el.style.transform = G.s > 1 ? `translate(${G.x}px,${G.y}px) scale(${G.s})` : ""; };
  function limit() {
    if (G.s <= 1.02) { G.s = 1; G.x = G.y = 0; return; }
    G.s = Math.min(G.s, 6);
    const r = el.parentElement.getBoundingClientRect(), mx = r.width * (G.s - 1) / 2, my = r.height * (G.s - 1) / 2;
    G.x = Math.max(-mx, Math.min(mx, G.x)); G.y = Math.max(-my, Math.min(my, G.y));
  }
  function rebase() {
    const a = list(); if (!a.length) { base = null; return; }
    const mx = a.reduce((s, p) => s + p.x, 0) / a.length, my = a.reduce((s, p) => s + p.y, 0) / a.length, c = centre();
    base = { d: a.length > 1 ? Math.hypot(a[0].x - a[1].x, a[0].y - a[1].y) : 0, mx, my, s: G.s, x: G.x, y: G.y, px: (mx - c.x - G.x) / G.s, py: (my - c.y - G.y) / G.s };
  }
  document.addEventListener("pointerdown", e => {
    if (e.pointerType === "mouse" || e.target.closest("button, select, label, input")) return;
    const t = target(e); if (!t) return;
    if (t !== el) { el = t; G = { s: 1, x: 0, y: 0 }; pts.clear(); } // po listování je fotka nový prvek
    pts.set(e.pointerId, { x: e.clientX, y: e.clientY });
    if (pts.size === 1) { multi = false; x0 = e.clientX; y0 = e.clientY; t0 = Date.now(); } else multi = true;
    rebase();
  });
  document.addEventListener("pointermove", e => {
    const p = pts.get(e.pointerId); if (!p || !base || !el?.isConnected) return;
    p.x = e.clientX; p.y = e.clientY;
    const a = list(), c = centre(), mx = a.reduce((s, q) => s + q.x, 0) / a.length, my = a.reduce((s, q) => s + q.y, 0) / a.length;
    if (a.length > 1 && base.d > 10) {
      G.s = Math.max(1, base.s * Math.hypot(a[0].x - a[1].x, a[0].y - a[1].y) / base.d);
      G.x = mx - c.x - G.s * base.px; G.y = my - c.y - G.s * base.py;
    } else if (G.s > 1) { G.x = base.x + mx - base.mx; G.y = base.y + my - base.my; }
    else return;
    limit(); draw();
  });
  function up(e) {
    if (!pts.delete(e.pointerId)) return;
    if (!el?.isConnected) { pts.clear(); return; }
    const dx = e.clientX - x0, dy = e.clientY - y0;
    if (e.type === "pointerup" && !pts.size && !multi) {
      if (G.s <= 1.02 && Date.now() - t0 < 900 && Math.abs(dx) > 70 && Math.abs(dx) > 1.5 * Math.abs(dy)) { readerStep(dx < 0 ? 1 : -1); return; }
      if (Math.hypot(dx, dy) < 12) {
        const now = Date.now();
        if (now - tapAt < 350 && G.s > 1) { G.s = 1; G.x = G.y = 0; draw(); tapAt = 0; return; }
        tapAt = now;
      }
    }
    limit(); draw(); rebase();
  }
  document.addEventListener("pointerup", up); document.addEventListener("pointercancel", up);
})();
