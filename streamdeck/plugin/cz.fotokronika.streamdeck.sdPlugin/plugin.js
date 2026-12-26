// Doplněk Fotokronika pro Stream Deck (specifikace 2.16.1, krok 2): živá tlačítka.
// Bez knihoven: Stream Deck ho spouští v Node.js 24 (vestavěný WebSocket), s Fotokronikou mluví přes pojmenovanou
// rouru jen v tomto počítači. Tlačítka kreslí jako SVG podle stavu, který posílá Fotokronika
// (šipka na kraji alba zašedne, Diktovat při nahrávání zčervená a ukazuje čas).
"use strict";
const net = require("node:net");
const os = require("node:os");
const fs = require("node:fs");
const path = require("node:path");
const { spawn } = require("node:child_process");

const arg = name => { const i = process.argv.indexOf("-" + name); return i > 0 ? process.argv[i + 1] : null; };
const PREFIX = "cz.fotokronika.streamdeck.";
const PIPE = "\\\\.\\pipe\\Fotokronika-StreamDeck-" + os.userInfo().username;

/* ---------- vzhled tlačítek (stejné barvy a symboly jako v Pracovně) ---------- */
const C = { accent: "#2b684b", soft: "#d9eadf", ink: "#17201c", line: "#c9d3cd", surface: "#ffffff", side: "#e8eee9", skip: "#8f9a94",
  rec: "#c22a2a", offBg: "#eef1ef", offFg: "#b3bdb7", offLine: "#dbe2de" };
const STYLE = {
  plain: { bg: C.surface, fg: C.ink, border: C.line },
  mic: { bg: C.accent, fg: "#ffffff", border: C.accent },
  ok: { bg: C.soft, fg: C.accent, border: C.accent },
  skip: { bg: C.side, fg: "#38423d", border: C.skip, dashed: true },
  off: { bg: C.offBg, fg: C.offFg, border: C.offLine },
  rec: { bg: C.rec, fg: "#ffffff", border: C.rec },
  corr: { bg: "#4f9d6e", fg: "#ffffff", border: "#4f9d6e" },
  corrDone: { bg: "#e4f1e9", fg: "#4f9d6e", border: "#4f9d6e", dashed: true },
  blue: { bg: C.side, fg: "#3d6fa8", border: "#3d6fa8", dashed: true },
  danger: { bg: "#f6dede", fg: C.rec, border: C.rec },
  green: { bg: "#d9eadf", fg: "#2b684b", border: "#2b684b" },
  violet: { bg: "#e6def4", fg: "#5b3d99", border: "#5b3d99" },
  blue2: { bg: "#dce8f6", fg: "#2f5f9a", border: "#3d6fa8" },
  amber: { bg: "#fbe9c8", fg: "#9a5b00", border: "#d98a00" },
  red: { bg: "#f6dede", fg: "#c22a2a", border: "#c22a2a" },
  grey: { bg: "#e8eee9", fg: "#38423d", border: "#8f9a94" },
  blank: { bg: "#000000", fg: "#000000", border: "#000000" },
  wait: { bg: C.side, fg: C.ink, border: C.line },
};
const sw = (w, extra = "") => `fill="none" stroke="currentColor" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round"${extra}`;
const SYMBOL = {
  prev: (x, y) => `<path ${sw(11)} d="M${x + 12} ${y - 22}L${x - 12} ${y}L${x + 12} ${y + 22}"/>`,
  next: (x, y) => `<path ${sw(11)} d="M${x - 12} ${y - 22}L${x + 12} ${y}L${x - 12} ${y + 22}"/>`,
  up: (x, y) => `<path ${sw(11)} d="M${x - 22} ${y + 12}L${x} ${y - 12}L${x + 22} ${y + 12}"/>`,
  down: (x, y) => `<path ${sw(11)} d="M${x - 22} ${y - 12}L${x} ${y + 12}L${x + 22} ${y - 12}"/>`,
  mic: (x, y) => `<rect ${sw(6)} x="${x - 11}" y="${y - 30}" width="22" height="36" rx="11"/>` +
    `<path ${sw(6)} d="M${x - 22} ${y}A22 18 0 0 0 ${x + 22} ${y}M${x} ${y + 18}L${x} ${y + 28}"/>`,
  undo: (x, y) => `<path ${sw(7)} d="M${x + 2} ${y - 14}A20 20 0 0 1 ${x + 2} ${y + 26}L${x - 6} ${y + 26}M${x + 2} ${y - 14}L${x - 22} ${y - 14}M${x - 10} ${y - 27}L${x - 23} ${y - 14}L${x - 10} ${y - 1}"/>`,
  skip: (x, y) => `<circle ${sw(6)} cx="${x}" cy="${y}" r="26"/><path ${sw(7)} d="M${x - 13} ${y}L${x + 13} ${y}"/>`,
  pin: (x, y) => `<path ${sw(7)} d="M${x} ${y + 30}C${x - 28} ${y + 6} ${x - 26} ${y - 30} ${x} ${y - 30}C${x + 26} ${y - 30} ${x + 28} ${y + 6} ${x} ${y + 30}z"/><circle ${sw(7)} cx="${x}" cy="${y - 10}" r="8"/>`,
  ok: (x, y) => `<path ${sw(11)} d="M${x - 22} ${y}L${x - 6} ${y + 16}L${x + 24} ${y - 18}"/>`,
  ai: (x, y) => `<path d="M${x} ${y - 28}L${x + 7} ${y - 7}L${x + 28} ${y}L${x + 7} ${y + 7}L${x} ${y + 28}L${x - 7} ${y + 7}L${x - 28} ${y}L${x - 7} ${y - 7}Z" fill="currentColor"/>`,
  pen: (x, y) => `<path ${sw(6)} d="M${x - 24} ${y + 26}L${x - 20} ${y + 10}L${x + 10} ${y - 20}L${x + 22} ${y - 8}L${x - 8} ${y + 22}Z"/><path ${sw(6)} d="M${x + 6} ${y - 24}L${x + 14} ${y - 32}L${x + 26} ${y - 20}L${x + 18} ${y - 12}"/>`,
  trash: (x, y) => `<path ${sw(6)} d="M${x - 22} ${y - 18}L${x + 22} ${y - 18}M${x - 8} ${y - 18}L${x - 8} ${y - 26}L${x + 8} ${y - 26}L${x + 8} ${y - 18}M${x - 16} ${y - 18}L${x - 13} ${y + 28}L${x + 13} ${y + 28}L${x + 16} ${y - 18}"/>`,
  redo: (x, y) => `<path ${sw(7)} d="M${x + 24} ${y}A24 24 0 1 1 ${x + 10} ${y - 22}M${x + 10} ${y - 34}L${x + 10} ${y - 22}L${x + 24} ${y - 20}"/>`,
  keep: (x, y) => `<circle ${sw(6)} cx="${x}" cy="${y}" r="26"/><path ${sw(8)} d="M${x - 12} ${y + 1}L${x - 3} ${y + 11}L${x + 14} ${y - 10}"/>`,
  close: (x, y) => `<path ${sw(10)} d="M${x - 20} ${y - 20}L${x + 20} ${y + 20}M${x + 20} ${y - 20}L${x - 20} ${y + 20}"/>`,
  back: (x, y) => `<path ${sw(8)} d="M${x + 22} ${y - 4}L${x - 20} ${y - 4}M${x - 6} ${y - 20}L${x - 22} ${y - 4}L${x - 6} ${y + 12}M${x + 22} ${y - 4}L${x + 22} ${y + 22}"/>`,
  book: (x, y) => `<path ${sw(6)} d="M${x} ${y - 20}C${x - 10} ${y - 30} ${x - 22} ${y - 30} ${x - 30} ${y - 26}L${x - 30} ${y + 24}C${x - 22} ${y + 20} ${x - 10} ${y + 20} ${x} ${y + 30}C${x + 10} ${y + 20} ${x + 22} ${y + 20} ${x + 30} ${y + 24}L${x + 30} ${y - 26}C${x + 22} ${y - 30} ${x + 10} ${y - 30} ${x} ${y - 20}ZM${x} ${y - 20}L${x} ${y + 30}"/>`,
  dot: (x, y) => `<circle cx="${x}" cy="${y}" r="13" fill="currentColor"/>`,
};
const paint = (svg, color) => svg.replaceAll("currentColor", color);
const esc = s => String(s).replace(/[&<>"]/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" }[c]));

function key({ style, symbol, label, big, center }) {
  const st = STYLE[style];
  const lines = label ? label.split("\n") : [];
  const border = st.dashed
    ? `<rect x="8" y="8" width="128" height="128" rx="18" fill="none" stroke="${st.border}" stroke-width="4" stroke-dasharray="10 10"/>`
    : `<rect x="8" y="8" width="128" height="128" rx="18" fill="none" stroke="${st.border}" stroke-width="4"/>`;
  let body = "";
  if (big) { // velký text místo symbolu (čas nahrávání, „Přepisuji…“)
    body += `<text x="72" y="${lines.length ? 78 : 86}" font-family="Segoe UI" font-weight="bold" font-size="${big.length > 5 ? 24 : 38}" text-anchor="middle" fill="${st.fg}">${esc(big)}</text>`;
    if (symbol) body += paint(SYMBOL[symbol](72, 34), st.fg);
  } else if (symbol) body += paint(SYMBOL[symbol](72, lines.length > 1 ? 44 : 50), st.fg);
  const size = center ? 25 : lines.length > 1 ? 21 : 23;
  let y = center ? 72 - (lines.length - 1) * 14 + 8 : lines.length > 1 ? 100 : 117;
  for (const l of lines) { body += `<text x="72" y="${y}" font-family="Segoe UI" font-weight="bold" font-size="${size}" text-anchor="middle" fill="${st.fg}">${esc(l)}</text>`; y += 25; }
  return `<svg xmlns="http://www.w3.org/2000/svg" width="144" height="144" viewBox="0 0 144 144">` +
    `<rect width="144" height="144" fill="#000"/><rect x="6" y="6" width="132" height="132" rx="18" fill="${st.bg}"/>${border}${body}</svg>`;
}

/** Pravé spodní tlačítko je prázdné (mimo okna s volbami a výběr roku); levé spodní je ve Pracovně Výběr složek. */
const BLANK = new Set(["ok"]);
const SLOT = { prev: 0, mic: 1, next: 2, undo: 3, skip: 4, ok: 5 };
/** Text volby v okně rozdělí na řádky po nejvýš 10 znacích (nejvýš 3 řádky). */
function wrap(t) {
  const out = []; let cur = "";
  for (const w of String(t).split(/\s+/)) {
    if (cur && (cur + " " + w).length > 10) { out.push(cur); cur = w; } else cur = cur ? cur + " " + w : w;
  }
  if (cur) out.push(cur);
  return out.slice(0, 3).map(l => l.slice(0, 11)).join("\n");
}
const fmt = sec => `${Math.floor(sec / 60)}:${String(sec % 60).padStart(2, "0")}`;
/** Vzhled jednoho tlačítka podle stavu Fotokroniky (null = Fotokronika neběží → tlačítka v klidovém vzhledu). */
function look(action, s) {
  const work = s && s.open && s.view === "work", read = s && s.open && s.view === "read";
  const live = s && s.open;
  if (s && s.open && s.view === "dialog") {
    const opts = s.opts || [], idx = (opts.length === 2 ? [1, 4] : [0, 1, 2, 3, 4, 5]).indexOf(SLOT[action]), o = idx >= 0 ? opts[idx] : null;
    const tone = { green: "green", blue: "blue2", amber: "amber", red: "red", grey: "grey" }[o && o.c] || (o && o.k === "danger" ? "red" : "grey");
    return o ? { style: tone, symbol: SYMBOL[o.i] ? o.i : "keep", label: wrap(o.t).split("\n").slice(0, 2).join("\n") } : { style: "off", label: "" };
  }
  if (s && s.open && s.view === "pick") { // výběr roku / alba: šipky, Otevřít, Zpět
    const arrow = (flag, symbol, label) => ({ style: s[flag] ? "plain" : "off", symbol, label });
    switch (action) {
      case "prev": return arrow("left", "prev", "Vlevo");
      case "mic": return arrow("up", "up", "Nahoru");
      case "next": return arrow("right", "next", "Vpravo");
      case "skip": return arrow("down", "down", "Dolů");
      case "undo": // úplně nahoře Zpět nic nevrací → přepíná stránky z horního menu
        return s.back ? { style: "plain", symbol: "undo", label: "Zpět" }
          : s.tab ? (s.tabKey === "readingView" ? { style: "violet", symbol: "book", label: wrap(s.tab) }
            : s.tabKey === "workView" ? { style: "green", symbol: "pen", label: wrap(s.tab) }
            : { style: "blue2", symbol: "redo", label: wrap(s.tab) }) : { style: "off", symbol: "undo", label: "Zpět" };
      case "ok": return { style: s.open ? "mic" : "off", symbol: "ok", label: "Otevřít" };
    }
  }
  if (BLANK.has(action)) return { style: "blank", label: "" };
  const enabled = flag => !live || (s[flag] ?? false);
  switch (action) {
    case "prev": return { style: enabled("prev") && (work || read || !live) ? "plain" : "off", symbol: "prev", label: "Předchozí" };
    case "next":
      if (work && s.nocap && s.skip) return { style: "blue", symbol: "next", label: s.okLast ? "Bez popisku" : "Další\nbez popisku" };
      return { style: enabled("next") && (work || read || !live) ? "plain" : "off", symbol: "next", label: "Další" };
    case "undo": // ve Pracovně Výběr složek (2.20); jinde (Čtení) prázdné
      if (work) return { style: s.folders ? "blue2" : "off", symbol: "back", label: "Výběr\nsložek" };
      return { style: "blank", label: "" };
    case "skip":
      if (work && s.ai) return s.ai.t === "Upravuji…" ? { style: "wait", big: "Upravuji…", label: "" }
        : s.ai.done ? { style: "corrDone", symbol: "ok", label: "Korektura\nhotová" }
        : { style: s.ai.on ? "corr" : "off", symbol: "ai", label: s.ai.t.replace(/ /, "\n") };
      // fotka bez textu: Určit polohu (poloha se jinak zjistí sama, jakmile se začne diktovat)
      if (work && s.locating) return { style: "wait", big: "Hledám…", label: "" };
      return { style: !live || (work && s.locate) ? "ok" : "off", symbol: "pin", label: "Určit\npolohu" };
    case "ok": // pravé spodní tlačítko = Zjistit polohu
      if (work && s.locating) return { style: "wait", big: "Hledám…", label: "" };
      return { style: !live || (work && s.locate) ? "ok" : "off", symbol: "pin", label: "Zjistit\npolohu" };
    case "mic":
      if (work && s.mic === "rec") return { style: "rec", symbol: "dot", big: fmt(s.sec || 0), label: "Zastavit" };
      if (work && s.mic === "wait") return { style: "wait", big: "Přepisuji…", label: "" };
      return { style: !live || (work && s.mic === "ready") ? "mic" : "off", symbol: "mic", label: "Diktovat" };
  }
  return { style: "off", label: "?" };
}

/* ---------- Stream Deck ---------- */
const log = msg => console.log(new Date().toISOString().slice(11, 23) + " " + msg);
const contexts = new Map(); // context → akce (prev, mic, …)
const drawn = new Map(); // context → poslední SVG (posílá se jen změna)
let state = null;
const ws = new WebSocket("ws://127.0.0.1:" + arg("port"));
ws.onopen = () => { ws.send(JSON.stringify({ event: arg("registerEvent"), uuid: arg("pluginUUID") })); };
ws.onmessage = e => {
  let m; try { m = JSON.parse(e.data); } catch { return; }
  const action = m.action && m.action.startsWith(PREFIX) ? m.action.slice(PREFIX.length) : null;
  if (m.event === "willAppear" && action) { contexts.set(m.context, action); drawn.delete(m.context); draw(m.context); }
  else if (m.event === "willDisappear") { contexts.delete(m.context); drawn.delete(m.context); }
  else if (m.event === "keyDown" && action) press(action, m.context);
};
ws.onclose = () => process.exit(0);

function draw(ctx) {
  const svg = key(look(contexts.get(ctx), state));
  if (drawn.get(ctx) === svg || ws.readyState !== WebSocket.OPEN) return;
  drawn.set(ctx, svg);
  ws.send(JSON.stringify({ event: "setImage", context: ctx, payload: { image: "data:image/svg+xml;base64," + Buffer.from(svg).toString("base64"), target: 0 } }));
}
const drawAll = () => { for (const ctx of contexts.keys()) draw(ctx); };

function press(action, ctx) {
  if (BLANK.has(action) && !(state && state.open && (state.view === "dialog" || state.view === "pick"))) return;
  if (pipe && connected) { pipe.write(JSON.stringify({ cmd: action }) + "\n"); return; }
  // Fotokronika neběží → spustit ji (otevře se okno); příkaz se neprovede, aby se nic nestalo naslepo
  const exe = path.join(process.env.LOCALAPPDATA || "", "Fotoalbum.App", "Fotoalbum.exe");
  if (fs.existsSync(exe)) { spawn(exe, [], { detached: true, stdio: "ignore" }).unref(); }
  else ws.send(JSON.stringify({ event: "showAlert", context: ctx }));
}

/* ---------- spojení s Fotokronikou ---------- */
let pipe = null, connected = false;
function connect() {
  pipe = net.connect(PIPE);
  let buf = "";
  pipe.setEncoding("utf8");
  pipe.on("connect", () => { connected = true; log("spojeno s Fotokronikou"); });
  pipe.on("data", d => {
    buf += d;
    let i;
    while ((i = buf.indexOf("\n")) >= 0) {
      const line = buf.slice(0, i); buf = buf.slice(i + 1);
      try { state = JSON.parse(line); drawAll(); } catch (e) { log("chyba ve stavu: " + e.message); }
    }
  });
  pipe.on("error", () => { });
  pipe.on("close", () => {
    connected = false; pipe = null;
    if (state !== null) { state = null; drawAll(); }
    setTimeout(connect, 2000);
  });
}
connect();
