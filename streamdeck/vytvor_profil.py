"""Vytvoří profil Fotokronika pro Stream Deck (specifikace 2.16.1): ikony + soubor .streamDeckProfile.

Šest tlačítek 3 × 2, každé posílá jednu z kláves F13–F18; Fotokronika je zachytí globálně (GlobalKeys.cs).
Ikony mají stejné barvy a symboly jako tlačítka v Pracovně.

Spuštění (potřeba Python 3 + Pillow, ve Windows kvůli písmu Segoe UI):
    python streamdeck/vytvor_profil.py                 # Stream Deck Mini
    python streamdeck/vytvor_profil.py --model <kód>   # jiné zařízení (např. Stream Deck Mobile)
Kód zařízení je v %APPDATA%\\Elgato\\StreamDeck\\ProfilesV3\\*.sdProfile\\manifest.json („Device“ → „Model“),
Stream Deck Mobile má kód „VSD2/WiFi“. Formát profilu je V3 (Stream Deck 6.x a novější).
"""
import argparse
import io
import json
import re
import os
import uuid
import zipfile

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
MINI_MODEL = "20GAI9901"  # Stream Deck Mini (podle výchozího profilu Elgato)

# barvy z src/Fotoalbum.Server/ui/app.css
ACCENT, ACCENT_SOFT, INK, LINE, SURFACE, SIDE, SKIP = "#2b684b", "#d9eadf", "#17201c", "#c9d3cd", "#ffffff", "#e8eee9", "#8f9a94"

# (sloupec, řádek), soubor ikony, popisek, klávesa, styl
KEYS = [
    ((0, 0), "predchozi", "Předchozí", 13, "plain"),
    ((1, 0), "diktovat", "Diktovat", 14, "mic"),
    ((2, 0), "dalsi", "Další", 15, "plain"),
    ((0, 1), "zpet", "Zpět", 16, "plain"),
    ((1, 1), "bez-popisku", "Bez\npopisku", 17, "skip"),
    ((2, 1), "schvalit", "Schválit\na další", 18, "ok"),
]

STYLES = {  # pozadí, barva symbolu a textu, rámeček, čárkovaný
    "plain": (SURFACE, INK, LINE, False),
    "mic": (ACCENT, "#ffffff", ACCENT, False),
    "ok": (ACCENT_SOFT, ACCENT, ACCENT, False),
    "skip": (SIDE, "#38423d", SKIP, True),
}


def font(size):
    for name in ("segoeuib.ttf", "arialbd.ttf", "DejaVuSans-Bold.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            continue
    return ImageFont.load_default()


def symbol(d, kind, color, cx, cy):
    """Symboly podle SVG ikon v index.html, zjednodušené na 144 px."""
    w = 9
    if kind == "predchozi":
        d.line([(cx + 12, cy - 22), (cx - 12, cy), (cx + 12, cy + 22)], fill=color, width=w + 2, joint="curve")
    elif kind == "dalsi":
        d.line([(cx - 12, cy - 22), (cx + 12, cy), (cx - 12, cy + 22)], fill=color, width=w + 2, joint="curve")
    elif kind == "diktovat":
        d.rounded_rectangle([cx - 11, cy - 30, cx + 11, cy + 6], radius=11, outline=color, width=6)
        d.arc([cx - 22, cy - 18, cx + 22, cy + 18], start=0, end=180, fill=color, width=6)
        d.line([(cx, cy + 18), (cx, cy + 28)], fill=color, width=6)
    elif kind == "zpet":
        d.arc([cx - 18, cy - 14, cx + 22, cy + 26], start=270, end=90, fill=color, width=7)
        d.line([(cx + 2, cy - 14), (cx - 22, cy - 14)], fill=color, width=7)
        d.line([(cx - 10, cy - 27), (cx - 23, cy - 14), (cx - 10, cy - 1)], fill=color, width=7, joint="curve")
        d.line([(cx + 2, cy + 26), (cx - 6, cy + 26)], fill=color, width=7)
    elif kind == "bez-popisku":
        d.ellipse([cx - 26, cy - 26, cx + 26, cy + 26], outline=color, width=6)
        d.line([(cx - 13, cy), (cx + 13, cy)], fill=color, width=7)
    elif kind == "schvalit":
        d.line([(cx - 22, cy), (cx - 6, cy + 16), (cx + 24, cy - 18)], fill=color, width=w + 2, joint="curve")


def icon(name, label, style):
    bg, fg, border, dashed = STYLES[style]
    size, scale = 144, 4  # kreslí se 4× větší a zmenší se (vyhlazení)
    s = size * scale
    img = Image.new("RGB", (s, s), "#000000")
    d = ImageDraw.Draw(img)
    pad, r = 6 * scale, 18 * scale
    d.rounded_rectangle([pad, pad, s - pad, s - pad], radius=r, fill=bg)
    if dashed:
        dash = 10 * scale
        for x in range(pad + r, s - pad - r, dash * 2):
            d.line([(x, pad + 2 * scale), (x + dash, pad + 2 * scale)], fill=border, width=4 * scale)
            d.line([(x, s - pad - 2 * scale), (x + dash, s - pad - 2 * scale)], fill=border, width=4 * scale)
        for y in range(pad + r, s - pad - r, dash * 2):
            d.line([(pad + 2 * scale, y), (pad + 2 * scale, y + dash)], fill=border, width=4 * scale)
            d.line([(s - pad - 2 * scale, y), (s - pad - 2 * scale, y + dash)], fill=border, width=4 * scale)
    else:
        d.rounded_rectangle([pad, pad, s - pad, s - pad], radius=r, outline=border, width=4 * scale)
    lines = label.split("\n")
    sym_y = (50 if len(lines) == 1 else 44) * scale
    # symbol kreslený v měřítku 1:1 na menší vrstvu a zvětšený by byl hranatý – kreslíme rovnou ve velkém
    big = Image.new("RGBA", (size, size))
    symbol(ImageDraw.Draw(big), name, fg, size // 2, sym_y // scale)
    big = big.resize((s, s), Image.LANCZOS)
    img.paste(big, (0, 0), big)
    f = font(int((23 if len(lines) == 1 else 21) * scale))
    y = (96 if len(lines) == 1 else 82) * scale
    for line in lines:
        tw = d.textlength(line, font=f)
        d.text(((s - tw) / 2, y), line, font=f, fill=fg)
        y += 25 * scale
    return img.resize((size, size), Image.LANCZOS)


def hotkey(vk):
    empty = {"KeyCmd": False, "KeyCtrl": False, "KeyModifiers": 0, "KeyOption": False, "KeyShift": False,
             "NativeCode": 146, "QTKeyCode": 33554431, "VKeyCode": -1}
    key = dict(empty, NativeCode=vk, QTKeyCode=0x01000030 + (vk - 0x70), VKeyCode=vk)  # Qt::Key_F1 = 0x01000030
    return {"Coalesce": True, "Hotkeys": [key, empty, empty, empty]}


PLUGIN_UUID = "cz.fotokronika.streamdeck"
PLUGIN_VERSION = "1.0.0.0"
PLUGIN_DIR = os.path.join(HERE, "plugin", PLUGIN_UUID + ".sdPlugin")
ACTIONS = ["prev", "mic", "next", "undo", "skip", "ok"]  # pořadí jako KEYS; stejné názvy jako příkazy v GlobalKeys.cs
TOOLTIPS = ["Předchozí fotka", "Diktovat / zastavit (pak korektura)", "Další fotka", "Vrátit poslední krok",
            "Fotka bez popisku", "Schválit popisek a další fotka"]


def build_plugin(out):
    """Doplněk s živými tlačítky: obrázky + manifest do plugin/…sdPlugin a balíček .streamDeckPlugin."""
    imgs = os.path.join(PLUGIN_DIR, "imgs")
    os.makedirs(imgs, exist_ok=True)
    actions = []
    for ((_, _), name, label, _, style), action, tip in zip(KEYS, ACTIONS, TOOLTIPS):
        img = icon(name, label, style)
        img.save(os.path.join(imgs, f"{name}@2x.png"))
        img.resize((72, 72), Image.LANCZOS).save(os.path.join(imgs, f"{name}.png"))
        img.resize((40, 40), Image.LANCZOS).save(os.path.join(imgs, f"{name}-akce@2x.png"))
        img.resize((20, 20), Image.LANCZOS).save(os.path.join(imgs, f"{name}-akce.png"))
        actions.append({
            "UUID": f"{PLUGIN_UUID}.{action}", "Name": label.replace("\n", " "), "Tooltip": tip,
            "Icon": f"imgs/{name}-akce", "States": [{"Image": f"imgs/{name}", "ShowTitle": False}],
            "UserTitleEnabled": False, "SupportedInMultiActions": False, "Controllers": ["Keypad"],
        })
    logo = icon("schvalit", "Foto-\nkronika", "mic")
    for n, px in (("logo", 28), ("logo@2x", 56), ("kategorie", 28), ("kategorie@2x", 56)):
        logo.resize((px, px), Image.LANCZOS).save(os.path.join(imgs, f"{n}.png"))
    manifest = {
        "Name": "Fotokronika", "Version": PLUGIN_VERSION, "Author": "Fotokronika", "UUID": PLUGIN_UUID,
        "Description": "Živá tlačítka pro Pracovnu Fotokroniky: zašedlá šipka na kraji alba, nahrávání s časem.",
        "Icon": "imgs/logo", "Category": "Fotokronika", "CategoryIcon": "imgs/kategorie",
        "CodePath": "plugin.js", "SDKVersion": 2,
        "Software": {"MinimumVersion": "6.5"},
        "OS": [{"Platform": "windows", "MinimumVersion": "10"}],
        "Nodejs": {"Version": "24", "Debug": "disabled"},
        "Actions": actions,
    }
    with open(os.path.join(PLUGIN_DIR, "manifest.json"), "w", encoding="utf-8") as f:
        json.dump(manifest, f, ensure_ascii=False, indent=2)
    with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as z:
        for base, _, names in os.walk(PLUGIN_DIR):
            for n in sorted(names):
                full = os.path.join(base, n)
                z.write(full, os.path.relpath(full, os.path.dirname(PLUGIN_DIR)).replace(os.sep, "/"))
    print("Hotovo:", out)


def build(model, out, keys=False):
    """Profil 3 × 2. Výchozí: tlačítka doplňku (živá). keys=True: klávesy F13–F18 (funguje i bez doplňku)."""
    os.makedirs(os.path.join(HERE, "ikony"), exist_ok=True)
    seed = model + ("" if keys else "/plugin")
    profile_id = str(uuid.uuid5(uuid.NAMESPACE_URL, "fotokronika/streamdeck/" + seed)).upper()
    page_id = str(uuid.uuid5(uuid.NAMESPACE_URL, "fotokronika/streamdeck/page/" + seed))
    root = f"{profile_id}.sdProfile"
    page = f"{root}/Profiles/{page_id.upper()}"  # formát V3: složka = ID stránky
    actions, files = {}, {}
    for ((col, row), name, label, fkey, style), action in zip(KEYS, ACTIONS):
        png = io.BytesIO()
        img = icon(name, label, style)
        img.save(png, "PNG")
        img.save(os.path.join(HERE, "ikony", f"{name}.png"))
        files[f"{page}/Images/{name}.png"] = png.getvalue()
        common = {
            "ActionID": str(uuid.uuid5(uuid.NAMESPACE_URL, f"fotokronika/{seed}/{name}")),
            "LinkedTitle": True, "Resources": None, "State": 0,
            "States": [{"Image": f"Images/{name}.png", "ShowTitle": False, "Title": label.replace("\n", " ")}],
        }
        if not keys:  # vlastní obrázek v profilu by měl přednost před živým obrázkem z doplňku
            common["States"] = [{"ShowTitle": False}]
        if keys:
            actions[f"{col},{row}"] = dict(common, Name="Hotkey", Settings=hotkey(0x7C + (fkey - 13)),
                Plugin={"Name": "Activate a Key Command", "UUID": "com.elgato.streamdeck.system.hotkey", "Version": "1.0"},
                UUID="com.elgato.streamdeck.system.hotkey")
        else:
            actions[f"{col},{row}"] = dict(common, Name=label.replace("\n", " "), Settings={},
                Plugin={"Name": "Fotokronika", "UUID": PLUGIN_UUID, "Version": PLUGIN_VERSION},
                UUID=f"{PLUGIN_UUID}.{action}")
    files[f"{page}/manifest.json"] = json.dumps({"Controllers": [{"Actions": actions, "Type": "Keypad"}], "Icon": "", "Name": ""}, ensure_ascii=False).encode()
    files[f"{root}/manifest.json"] = json.dumps({
        "Device": {"Model": model, "UUID": ""},
        "Name": "Fotokronika (klávesy)" if keys else "Fotokronika",
        "Pages": {"Current": page_id, "Default": page_id, "Pages": [page_id]},
        "Version": "3.0",
    }, ensure_ascii=False).encode()
    with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as z:
        for path, data in files.items():
            z.writestr(path, data)
    print("Hotovo:", out)


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--model", default=MINI_MODEL, help="kód zařízení Stream Deck (výchozí Stream Deck Mini)")
    ap.add_argument("--klavesy", action="store_true", help="profil s klávesami F13–F18 místo doplňku (záloha)")
    a = ap.parse_args()
    suffix = ("" if a.model == MINI_MODEL else "-" + re.sub(r"[^A-Za-z0-9]+", "-", a.model)) + ("-klavesy" if a.klavesy else "")
    build(a.model, os.path.join(HERE, f"Fotokronika{suffix}.streamDeckProfile"), keys=a.klavesy)
    build_plugin(os.path.join(HERE, "Fotokronika.streamDeckPlugin"))
