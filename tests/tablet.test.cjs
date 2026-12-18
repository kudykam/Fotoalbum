const { test } = require("node:test");
const assert = require("node:assert/strict");
const vm = require("node:vm");
const fs = require("node:fs");
const path = require("node:path");

function client(google = false) {
  const spoken = [], requests = [];
  const Fotokronika = {
    available: () => true, google: () => google, offline: () => !google, start() {},
    request(...args) { requests.push(args); }
  };
  const ctx = vm.createContext({
    window: { Fotokronika }, Fotokronika,
    performance, DOMException, setInterval() {}, clearInterval() {},
    localStorage: { getItem() { return null; } },
    S: { ai: { hasKey: false }, cur: { source: "manual" } }, R: {},
    renderAll() {}, appendDictation(text) { spoken.push(text); }
  });
  vm.runInContext(fs.readFileSync(path.join(__dirname, "../src/Fotoalbum.Server/ui/tablet.js"), "utf8"), ctx);
  return { ctx, spoken, requests };
}

test("Google na Androidu 8 má přednost i s klíčem AI a respektuje ruční volbu PC", () => {
  const { ctx } = client(true);
  ctx.S.ai.hasKey = true;
  assert.equal(vm.runInContext("useTabletSpeech()", ctx), true);
  assert.equal(ctx.tabletStart(null, ctx.S.cur), true);
  ctx.tabletSpoken("Výlet", "");
  ctx.localStorage.getItem = () => "pc";
  assert.equal(vm.runInContext("useTabletSpeech()", ctx), false);
});

test("Přepis v tabletu funguje i bez AI a pozdní odpověď nepřepíše další fotku", async () => {
  const { ctx, spoken } = client();
  assert.ok(vm.runInContext("useTabletSpeech()", ctx));
  ctx.tabletStart(null, ctx.S.cur);
  ctx.tabletSpoken("Hory", "");
  await ctx.R.queue;
  ctx.tabletStart(null, ctx.S.cur);
  ctx.S.cur = { source: "manual" };
  ctx.tabletSpoken("Les", "");
  assert.deepEqual(spoken, ["Hory"]);
  assert.equal(ctx.R.on, false);
});

test("Diktát k úvodu se připojí k textu a dokončí jednou", () => {
  const { ctx, spoken } = client();
  const results = [];
  ctx.tabletStart({ value: "Výlet", update() {}, finish(t) { results.push(t); } }, null);
  ctx.tabletSpoken("na hory", "");
  ctx.tabletSpoken("další", "");
  assert.deepEqual(results, ["Výlet na hory"]);
  assert.deepEqual(spoken, []);
});

test("Tablet přiřadí odpovědi podle požadavku a oznámí chybu ukládání", async () => {
  const { ctx, requests } = client();
  const save = ctx.tabletRequest("PUT", "/api/photo/caption", { caption: "Hory" });
  const state = ctx.tabletRequest("GET", "/api/state");
  ctx.tabletAnswer(requests[1][0], '{"host":"tablet"}', null);
  ctx.tabletAnswer(requests[0][0], null, "Chyba spojení");
  assert.equal((await state).host, "tablet");
  await assert.rejects(save, /Chyba spojení/);
});
