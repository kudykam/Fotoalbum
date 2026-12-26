"use strict";

// Průvodce programem (specifikace 2.18): při prvním spuštění a kdykoli tlačítkem „Jak na to“.
// Velká karta s krátkým textem, zbytek obrazovky ztmavne a popisovaný prvek je vysvícený.
// Na fotkách ani v nastavení nic nemění; jediná skutečná akce je otevření složky při zkoušení.

const TOUR_KEY = "fotokronika-pruvodce";
const T = { on: false, i: 0, auto: false, busy: false, pressed: null, timer: 0, el: null };
const TOUR_PARTS = ["Úvod", "Výběr fotek", "Popisování", "Stream Deck", "Prohlížení"];

const tourWork = () => $("workView").textContent.trim();
const tourRead = () => $("readingView").textContent.trim();
/** Je otevřená fotka v Pracovně (ne výběr roků, ne načítání). */
const tourPhotoOpen = () => S.view === "work" && !picking() && !!S.cur && !$("workspace").hidden && $("loading").hidden;

/* ---------- Stream Deck v průvodci ---------- */
// Ikony tlačítek (stejné tvary jako na skutečném Stream Decku a v programu).
const TOUR_ICON = {
  prev: '<path d="M15 5l-7 7 7 7"/>', next: '<path d="M9 5l7 7-7 7"/>', up: '<path d="M5 15l7-7 7 7"/>', down: '<path d="M5 9l7 7 7-7"/>',
  mic: '<rect x="9" y="3" width="6" height="11" rx="3"/><path d="M5 11a7 7 0 0014 0M12 18v3"/>',
  undo: '<path d="M9 14L4 9l5-5"/><path d="M4 9h11a5 5 0 010 10h-3"/>', skip: '<circle cx="12" cy="12" r="9"/><path d="M8 12h8"/>',
  ok: '<path d="M5 12l5 5 9-10"/>', pen: '<path d="M4 20h4L19 9l-4-4L4 16z"/>', redo: '<path d="M20 12a8 8 0 11-2.3-5.7M20 4v5h-5"/>',
  keep: '<circle cx="12" cy="12" r="9"/><path d="M8 12l3 3 5-6"/>',
  pin: '<path d="M12 21c-5-5-7-8-7-11a7 7 0 0114 0c0 3-2 6-7 11z"/><circle cx="12" cy="10" r="2.5"/>',
  back: '<path d="M19 8H5M9 4L5 8l4 4M19 8v10"/>',
};
const UNUSED = ["off", "", "", "V tomto okně se toto tlačítko nepoužívá."];
const FREE = ["blank", "", "", "Toto tlačítko je zatím volné a nic nedělá."];
/** Rozložení šesti tlačítek (pořadí: horní řada zleva, dolní řada zleva): [vzhled, ikona, nápis, co dělá]. */
const TOUR_DECKS = {
  work: [
    ["plain", "prev", "Předchozí", "Ukáže předchozí fotku."],
    ["mic", "mic", "Diktovat", "Začne nahrávat – tlačítko zčervená a ukazuje čas. Mluvte. Dalším stiskem nahrávání zastavíte a text se objeví v poli. Když už fotka popisek má, program se zeptá: přepsat, upravit, nebo ponechat."],
    ["plain", "next", "Další", "Uloží popisek a ukáže další fotku. Když fotka nemá žádný popisek, je tlačítko modré „Další bez popisku“ – fotka se označí, že popisek nepotřebuje."],
    ["blue2", "back", "Výběr složek", "Vrátí vás k výběru roků a složek. Rozepsaný popisek se uloží."],
    ["ok", "pin", "Určit polohu", "U prázdné fotky: zjistí, kde byla vyfocena, a zapíše to do názvu fotky – hodí se, když nechcete psát žádný text. Jakmile fotka text má, poloha se zjistí sama a tlačítko se změní na zelenou Korekturu – ta opraví chyby v textu."],
    FREE,
  ],
  pick: [
    ["plain", "prev", "Vlevo", "Posune rámeček na dlaždici vlevo."],
    ["plain", "up", "Nahoru", "Posune rámeček na dlaždici nahoru."],
    ["plain", "next", "Vpravo", "Posune rámeček na dlaždici vpravo."],
    ["plain", "undo", "Zpět", "Vrátí o krok zpět – z alb na roky. Na seznamu roků přepíná mezi stránkami Popisovat fotky a Prohlížet alba."],
    ["plain", "down", "Dolů", "Posune rámeček na dlaždici dolů."],
    ["mic", "ok", "Otevřít", "Otevře dlaždici, která je orámovaná."],
  ],
  dialog: [
    ["amber", "redo", "Přepsat", "Vybrali byste „Přepsat“ – popisek se nadiktuje znovu od začátku."],
    ["blue2", "pen", "Upravit", "Vybrali byste „Upravit“ – nadiktujete jen, co změnit nebo doplnit."],
    ["grey", "keep", "Ponechat", "Vybrali byste „Ponechat“ – nic se nezmění."],
    UNUSED, UNUSED, UNUSED,
  ],
};
/** Co v tu chvíli ukazuje skutečný Stream Deck (stejné rozložení jako obrázek v průvodci). */
const TOUR_DECK_STATE = {
  work: { open: true, view: "work", prev: true, next: true, undo: false, skip: true, ok: false, okLast: false, nocap: false, ai: null, busy: false, locate: true, locating: false, folders: true, mic: "ready" },
  pick: { open: true, view: "pick", left: true, up: true, right: true, down: true, back: true, tab: "", tabKey: "", page: "workView" },
  dialog: { open: true, view: "dialog", opts: [{ t: "Přepsat", k: "", i: "redo", c: "amber" }, { t: "Upravit", k: "solid", i: "pen", c: "blue" }, { t: "Ponechat", k: "", i: "keep", c: "grey" }] },
};
/** Ostatní kroky: horní řada Stream Decku ovládá průvodce (◀ Zpět · Konec · Další ▶). */
const TOUR_NAV = { open: true, view: "dialog", opts: [{ t: "Zpět", k: "", i: "back", c: "grey" }, { t: "Konec", k: "", i: "close", c: "grey" }, { t: "Další", k: "solid", i: "next", c: "green" }] };
const TOUR_SLOT = { prev: 0, mic: 1, next: 2, undo: 3, skip: 4, ok: 5 };

function tourDeckHtml(kind) {
  return '<div class="sd" role="group" aria-label="Stream Deck – klepněte na tlačítko">' + TOUR_DECKS[kind].map(([look, icon, label], i) =>
    '<button type="button" class="sd-k sd-' + look + (T.pressed === i ? ' hit' : '') + '" data-slot="' + i + '"' + (label ? '' : ' aria-label="volné tlačítko"') + '>' +
    (icon ? '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round">' + TOUR_ICON[icon] + '</svg>' : '') +
    '<span>' + esc(label) + '</span></button>').join("") + '</div>' +
    '<p class="tour-say" aria-live="polite">' + (T.pressed === null ? '👉 Zmáčkněte tlačítko na Stream Decku, nebo klepněte na obrázek.' :
      '<b>' + esc(TOUR_DECKS[kind][T.pressed][2] || "Volné tlačítko") + ':</b> ' + esc(TOUR_DECKS[kind][T.pressed][3])) + '</p>';
}

/* ---------- kroky ---------- */
const TOUR_STEPS = [
  { part: 0, first: true, title: "Dobrý den!",
    text: () => "Ukážu vám, jak s programem pracovat. Nic se při tom nepokazí – je to jen prohlídka.<br><br>Stačí číst a klepat na velké zelené tlačítko <b>Další</b>." },
  { part: 0, target: "#viewTabs", title: "Dvě hlavní stránky",
    text: () => `<b>${esc(tourWork())}</b> – tady k fotkám píšete nebo diktujete popisky.<br><b>${esc(tourRead())}</b> – tady si hotové fotky prohlížíte jako v albu.` },
  { part: 0, target: "#tourBtn", title: "Když si nevíte rady",
    text: () => "Tímto tlačítkem si průvodce kdykoli pustíte znovu." },
  { part: 0, target: "#closeBtn", title: "Konec práce",
    text: () => "Tady program zavřete. Popisky se ukládají samy, nic nemusíte ukládat." },

  { part: 1, target: "#resumeFolder", when: () => picking() && S.view === "work", title: "Pokračovat, kde jste skončili",
    text: () => "Tohle zelené tlačítko vás vrátí přesně k fotce, u které jste minule přestali." },
  { part: 1, target: tourBadgeCard, demo: true, when: () => picking() && S.view === "work" && Y.year === null, title: "Fotky podle roků",
    text: () => "Každá dlaždice je jeden rok.<br>Vlevo nahoře je, <b>kolik procent</b> už je hotovo.<br><b>Palma</b> vpravo nahoře znamená dovolenou." +
      (tourDemoShown ? "<br><small>(Na této dlaždici jsou značky jen na ukázku – u vašich roků se objeví, až bude co ukázat.)</small>" : "") },
  { part: 1, target: "#years", try: true, when: () => picking() && S.view === "work" && !!document.querySelector("#years .y-card, #resumeFolder"),
    title: "Zkuste to sami",
    text: () => T.busy || (!picking() && !tourPhotoOpen()) ? "Otevírám fotky, chvilku strpení…" :
      Y.year === null ? "Klepněte na <b>rok</b>. Potom vyberete album.<br>Jakmile se otevře fotka, průvodce pokračuje sám." :
      "Výborně! Teď klepněte na <b>album</b> nebo složku.<br>Tlačítko <b>← Zpět</b> vás vrátí na roky." },
  { part: 1, target: "#folderPanel", when: () => !S.state?.simpleUi, title: "Složky s fotkami",
    text: () => "Vlevo jsou složky. Klepnutím na složku se vpravo ukážou její fotky." },

  { part: 2, when: () => S.view === "work" && !tourPhotoOpen(), title: "Popisování fotek",
    text: () => "Po otevření fotky uvidíte velkou fotku, pole pro popisek a tlačítka <b>Diktovat</b> a <b>Schválit</b>.<br><br>Až budete mít fotku otevřenou, pusťte si průvodce znovu tlačítkem <b>Jak na to</b> – ukáže vám je přímo na obrazovce." },
  { part: 2, target: "#stage", when: tourPhotoOpen, title: "Fotka",
    text: () => "Tohle je fotka, kterou právě popisujete.<br>Šipkami <b>◀ ▶</b> po stranách přejdete na předchozí nebo další fotku." },
  { part: 2, target: "#rail", when: tourPhotoOpen, title: "Všechny fotky ze složky",
    text: () => "Vpravo jsou malé náhledy. Klepnutím fotku otevřete. Značka v rohu náhledu říká, jak je fotka na tom:" +
      '<ul class="tour-legend">' +
      '<li><span class="badge done tour-ico">✓</span> hotovo, popisek je napsaný a opravený korekturou</li>' +
      '<li><span class="badge manual tour-ico">' + ICON_PENCIL + '</span> ruční popis (psaný ručně)</li>' +
      '<li><span class="badge skip tour-ico">–</span> bez popisku (nepotřebuje ho)</li>' +
      '<li><span class="badge del tour-ico">✕</span> ke smazání</li></ul>' },
  { part: 2, target: "#cap .cap-body", when: tourPhotoOpen, title: "Popisek",
    text: () => "Sem patří popisek – co je na fotce, kde to bylo a kdo je na ní.<br>Můžete psát na klávesnici, nebo diktovat." },
  { part: 2, target: "#mic", when: tourPhotoOpen, title: "Diktovat",
    text: () => "Klepněte na <b>Diktovat</b> a mluvte. Tlačítko <b>zčervená</b> – program poslouchá.<br>Až domluvíte, klepněte na něj znovu. Text se sám objeví v poli." },
  { part: 2, target: "#ai", when: tourPhotoOpen, title: "Korektura",
    text: () => "Když chcete, umělá inteligence opraví chyby a učeše věty. Nic si nevymýšlí.<br>Není povinná." },
  { part: 2, target: "#ok", when: tourPhotoOpen, title: "Hotovo – další fotka",
    text: () => "Až je popisek hotový, klepněte sem. Popisek se uloží a ukáže se další fotka.<br>Když fotka popisek nepotřebuje, je tlačítko <b>modré</b> a jmenuje se <b>Další – bez popisku</b>." },
  { part: 2, target: "#undo", when: tourPhotoOpen, title: "Spletl jsem se",
    text: () => "Tlačítko <b>Zpět</b> vrátí poslední krok. Klidně ho zmáčkněte několikrát.<br>Nic se nepokazí natrvalo." },
  { part: 2, target: "#chooseFolder", when: tourPhotoOpen, title: "Jiné fotky",
    text: () => "Tímto tlačítkem se vrátíte k výběru roků a alb." },
  { part: 2, target: "#status", when: tourPhotoOpen, title: "Co se právě děje",
    text: () => "Na spodním řádku program píše, co právě dělá a co můžete udělat dál." },

  { part: 3, deck: "work", title: "Stream Deck – šest tlačítek",
    text: () => "Malá klávesnice vedle počítače. <b>Nemusíte ji používat</b> – všechno jde i myší.<br>Tlačítka se jmenují stejně jako na obrazovce. Při popisování vypadají takhle:" },
  { part: 3, deck: "pick", title: "Stream Deck při výběru roku",
    text: () => "Když vybíráte rok nebo album, tlačítka se změní na <b>šipky</b>. Šipkami posunete rámeček, <b>Otevřít</b> dlaždici otevře, <b>Zpět</b> vrátí o krok." },
  { part: 3, deck: "dialog", title: "Když se program na něco zeptá",
    text: () => "Volby z okna se objeví <b>přímo na tlačítkách</b>, třeba tady u otázky „Fotka už má popisek“.<br>Zelená = potvrdit, modrá = upravit, oranžová = přepsat, červená = smazat, šedá = nechat být." },

  { part: 4, target: "#readingView", title: "Prohlížení alb",
    text: () => `Až budete chtít fotky jen prohlížet, klepněte na <b>${esc(tourRead())}</b>.<br>Vyberete rok a album a fotky se ukazují velké, i s popisky.` },
  { part: 4, last: true, title: "Hotovo!",
    text: () => `Nejdůležitější ve třech krocích:<ol><li>Vyberte <b>rok a album</b>.</li><li>Klepněte na <b>Diktovat</b> a povídejte.</li><li>Klepněte na <b>Schválit a další fotka</b>.</li></ol>Když si nevíte rady, klepněte nahoře na <b>Jak na to</b>.` },
];

/* ---------- zobrazení ---------- */
const tourZoom = () => parseFloat(document.documentElement.style.zoom) || 1;
let tourDemoShown = false;
/** Dlaždice roku, která ukazuje procenta i palmu; jinak aspoň jednu z nich; jinak první dlaždice (značky se pak ukážou na ukázku). */
function tourBadgeCard() {
  const cards = [...document.querySelectorAll("#years .y-card")].filter(c => c.offsetParent);
  const has = (c, sel) => !!c.querySelector(sel);
  return cards.find(c => has(c, ".y-progress") && has(c, ".y-vacation")) || cards.find(c => has(c, ".y-progress")) ||
    cards.find(c => has(c, ".y-vacation")) || cards[0] || null;
}
/** Doplní na vybranou dlaždici chybějící značky (jen na ukázku); jinde je odstraní. */
function tourDemo(on) {
  document.querySelectorAll("#years .tour-demo").forEach(n => { if (!on) n.remove(); });
  tourDemoShown = false;
  if (!on) return;
  const card = tourBadgeCard();
  if (!card) return;
  card.querySelectorAll(".tour-demo").forEach(() => tourDemoShown = true);
  if (!card.querySelector(".y-progress")) { card.insertAdjacentHTML("afterbegin", progressBadge(60).replace('class="y-progress', 'class="tour-demo y-progress')); tourDemoShown = true; }
  if (!card.querySelector(".y-vacation")) { card.insertAdjacentHTML("afterbegin", vacationBadge().replace('class="y-vacation', 'class="tour-demo y-vacation')); tourDemoShown = true; }
}
function tourTarget(step) {
  if (!step.target) return null;
  const el = typeof step.target === "function" ? step.target() : document.querySelector(step.target);
  if (!el || el.closest("[hidden]")) return null;
  const r = el.getBoundingClientRect();
  return r.width > 2 && r.height > 2 ? el : null;
}
const tourUsable = step => (!step.when || step.when()) && (!step.target || !!tourTarget(step));

function tourOverlay() {
  if (T.el) return T.el;
  const el = document.createElement("div");
  el.className = "tour"; el.id = "tour"; el.hidden = true;
  el.innerHTML = '<div class="tour-dim"></div><div class="tour-dim"></div><div class="tour-dim"></div><div class="tour-dim"></div>' +
    '<div class="tour-block"></div><div class="tour-ring" hidden></div><div class="tour-card" role="dialog" aria-modal="true" aria-labelledby="tourTitle"></div>';
  el.addEventListener("click", tourClick);
  document.body.append(el);
  return T.el = el;
}

function tourRender() {
  const step = TOUR_STEPS[T.i], card = tourOverlay().querySelector(".tour-card");
  tourDemo(!!step.demo);
  const loading = step.try && (T.busy || !picking());
  const parts = TOUR_PARTS.map((name, i) => '<span class="' + (i < step.part ? "done" : i === step.part ? "now" : "") + '"></span>').join("");
  let buttons;
  if (step.first) buttons = '<button class="b" data-t="later">Teď ne</button><button class="b solid big" data-t="next">Začít prohlídku ▶</button>';
  else if (step.last) buttons = '<button class="b" data-t="back">◀ Zpět</button><button class="b solid big" data-t="end">Začít pracovat ✓</button>';
  else if (step.try) buttons = '<button class="b" data-t="back">◀ Zpět</button><button class="b solid big" data-t="pick"' + (loading ? ' disabled' : '') + '>' + (loading ? 'Otevírám…' : 'Vyber za mě ▶') + '</button>';
  else buttons = '<button class="b" data-t="back">◀ Zpět</button><button class="b solid big" data-t="next">Další ▶</button>';
  card.innerHTML =
    '<div class="tour-part"><div class="tour-bar">' + parts + '</div><span>Část ' + (step.part + 1) + ' z ' + TOUR_PARTS.length + ': ' + TOUR_PARTS[step.part] + '</span></div>' +
    '<h2 id="tourTitle">' + esc(step.title) + '</h2>' +
    '<div class="tour-text">' + step.text() + '</div>' +
    (step.deck ? tourDeckHtml(step.deck) : '') +
    '<div class="tour-btns">' + buttons + '</div>' +
    (step.first ? '' : '<div class="tour-links">' + (step.try ? '<button class="linkbtn" data-t="next">Přeskočit</button>' : '') +
      '<button class="linkbtn" data-t="end">Ukončit průvodce</button></div>');
  card.dataset.step = T.i;
  T.text = step.text();
  tourPlace(true);
  if (!step.try) card.querySelector(".big")?.focus({ preventScroll: true });
}

/** Rozmístí ztmavení, vysvícený rámeček a kartu podle polohy prvku (volá se i průběžně – prvky se hýbou). */
function tourPlace(scroll = false) {
  if (!T.on) return;
  const step = TOUR_STEPS[T.i], el = T.el, z = tourZoom();
  const W = innerWidth / z, H = innerHeight / z, card = el.querySelector(".tour-card");
  const [top, bottom, left, right] = el.querySelectorAll(".tour-dim"), block = el.querySelector(".tour-block"), ring = el.querySelector(".tour-ring");
  const set = (node, x, y, w, h) => Object.assign(node.style, { left: x + "px", top: y + "px", width: Math.max(0, w) + "px", height: Math.max(0, h) + "px" });
  const target = tourTarget(step);
  if (target && scroll && step.target !== "#years") target.scrollIntoView({ block: "nearest" });
  const cw = card.offsetWidth, ch = card.offsetHeight, m = 12, gap = 22;
  if (!target) {
    set(top, 0, 0, W, H); set(bottom, 0, 0, 0, 0); set(left, 0, 0, 0, 0); set(right, 0, 0, 0, 0); set(block, 0, 0, 0, 0);
    ring.hidden = true;
    card.style.left = Math.max(m, (W - cw) / 2) + "px"; card.style.top = Math.max(m, (H - ch) / 2) + "px";
    return;
  }
  const r = target.getBoundingClientRect(), pad = 8;
  const l = Math.max(0, r.left / z - pad), t = Math.max(0, r.top / z - pad), rr = Math.min(W, r.right / z + pad), b = Math.min(H, r.bottom / z + pad);
  set(top, 0, 0, W, t); set(bottom, 0, b, W, H - b); set(left, 0, t, l, b - t); set(right, rr, t, W - rr, b - t);
  if (step.try) set(block, 0, 0, 0, 0); else set(block, l, t, rr - l, b - t); // při zkoušení jde na vysvícené místo klepnout
  ring.hidden = false; set(ring, l, t, rr - l, b - t);
  const clampX = x => Math.min(Math.max(m, x), W - cw - m), clampY = y => Math.min(Math.max(m, y), H - ch - m);
  let x, y;
  if (b + gap + ch <= H - m) { x = clampX(l + (rr - l - cw) / 2); y = b + gap; }               // pod prvkem
  else if (t - gap - ch >= m) { x = clampX(l + (rr - l - cw) / 2); y = t - gap - ch; }         // nad prvkem
  else if (l - gap - cw >= m) { x = l - gap - cw; y = clampY(t); }                              // vlevo
  else if (rr + gap + cw <= W - m) { x = rr + gap; y = clampY(t); }                             // vpravo
  else { x = W - cw - m * 2; y = H - ch - m * 2; }                                              // velký prvek: do rohu
  card.style.left = x + "px"; card.style.top = y + "px";
}

/* ---------- ovládání ---------- */
function tourMove(dir) {
  let i = T.i + dir;
  while (i >= 0 && i < TOUR_STEPS.length && !tourUsable(TOUR_STEPS[i])) i += dir;
  if (i < 0) return;
  if (i >= TOUR_STEPS.length) return tourEnd();
  T.i = i; T.pressed = null; T.busy = false;
  tourRender();
}

async function tourPickForMe() {
  if (T.busy) return;
  T.busy = true; tourRender();
  try {
    // Pokračovat v popisování, jinak první dlaždice (rok → album → složka), dokud se neotevře fotka
    for (let k = 0; k < 6 && T.on && picking(); k++) {
      const el = $("resumeFolder") || document.querySelector("#years .y-card");
      if (!el) break;
      el.click();
      await new Promise(done => setTimeout(done, 450));
    }
  } finally { T.busy = false; if (T.on) tourRender(); }
}

function tourClick(e) {
  const key = e.target.closest(".sd-k");
  if (key) { T.pressed = Number(key.dataset.slot); tourRender(); return; }
  const b = e.target.closest("[data-t]");
  if (!b || b.disabled) return;
  ({ next: () => tourMove(1), back: () => tourMove(-1), end: () => tourEnd(), later: () => tourEnd(true), pick: tourPickForMe })[b.dataset.t]?.();
}

async function startTour(auto = false) {
  if (T.on) return;
  if (!S.state?.configured || $("work").hidden || !$("setup").hidden) {
    if (!auto) toast("Průvodce ukazuje hlavní obrazovku – nejdřív zavřete nastavení.");
    return;
  }
  closeMenu(); $("folderMenu").hidden = true;
  if (R.on) await recStop();
  if (S.view !== "work") await showView("work");
  T.on = true; T.auto = auto; T.i = -1;
  tourOverlay().hidden = false;
  document.body.classList.add("touring");
  clearInterval(T.timer);
  T.timer = setInterval(tourTick, 250);
  tourMove(1);
}

function tourEnd(later = false) {
  if (!T.on) return;
  const early = !TOUR_STEPS[T.i]?.last;
  T.on = false; T.busy = false; tourDemo(false);
  clearInterval(T.timer);
  T.el.hidden = true;
  document.body.classList.remove("touring");
  try { localStorage.setItem(TOUR_KEY, "1"); } catch { }
  const button = $("tourBtn");
  button.classList.add("tour-hint");
  setTimeout(() => button.classList.remove("tour-hint"), 6000);
  if (later || (T.auto && early)) toast("Průvodce najdete kdykoli nahoře pod tlačítkem „Jak na to“.", null, 7000);
}

/** Průběžně: prvky se hýbou (načítání, změna okna), při zkoušení se čeká na otevření fotky. */
function tourTick() {
  if (!T.on) return;
  const step = TOUR_STEPS[T.i];
  if (step.demo && !document.querySelector("#years .tour-demo") && tourBadgeCard() && !tourBadgeCard().querySelector(".y-progress, .y-vacation")) { tourRender(); return; }
  if (step.try && !T.busy && tourPhotoOpen()) { tourMove(1); return; }
  if (step.try && step.text() !== T.text) { tourRender(); return; } // rok → album: jiný text
  if (step.target && !tourTarget(step) && !step.try) { tourMove(1); return; } // prvek zmizel
  tourPlace();
}

/** Stream Deck a klávesy F13–F18 během průvodce (volá command v app.js). Vrací true, když stisk zpracoval. */
function tourCommand(name) {
  if (!T.on) return false;
  const step = TOUR_STEPS[T.i];
  if (step.try) return false; // při zkoušení ovládá Stream Deck výběr roků jako obvykle
  if (step.deck) {
    if (name in TOUR_SLOT) { T.pressed = TOUR_SLOT[name]; tourRender(); }
    return true;
  }
  if (name === "next") step.last ? tourEnd() : tourMove(1);
  else if (name === "prev") tourMove(-1);
  else if (name === "mic") tourEnd(step.first);
  return true;
}
/** Co má ukazovat Stream Deck během průvodce (null = běžný stav programu). */
function tourDeck() {
  if (!T.on) return null;
  const step = TOUR_STEPS[T.i];
  if (step.try) return null;
  return step.deck ? TOUR_DECK_STATE[step.deck] : TOUR_NAV;
}

window.addEventListener("keydown", e => {
  if (!T.on) return;
  const step = TOUR_STEPS[T.i];
  if (e.key === "Escape") { e.preventDefault(); e.stopImmediatePropagation(); tourEnd(step.first); return; }
  if (step.try) return; // výběr roků jde ovládat šipkami a Enterem
  if (e.key === "Tab") return;
  e.stopImmediatePropagation();
  if ((e.key === "Enter" || e.key === " ") && document.activeElement?.closest(".tour-card")) return; // klik na tlačítko v kartě
  e.preventDefault();
  if (e.key === "Enter" || e.key === "ArrowRight" || e.key === "PageDown") step.last ? tourEnd() : tourMove(1);
  else if (e.key === "ArrowLeft" || e.key === "PageUp") tourMove(-1);
}, true);
window.addEventListener("resize", () => tourPlace());

$("tourBtn").onclick = () => startTour(false).catch(fail);

// První spuštění: počkat, až je program načtený a nic jiného se neděje.
(function tourFirstRun() {
  if (window.Fotokronika) return;
  let seen = false;
  try { seen = !!localStorage.getItem(TOUR_KEY); } catch { }
  if (seen) return;
  const wait = setInterval(() => {
    if (T.on) { clearInterval(wait); return; }
    const ready = S.state?.configured && !$("work").hidden && $("setup").hidden && S.tree && !$("modalHost").innerHTML && !R.on && !S.busy;
    if (ready) { clearInterval(wait); setTimeout(() => startTour(true).catch(fail), 800); }
  }, 500);
})();
// Tlačítko „Jak na to“ jen u nastaveného programu (při úplně prvním nastavení nemá co ukazovat).
setInterval(() => { $("tourBtn").hidden = !S.state?.configured; }, 1000);
