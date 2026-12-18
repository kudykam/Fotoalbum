"use strict";

const tv = { active: null, heartbeat: null, revision: 0, last: null };

function stopTv() {
  const id = tv.active;
  if ($("tvCancel")) $("modalHost").replaceChildren();
  tv.active = tv.last = null;
  ++tv.revision;
  clearInterval(tv.heartbeat);
  if (id && S.host === "tablet" && B.autoplay) {
    stopAutoplay();
    if ($("autoPlay")) { $("autoPlay").textContent = "Přehrávat samo"; $("autoPlay").classList.remove("playing"); }
  }
  if (id) api("POST", "/api/tv/session", { id, stop: true }, true).catch(() => {});
  if ($("tvButton")) $("tvButton").textContent = "Pustit na TV";
}
window.addEventListener("pagehide", stopTv);

async function chooseTv() {
  stopAutoplay();
  renderReader();
  const reader = B.reader;
  const revision = ++tv.revision;
  const cancel = '<button class="b" id="tvCancel" data-a="cancel">Zpět k albu</button>';
  const hint = '<p>Zapněte televizi a připojte ji ke stejné domácí síti jako počítač. Na Samsungu povolte AllShare.</p>';
  modal('<h3>Hledám televizi…</h3>' + hint + cancel, stopTv);
  let devices = [];
  try { devices = await api("POST", "/api/tv/find", {}); } catch { }
  if (revision !== tv.revision || B.reader !== reader || !$("tvCancel")) return;
  const buttons = devices.map(d => `<button class="b solid" data-a="${esc(d.id)}">${esc(d.name)} · ${esc(d.address)}</button>`).join("");
  modal((devices.length ? "<h3>Na které televizi chcete promítat?</h3><p>Vybraná televize uvidí fotky a popisky při listování.</p>"
    : "<h3>Televizi se nepodařilo najít</h3>" + hint +
      (S.host === "tablet" ? "<p>Pokud tablet podporuje zrcadlení, na TV vyberte Screen Mirroring a v tabletu zapněte sdílení obrazovky.</p>" :
      "<p>Pro zrcadlení vyberte na TV zdroj Screen Mirroring. Na podporovaném počítači stiskněte Windows + K, vyberte televizi a v albu zapněte celou obrazovku. Na TV bude vidět celá plocha počítače.</p>")) +
    '<div class="col">' + buttons + '<button class="b" data-a="again">Hledat znovu</button>' + cancel + '</div>', action => {
    if (action === "again") return chooseTv();
    if (reader !== B.reader || !devices.some(d => d.id === action)) return;
    tv.active = action;
    if (S.host === "tablet" && readerPhotos().length > 1)
      B.autoplay = setInterval(() => readerStep(1, true), 5000);
    tv.heartbeat = setInterval(() => api("POST", "/api/tv/session", { id: action, stop: false })
      .catch(() => { if (action === tv.active) stopTv(); }), 25000);
    renderReader();
  });
}

function composeSlide(img, angle, caption, heading) {
  const canvas = document.createElement("canvas");
  canvas.width = 1920;
  canvas.height = 1080;
  const c = canvas.getContext("2d");
  c.fillRect(0, 0, 1920, 1080);
  c.save();
  c.translate(960, 540);
  c.rotate(angle * Math.PI / 180);
  const w = img.naturalWidth, h = img.naturalHeight;
  const scale = angle % 180 ? Math.min(1080 / w, 1920 / h) : Math.min(1920 / w, 1080 / h);
  c.scale(scale, scale);
  c.drawImage(img, -w / 2, -h / 2);
  c.restore();
  c.textAlign = "center";
  c.font = "36px Segoe UI, sans-serif";
  if (heading) {
    const width = Math.min(1700, c.measureText(heading).width + 60);
    c.fillStyle = "rgba(0,0,0,.68)";
    c.fillRect(960 - width / 2, 36, width, 64);
    c.fillStyle = "white";
    c.fillText(heading, 960, 80, 1640);
  }
  if (caption) {
    c.font = "48px Georgia, serif";
    const lines = [];
    let line = "";
    for (const word of caption.trim().split(/\s+/)) {
      if (line && c.measureText(line + " " + word).width > 1640) {
        lines.push(line);
        line = "";
        if (lines.length === 6) { lines[5] += "…"; break; }
      }
      line += (line ? " " : "") + word;
    }
    if (line) lines.push(line);
    const y = 1010 - lines.length * 60;
    c.fillStyle = "rgba(0,0,0,.72)";
    c.fillRect(90, y - 18, 1740, lines.length * 60 + 36);
    c.fillStyle = "white";
    lines.forEach((text, i) => c.fillText(text, 960, y + 46 + i * 60, 1640));
  }
  return canvas.toDataURL("image/jpeg", .91).split(",")[1];
}

async function sendSlide(reader, image, caption, heading) {
  const id = tv.active;
  const key = JSON.stringify([image.path, image.rotation, caption, heading]);
  if (key === tv.last) return;
  tv.last = key;
  const revision = ++tv.revision;
  try {
    const img = new Image();
    img.src = reader.querySelector(".reader-page img").src;
    await img.decode();
    if (tv.revision !== revision) return;
    const jpeg = composeSlide(img, image.rotation || 0, caption, heading);
    await api("POST", "/api/tv/slide", { id, jpeg });
  } catch {
    if (tv.revision !== revision) return;
    stopTv();
    stopAutoplay();
    if (document.fullscreenElement) await document.exitFullscreen().catch(() => {});
    if (B.reader) renderReader();
    toast("Televize snímek nepřijala. Zkontrolujte připojení a povolení AllShare.", null, 9000);
  }
}
