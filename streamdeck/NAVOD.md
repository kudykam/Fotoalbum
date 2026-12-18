# Stream Deck pro Fotokroniku

Šest tlačítek (3 × 2) jako v Pracovně (specifikace 2.16.1). Tlačítka jsou **živá** (doplněk Fotokronika):
šipka na začátku/konci složky a nedostupná tlačítka zešednou, Diktovat při nahrávání zčervená a ukazuje čas.
Když Fotokronika neběží, stisk ji spustí. Záloha bez doplňku: profil „Fotokronika (klávesy)“ posílá klávesy F13–F18,
které Fotokronika zachytí kdekoli ve Windows.

| Tlačítko | Klávesa | Akce v Pracovně | Ve Čtení |
|---|---|---|---|
| ◀ Předchozí | F13 | předchozí fotka | předchozí stránka |
| 🎤 Diktovat | F14 | 1. stisk nahrává, 2. stisk zastaví a udělá korekturu | – |
| ▶ Další | F15 | další fotka | další stránka |
| ↶ Zpět | F16 | vrátí poslední akci | – |
| ⊖ Bez popisku | F17 | „Bez popisku – další fotka“ | – |
| ✓ Schválit a další | F18 | uloží a ukáže další fotku (při nahrávání nejdřív zastaví a udělá korekturu) | – |

Když je okno Fotokroniky zavřené (běží jen ikona u hodin), první stisk okno jen otevře.

## Nastavení (správce, jednou)

1. Nainstalovat program **Elgato Stream Deck** (`winget install Elgato.StreamDeck`).
2. **Doplněk:** dvakrát kliknout na `Fotokronika.streamDeckPlugin` a instalaci potvrdit.
3. **Stream Deck Mini:** dvakrát kliknout na `Fotokronika.streamDeckProfile` → Stream Deck profil naimportuje.
   V profilu nastavit „Fotokronika“ jako výchozí profil zařízení.
4. **Stream Deck Mobile (telefon):** v telefonu nainstalovat aplikaci *Stream Deck Mobile*, spárovat ji s programem
   v PC (QR kód). Pak dvakrát kliknout na `Fotokronika-VSD2-WiFi.streamDeckProfile` a v okně Stream Decku
   import potvrdit. Pro jiné zařízení se profil vytvoří s jeho kódem:
   `python streamdeck/vytvor_profil.py --model <kód>`. Kód je v
   `%APPDATA%\Elgato\StreamDeck\ProfilesV3\*.sdProfile\manifest.json` (Device → Model).

Profily s klávesami: `python streamdeck/vytvor_profil.py --klavesy` (soubory `*-klavesy.streamDeckProfile`).

Ikony (`ikony/`), profily i doplněk (`plugin/`, balíček `Fotokronika.streamDeckPlugin`) vytváří `vytvor_profil.py`
(Python 3 + Pillow). Barvy odpovídají tlačítkům v aplikaci. Doplněk kreslí tlačítka sám (`plugin.js`), proto
profil s doplňkem nesmí mít u tlačítek vlastní obrázek – ten by měl přednost.
