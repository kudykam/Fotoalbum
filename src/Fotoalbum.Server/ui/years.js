"use strict";

// Virtuální alba nad katalogem. Skutečné cesty se nemění.
const Y = { picking: true, year: null, album: null, scroll: 0, focus: null, last: null, selected: null };
const picking = () => S.state?.simpleUi && (S.view === "work" ? Y.picking : !B.reader && !B.intro && !searchActive());
const yearTitle = year => year || "Bez roku";
/** Procento hotových fotek; neúplné se zaokrouhluje dolů (99,6 % není 100 %). */
const donePercent = item => item.count ? (item.handled >= item.count ? 100 : Math.floor(item.handled * 100 / item.count)) : 0;
/** Rok ukazuje nejvyšší procento z jeho alb (na tom se nejspíš pracovalo naposledy). */
const bestPercent = row => Math.max(0, ...[...row.albums.values()].map(donePercent));
const progressBadge = percent => !percent ? '' : '<span class="y-progress' + (percent >= 100 ? ' full' : '') + '" title="Hotovo (popsané a bez popisku)">' +
  (percent >= 100 ? '✓ ' : '') + percent + ' % hotovo</span>';
const photoCount = n => n.toLocaleString("cs") + (n === 1 ? " fotka" : n < 5 ? " fotky" : " fotek");
const namedYear = name => name.match(/(?:^|\D)((?:1[89]|20|21)\d{2})(?!\d)/)?.[1] || "";
const plainYear = name => /^(?:rok\s*)?(?:1[89]|20|21)\d{2}$/i.test(name.trim());
const byTitle = (a,b) => a.name.localeCompare(b.name, "cs", { numeric:true });

// Skutečná hierarchie složek se ignoruje: každá složka s vlastními fotkami je album
// v roce, ve kterém byly fotky pořízeny. Jen označená dovolená drží své podsložky pohromadě.
function groupYears(root) {
  const years = new Map();
  function visit(folder, chain, inheritedYear) {
    const fallback = namedYear(folder.name) || inheritedYear;
    const path = folder === root ? [] : [...chain, folder];
    const vacation = path.find(f => f.kind === "dovolena");
    const album = vacation || folder;
    const name = !album.name ? "Ostatní fotky" : plainYear(album.name) ? "Fotky z roku" : album.name;
    const groups = folder.years ?? (folder.ownTotal ? [{year:folder.first?.slice(0,4), count:folder.ownTotal, handled:folder.ownHandled, cover:folder.cover, rotation:folder.coverRotation}] : []);
    for (const g of groups) {
      const year = g.year || fallback;
      if (!years.has(year)) years.set(year, {year, count:0, handled:0, vacation:false, albums:new Map()});
      const row = years.get(year);
      if (!row.albums.has(album.path)) row.albums.set(album.path, {name, folder:album, count:0, handled:0, vacation:!!vacation, parts:new Map()});
      const item = row.albums.get(album.path);
      if (!item.parts.has(folder.path)) item.parts.set(folder.path, {
        name:folder === album ? "Přímo v albu" : folder.name, folder, count:0, handled:0, fallback, vacation:!!vacation,
        cover:g.cover, rotation:g.rotation
      });
      const part = item.parts.get(folder.path);
      const handled = g.handled || 0;
      part.count += g.count; part.handled += handled;
      item.count += g.count; item.handled += handled;
      row.count += g.count; row.handled += handled;
      if (vacation) row.vacation = true;
    }
    for (const child of folder.children) visit(child, path, fallback);
  }
  visit(root, [], "");
  return years;
}

// Datum se u nových fotek může doplnit až při druhém čtení. Během práce zachovat
// původní výběr a nové zařazení promítnout do příštího přehledu.
function yearScope(year, parts) {
  const folders = new Map(parts.map(p => [p.folder.path, p.fallback]));
  let selected;
  return photos => {
    if (!selected) {
      selected = new Set(photos.filter(p => {
        const path = folderOf(p.path);
        return folders.has(path) && (p.date?.slice(0,4) || folders.get(path)) === year;
      }).map(p => p.path));
    }
    return photos.filter(p => selected.has(p.path));
  };
}

function yearPictures(parts, max = 1) {
  const covers = parts.filter(p => p.cover).slice(0, max);
  return '<span class="y-pictures y-pics-' + covers.length + '">' + covers.map(p =>
    '<span><img loading="lazy" decoding="async" alt="" src="/api/thumb?size=640&amp;path=' + q(p.cover) +
    '" style="transform:rotate(' + Number(p.rotation || 0) + 'deg)"></span>').join("") + '</span>';
}
function yearSummary(names) {
  const list = [...new Set(names)];
  return list.slice(0,3).join(" · ") + (list.length > 3 ? " …" : "");
}
const vacationBadge = () => '<span class="y-vacation">' + ICON_PALM + '<span>dovolená</span></span>';
function yearCard(item, title, sub, pictures, key, percent = donePercent(item)) {
  return '<button class="y-card' + (item.vacation ? ' is-vacation' : '') + '" data-choice="' + esc(key) + '">' +
    progressBadge(percent) + (item.vacation ? vacationBadge() : '') + pictures +
    '<span class="y-copy"><strong>' + esc(title) + '</strong>' +
    (sub ? '<span class="y-sub">' + esc(sub) + '</span>' : '') +
    '<span class="y-count">' + photoCount(item.count) + '</span></span></button>';
}

// Ovládání výběru šipkami, Otevřít a Zpět (klávesnice, Stream Deck, spec. 2.17).
const pickItems = () => [...document.querySelectorAll("#years #resumeFolder, #years .y-card, #years #readWhole, #library .album-card")].filter(el => el.offsetParent);
const pickCurrent = () => pickItems().find(el => el === document.activeElement) || null;
/** Nejbližší dlaždice v daném směru podle skutečné polohy (řada má přednost před sloupcem). */
function pickNeighbour(dir) {
  const items = pickItems(), from = pickCurrent();
  if (!from) return items[0] || null;
  const a = from.getBoundingClientRect(), ax = a.left + a.width / 2, ay = a.top + a.height / 2;
  let best = null, bestScore = Infinity;
  for (const el of items) {
    if (el === from) continue;
    const r = el.getBoundingClientRect(), dx = r.left + r.width / 2 - ax, dy = r.top + r.height / 2 - ay;
    const along = dir === "left" ? -dx : dir === "right" ? dx : dir === "up" ? -dy : dy;
    const across = dir === "left" || dir === "right" ? Math.abs(dy) : Math.abs(dx);
    if (along < 8) continue;
    const score = along + across * 4;
    if (score < bestScore) { best = el; bestScore = score; }
  }
  return best;
}
function pickMove(dir) {
  const el = pickNeighbour(dir);
  if (el) {
    // zvýraznění nezávisí na :focus – ve WebView tabletu stránka nemusí mít fokus (ovládání jen Stream Deckem)
    document.querySelectorAll(".pick-cur").forEach(x => x.classList.remove("pick-cur"));
    el.classList.add("pick-cur");
    el.focus({preventScroll:true}); el.scrollIntoView({block:"nearest"});
  }
}
if (typeof document !== "undefined") document.addEventListener("pointerdown", () => document.querySelectorAll(".pick-cur").forEach(x => x.classList.remove("pick-cur")), true);
function pickOpen() { (pickCurrent() || pickItems()[0])?.click(); }
/** Další stránka z horního menu (Popisovat fotky ⇄ Prohlížet alba …), přepíná dokola. */
function nextTab() {
  const tabs = [...$("viewTabs").querySelectorAll("button")];
  const at = tabs.findIndex(t => t.getAttribute("aria-current") === "page");
  return tabs.length > 1 ? tabs[(at + 1) % tabs.length] : null;
}
function pickBack() {
  if (searchActive()) { clearSearch(); updateView(); renderLibrary(); }
  else if (Y.year !== null) yearBack();
  else nextTab()?.click();
}
/** Stav pro Stream Deck: které z šipek jde použít. */
const pickState = () => ({ left:!!pickNeighbour("left"), up:!!pickNeighbour("up"), right:!!pickNeighbour("right"),
  down:!!pickNeighbour("down"), open:pickItems().length > 0, back:Y.year !== null || searchActive(),
  tab:nextTab()?.textContent.trim() || "", tabKey:nextTab()?.id || "", page:$("viewTabs").querySelector('[aria-current="page"]')?.id || "" });
const PICK_KEYS = { ArrowLeft:"left", ArrowRight:"right", ArrowUp:"up", ArrowDown:"down" };
/** Příkazy Stream Decku (stejná jména jako v Pracovně: prev, mic, next, undo, skip, ok). */
function pickCommand(name) {
  const dir = { prev:"left", mic:"up", next:"right", skip:"down" }[name];
  if (dir) pickMove(dir);
  else if (name === "ok") pickOpen();
  else if (name === "undo") pickBack();
}
function pickKey(e) {
  if (/TEXTAREA|INPUT|SELECT/.test(e.target.tagName) || e.ctrlKey || e.altKey || e.metaKey) return false;
  if (PICK_KEYS[e.key]) { e.preventDefault(); pickMove(PICK_KEYS[e.key]); return true; }
  if (e.key === "Enter" && !pickCurrent()) { e.preventDefault(); pickOpen(); return true; }
  return false;
}

/** Výsledek hledání v Pracovně: otevře složku (a případně rovnou nalezenou fotku). */
async function openFoundFolder(path, photoPath) {
  if (S.busy || !picking()) return;
  clearSearch();
  Y.picking = false; Y.selected = null; Y.last = path;
  S.sel.clear(); S.anchor = null;
  updateView();
  await openFolder(path, true, null);
  const photo = photoPath && byPath(photoPath);
  if (photo && S.cur !== photo) await showPhoto(photo);
  $("chooseFolder").focus();
}

function resetYears() {
  Object.assign(Y, {picking:true, year:null, album:null, scroll:0, focus:null, last:null, selected:null});
}
function yearBack() {
  if (Y.album !== null) { Y.focus = Y.album; Y.album = null; }
  else { Y.focus = Y.year; Y.year = null; }
  renderYears(true);
}
function yearHeading(title) {
  return '<div class="y-head">' + (Y.year !== null ? '<button class="b" id="yearBack">← ' +
    (Y.album !== null ? 'Zpět na alba' : 'Zpět na roky') + '</button>' : '') +
    '<h1 tabindex="-1">' + esc(title) + '</h1></div>';
}
async function backToYears() {
  if (S.busy || S.aiWorking || R.starting || Y.leaving) return;
  Y.leaving = true;
  try {
    if (!(await guardLeave())) return;
    await commit();
    closeMenu();
    folderLoad?.abort();
    folderMetadataLoading = false;
    Y.picking = true;
    updateView();
    renderYears(true);
    loadTree().catch(fail);
  } finally { Y.leaving = false; }
}

function choosePart(part, year, scope) {
  if (S.busy || !picking()) return;
  Y.scroll = $("years").scrollTop;
  Y.focus = document.activeElement?.dataset?.choice ?? part.folder.path;
  if (S.view === "reading") {
    openReader({...part.folder, scope}).catch(fail);
    return;
  }
  Y.picking = false;
  Y.selected = year;
  Y.last = part.folder.path;
  S.sel.clear();
  S.anchor = null;
  updateView();
  openFolder(part.folder.path, true, scope).catch(fail);
  $("chooseFolder").focus();
}

function renderYears(restore = false) {
  if (!picking() || $("work").hidden) return;
  const el = $("years");
  if (!S.tree) {
    el.innerHTML = '<p role="status">Načítám přehled fotek…</p><button class="b small" id="retryYears">Zkusit znovu</button>';
    $("retryYears").onclick = () => loadTree(true).catch(fail);
    return;
  }
  const years = groupYears(S.tree);
  const row = years.get(Y.year);
  if (!row) Y.year = Y.album = null;
  const album = row?.albums.get(Y.album);
  if (!album) Y.album = null;
  const work = S.view === "work";
  const oldScroll = el.scrollTop;
  const activeKey = el.contains(document.activeElement) ? document.activeElement.dataset.choice : null;
  const last = Y.last ?? S.state.lastFolder;
  const recent = last == null ? null : findNode(S.tree,last);
  const actions = new Map();
  let html = "";
  if (!row) {
    html = yearHeading(S.view === "work" ? "Vyberte rok a začněte popisovat" : "Vyberte rok a prohlížejte na PC nebo TV");
    if (work && recent?.ownTotal) {
      const label = last.split("/").slice(-2).join(" · ") || recent.name;
      html += '<button class="y-resume" id="resumeFolder"><span>Pokračovat v popisování</span><strong>' + esc(label) + '</strong><span aria-hidden="true">→</span></button>';
    }
    html += '<div class="y-grid">';
    for (const r of [...years.values()].sort((a,b) => b.year.localeCompare(a.year))) {
      const albums = [...r.albums.values()].sort((a,b) => b.vacation - a.vacation || byTitle(a,b));
      const samples = albums.map(a => a.parts.values().next().value);
      html += yearCard(r,yearTitle(r.year),yearSummary(albums.map(a=>a.name)),yearPictures(samples,3),r.year,bestPercent(r));
      actions.set(r.year, () => { Y.year = r.year; Y.scroll = 0; renderYears(true); });
    }
    html += '</div>';
    if (!years.size) html += '<p>Ve vybrané složce zatím nejsou žádné fotky.</p>';
    html += '<button class="b small" id="reloadYears">Obnovit přehled</button>';
  } else {
    html = yearHeading(yearTitle(row.year) + (album ? " · " + album.name : " · Vyberte album"));
    const albums = [...row.albums.values()].sort(byTitle);
    const entries = album ? [...album.parts.values()].sort(byTitle) : albums;
    if (album) {
      html += '<div class="y-split"><div class="y-selected">' + yearPictures(entries) +
        '<strong>' + esc(album.name) + '</strong><span>' + photoCount(album.count) + '</span>' +
        (work ? "" : '<button class="b solid" id="readWhole">Prohlížet celé album</button>') +
        '</div><div><h2>Vyberte složku</h2>';
    }
    html += '<div class="y-grid">';
    const names = new Set(), duplicates = new Set();
    for (const entry of entries) {
      if (names.has(entry.name)) duplicates.add(entry.name);
      names.add(entry.name);
    }
    for (const entry of entries) {
      const key = entry.folder.path;
      const parts = album ? [entry] : [...entry.parts.values()];
      const sub = duplicates.has(entry.name) ? key.split("/").slice(0,-1).join(" · ") :
        parts.length > 1 ? yearSummary(parts.map(p => p.name)) :
        !album && parts[0].folder !== entry.folder ? parts[0].name : "";
      html += yearCard(entry,entry.name,sub,yearPictures(parts),key);
      actions.set(key, () => {
        if (parts.length === 1) choosePart(parts[0], row.year, yearScope(row.year,parts));
        else { Y.album = key; Y.scroll = 0; renderYears(true); }
      });
    }
    html += '</div>' + (album ? '</div></div>' : '');
  }
  el.innerHTML = '<div class="y-inner">' + html + '</div>';
  if ($("yearBack")) $("yearBack").onclick = yearBack;
  if ($("resumeFolder")) $("resumeFolder").onclick = () => {
    const year = Y.selected;
    const match = year == null ? null : [...(years.get(year)?.albums.values() || [])].map(a => a.parts.get(last)).find(Boolean);
    choosePart({folder:recent},match ? year : null,match ? yearScope(year,[match]) : null);
  };
  if ($("readWhole")) $("readWhole").onclick = () => choosePart(album,row.year,yearScope(row.year,[...album.parts.values()]));
  if ($("reloadYears")) $("reloadYears").onclick = async e => {
    e.currentTarget.disabled = true;
    try { await loadTree(true); } catch (error) { fail(error); renderYears(); }
  };
  for (const img of el.querySelectorAll("img")) img.onerror = () => { img.hidden = true; };
  let target;
  for (const button of el.querySelectorAll("[data-choice]")) {
    const key = button.dataset.choice;
    button.onclick = actions.get(key);
    if (key === (restore ? Y.focus : activeKey)) target = button;
    if (row) {
      const folder = (album ? album.parts : row.albums).get(key).folder;
      button.oncontextmenu = e => {
        e.preventDefault();
        if (!S.busy) showFolderMenu(e, folder, button);
      };
    }
  }
  el.scrollTop = restore ? Y.scroll : oldScroll;
  const first = el.querySelector(".y-card") || pickItems()[0];
  if (!restore) {
    // výchozí vybraná dlaždice (vidět orámovaná); nepřebírat fokus z vyhledávání ve Čtení
    if (target) target.focus({preventScroll:true});
    else if (document.activeElement === document.body || el.contains(document.activeElement)) first?.focus({preventScroll:true});
  } else {
    (target || first || el.querySelector("h1")).focus({preventScroll:true});
    target?.scrollIntoView({block:"nearest"});
    Y.focus = null;
  }
}
