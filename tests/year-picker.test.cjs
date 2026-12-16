// node --test tests/year-picker.test.cjs
const { test } = require("node:test");
const assert = require("node:assert/strict");
const vm = require("node:vm");
const fs = require("node:fs");
const path = require("node:path");

const {groupYears, yearScope, donePercent, bestPercent} = vm.runInNewContext(
  fs.readFileSync(path.join(__dirname, "../src/Fotoalbum.Server/ui/years.js"), "utf8") + "\n({groupYears,yearScope,donePercent,bestPercent})",
  { folderOf: p => p.substring(0, p.lastIndexOf("/")) }
);

function folder(path, dates = [], children = [], handled = 0) {
  return { path, name:path.split("/").at(-1), children,
    years:dates.map(year => ({year, count:1, handled, cover:path + "/foto.jpg", rotation:0})) };
}

test("Skutečná hierarchie se ignoruje: složky s fotkami jsou ploše pod rokem", () => {
  const wrapper = folder("2012 současnost OneDrive", [], [
    folder("2012 současnost OneDrive/2018", [], [folder("2012 současnost OneDrive/2018/jaro", ["2018"]), folder("2012 současnost OneDrive/2018/léto", ["2018"])]),
    folder("2012 současnost OneDrive/2019", [], [folder("2012 současnost OneDrive/2019/podzim", ["2019"])]),
  ]);
  const years = groupYears(folder("", [], [wrapper]));
  assert.deepEqual([...years.keys()].sort(), ["2018","2019"]);
  assert.deepEqual([...years.get("2018").albums.values()].map(a => a.name).sort(), ["jaro","léto"]);
  assert.deepEqual([...years.get("2019").albums.values()].map(a => a.name), ["podzim"]);
  assert.equal(years.get("2018").vacation, false);
});

test("Dovolená má značku u roku, alba i podsložek", () => {
  const trip = folder("Cesty/Turecko", ["2019"], [folder("Cesty/Turecko/Pláž", ["2019"])]);
  trip.kind = "dovolena";
  const years = groupYears(folder("", [], [folder("Cesty", [], [trip]), folder("Cesty/léto", ["2019"])]));
  const row = years.get("2019");
  assert.equal(row.vacation, true);
  assert.equal(row.albums.get(trip.path).vacation, true);
  assert.ok([...row.albums.get(trip.path).parts.values()].every(p => p.vacation));
  assert.equal(row.albums.get("Cesty/léto")?.vacation, false);
});

test("Rok z data má přednost. Fotky bez roku jsou dostupné i v kořeni", () => {
  const root = folder("", [""], [folder("Léto 2015",["","2015","2016"])]);
  const years = groupYears(root);
  assert.equal(years.get("").count,1);
  assert.equal(years.get("2015").count,2);
  assert.equal(years.get("2016").count,1);
  const scope = yearScope("2015", [...years.get("2015").albums.get("Léto 2015").parts.values()]);
  const photos = [{path:"Léto 2015/1.jpg"}, {path:"Léto 2015/2.jpg",date:"2016-01-02"},
    {path:"Léto 2015/3.jpg",date:"2015-01-02"}, {path:"jiná/4.jpg",date:"2015-01-02"}];
  assert.deepEqual(scope(photos), [photos[0],photos[2]]);
  photos[0].date = "2016-01-03";
  assert.deepEqual(scope(photos), [photos[0],photos[2]]);
});

test("Dovolená zůstane pohromadě i s datovanými podsložkami", () => {
  const album = folder("Cesty/Kréta", [], [folder("Cesty/Kréta/2012", [""])]);
  album.kind = "dovolena";
  const years = groupYears(folder("", [], [folder("Cesty", [], [album])]));
  assert.equal(years.get("2012").albums.get(album.path).name,"Kréta");
});

test("Procento hotových: album je součet částí, rok ukazuje nejlepší album, neúplné se zaokrouhlí dolů", () => {
  const trip = folder("Cesty/Kréta", ["2019"], [folder("Cesty/Kréta/Pláž", ["2019"], [], 1)], 0);
  trip.kind = "dovolena";
  const root = folder("", [], [folder("Cesty", [], [trip]), folder("léto", ["2019"], [], 1)]);
  const row = groupYears(root).get("2019");
  assert.equal(donePercent(row.albums.get(trip.path)), 50);
  assert.equal(donePercent(row.albums.get("léto")), 100);
  assert.equal(bestPercent(row), 100);
  assert.equal(donePercent({count:1000, handled:996}), 99);
  assert.equal(donePercent({count:0, handled:0}), 0);
});
