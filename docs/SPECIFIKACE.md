# Fotokronika (dříve Fotoalbum) – specifikace (verze 0.1, návrh)

> Stav: **plánování**. Dokument shrnuje dosud odsouhlasené zadání. Změna požadavku se nejdřív zapíše sem, teprve potom do kódu.

## 1. Účel

Aplikace pro Windows, ve které si děda prochází tisíce vlastních digitálních fotografií (JPG), diktuje k nim popisky a s pomocí AI z nich vytváří hezká alba s čitelnými, poutavými popisky ve stylu **neosobního cestopisu**. Výsledný popisek se ukládá přímo do metadat fotografie.

Hlavní uživatel je senior → **velká písmena, velká tlačítka s ikonou i textem, minimum dialogů, nic nevratného**.

## 2. Obrazovky

### 2.1 Knihovna (hlavní stránka) – *zrušena jako samostatná obrazovka 13. 11. 2026, viz 2.13*
- Dlaždice alb: titulní fotka, název, období, postup („86 % popsáno“).
- Album = složka ve stromu fotek.
- Řazení podle **data** nebo **názvu**; vyhledávání v popiscích – i **hlasem** (viz 2.11).
- Album může mít **úvodní text** (diktuje se a vylepšuje stejně jako popisky).
- Nahoře velké tlačítko **„Pokračovat: Afrika 1998 › Keňa, fotka 214 z 500“** – jedním stiskem otevře Pracovnu přesně tam, kde se minule skončilo (i když to bylo na jiném zařízení). Viz 2.5.

### 2.2 Pracovna (popisování)
Cílový monitor: 21″, 1920×1080. **Schváleno: popisek a ovládání jsou VEDLE fotky (vpravo)** – fotky 3:2 / 4:3 tak využijí výšku obrazovky a nevzniká prázdná plocha po stranách.

```
┌──────────────┬───────────────────────────────────────────────────────────┐
│ Strom složek │ pás miniatur ◀ ▢ ▢ ▣ ▢ ▢ ▢ ▢ ▶            Fotka 214 z 500 │
│ (lze sbalit) │ ┌────────────────────────────────────┐ ┌────────────────┐ │
│              │ │                                    │ │ starý popisek? │ │
│              │ │                                    │ ├─ Popisek ──────┤ │
│              │ │◀          VELKÁ FOTKA             ▶│ │ (vysoké pole,  │ │
│              │ │                                    │ │  natáhne se)   │ │
│              │ │                                    │ ├────────────────┤ │
│              │ │                                    │ │ [🎤 DIKTOVAT ] │ │
│              │ │                                    │ │ [✨ Vylepšit ] │ │
│ Filtry       │ │                                    │ │ [◀ Předch][Další ▶]│
│              │ └────────────────────────────────────┘ │ [↶ Zpět][↷ Znovu]│ │
│              │                                        │ [Smazat][⋯ Více] │ │
└──────────────┴────────────────────────────────────────┴──────────────────┘
```

- *(Do verze 0.3 – nahrazeno rozložením 2.10.)* Pravý panel: upozornění na starý vepsaný popisek → pole popisku (vyplní volnou výšku) → **Diktovat** (největší tlačítko, přes celou šířku) → **Vylepšit text** → Předchozí / Další → Zpět / Znovu → Smazat popisek / Více.
- Na okrajích fotky velké poloprůhledné šipky ◀ ▶ pro předchozí / další fotku.
- Okno aplikace využívá celou šířku monitoru.
- Varianta „popisek pod fotkou“ zůstane jen jako volba v nastavení (pro jiný poměr stran monitoru), výchozí je vedle.
- Miniatury mají značku stavu (viz 2.5).
- Filtry: „jen nepopsané“, „skrýt běžné fotky“.
- Otočení fotky ↻ (v menu ⋯).
- Maketa (Knihovna, Pracovna, Čtení, náhled tabletu): https://claude.ai/artifact/WzmcgPRpu6q2vw9fHcCVfy (soukromý odkaz) a kopie v repozitáři `docs/maketa/fotoalbum-maketa.html` (otevřít v prohlížeči; ukázková data).

### 2.3 Čtecí režim
Dvě rovnocenné varianty vzhledu, přepínač **„Vzhled: Kniha / Fotka přes celou plochu“** (volba se pamatuje):

1. **Kniha** – otevřená dvoustrana: vlevo fotka v bílém rámečku, vpravo datum, popisek knižním písmem, název alba a číslo strany. Úvodní strana s titulní fotkou, názvem, obdobím a úvodním textem alba.
2. **Fotka přes celou plochu** – fotka vyplní celou plochu (černé pozadí, poměr stran zachován), popisek je dole v **poloprůhledném obdélníku** (rozmazané pozadí, světlé knižní písmo; nahoře datum, album, číslo strany). Tlačítko **Skrýt / Ukázat popisek** a **Celá obrazovka** (bez lišt aplikace; ukončení tlačítkem nebo Esc). Úvodní strana: titulní fotka + název a úvodní text v obdélníku.

Společné pro obě varianty:
- Listování velkými šipkami, klepnutím na levou/pravou polovinu, klávesami ← → a mezerníkem.
- **Přehrávat samo** (otočení po ~5 s), **Jen fotky s popiskem** (výchozí zapnuto).
- **Pustit na televizi** (viz 2.3.1) – TV ukazuje stejnou stránku; pro TV se snímek skládá ve variantě „fotka přes celou plochu“.
- PDF / fotokniha zatím **mimo rozsah**.

### 2.3.1 Promítání na televizi (plánováno)
TV: **Samsung UE46F5400** (rok 2013, platforma před Tizenem). **Ověřeno: TV má „Screen Mirroring“ i AllShare (DLNA).** **Bez instalace aplikace do TV a bez převodu do MP4** – obraz se posílá živě z tabletu nebo PC po domácí Wi-Fi.

- **Hlavní cesta – „Pustit na televizi“ přes DLNA:** TV funguje jako DLNA přehrávač (Samsung AllShare). Snímky TV posílá **PC aplikace**; ovládat (listovat) jde z PC i z tabletu. PC TV najde v síti a posílá jí jednotlivé „snímky“: fotka + popisek pěkným písmem, složené v rozlišení 1920×1080 (originály se nemění, snímek je dočasný). Děda listuje na tabletu, TV ukazuje. Volitelně automatické přehrávání.
- **Druhá rovnocenná cesta – zrcadlení obrazovky (Screen Mirroring / Miracast)** z tabletu s Androidem (tablet bude Android) (u Samsung Galaxy Tab funkce Smart View). Na TV se zobrazí čtecí režim přesně jako na tabletu. iPad tuto TV zrcadlit neumí (AirPlay TV z roku 2013 nepodporuje).
- Obě cesty vyžadují, aby tablet / PC a TV byly ve **stejné domácí Wi-Fi**. Nic se neposílá do cloudu.
- **Ověřit na skutečné TV:** v menu Zdroj → „Screen Mirroring“ a v nastavení sítě „AllShare / Nastavení AllShare“ – podpora DLNA přehrávání. Jakmile bude k dispozici, otestovat prototypem.

### 2.3.2 Fotoalbum jako DLNA server pro televizi (zadáno 16. 12. 2026, implementace)
Fotoalbum na PC se v domácí síti ohlásí jako **DLNA/UPnP mediální server**; TV (Samsung UE46F5400, AllShare) ho najde mezi zdroji a děda listuje **jen dálkovým ovladačem TV** – bez tabletu.

- **Popisky:** prohlížeč fotek v TV popisky z EXIF nezobrazuje (nanejvýš název položky po stisku Info). Proto server posílá **hotové snímky 1920×1080 s vykresleným popiskem** – stejný vzhled jako čtecí varianta „fotka přes celou plochu“ (poloprůhledný obdélník dole, velké písmo, datum). Originály se nemění; snímky se tvoří na požádání a ukládají do mezipaměti (při změně popisku se obnoví).
- **Struktura na TV:** „Fotoalbum (PC dědy)“ → alba podle složek (např. „2026 léto“, „Afrika 1998 · Keňa“) → fotky podle data pořízení; volitelně složka „Naposledy přidané“. Výběr, zda ukazovat všechny fotky, nebo jen s popiskem – **k rozhodnutí**.
- **Videa** z karty (MP4) zpřístupnit beze změny; podporu MTS ověřit na TV.
- **Technika:** SSDP (UDP 1900) + popis zařízení + ContentDirectory/ConnectionManager (SOAP), HTTP s hlavičkami DLNA (profil JPEG_LRG); běží ve stejném programu jako Fotoalbum (ikona u hodin). Fotky ze stejného vykreslování jako „Pustit na televizi“ (2.3.1) – oba způsoby mohou existovat vedle sebe.
- **Upřesnění 16. 12. 2026 (na přání uživatele):** přehrávání má jít spustit **bez ovládání počítače** – PC jen běží, vše se ovládá na TV (AllShare / Smart Hub → Fotoalbum). Rozhodnuto takto:
  - **Zapnuto výchozí** (nastavení `TvServer` v `settings.json`, hodnota `false` ho vypne). Server běží jen když běží program (ikona u hodin). Při prvním spuštění Windows jednou zobrazí dotaz Firewallu (potvrdí správce).
  - **Začátek na TV stejný jako v programu – podle roků:** kořen = **„▶ Pokračovat: <album>“** (je-li co) a pak **roky** (nejnovější první, „Bez roku“ poslední) → **alba** (chronologicky) → **fotky** podle data. Rok fotky = datum pořízení, jinak rok v názvu složky; album = dovolená (obalová složka označená jako dovolená), jinak složka (stejná pravidla jako výběr roků, 2.17). Jména obsahují počet fotek. Ukazují se **všechny fotky** (kromě označených ke smazání), ty s popiskem mají popisek ve snímku.
  - **Pokračovat tam, kde jsem skončil:** při zobrazení fotky na TV si program zapamatuje poslední zobrazenou fotku (soubor `tv-pozice.json` v datech programu, nezávisle na pozici v Pracovně). Složka „Pokračovat“ pak obsahuje fotky téhož alba **od této fotky dál** (po konci pokračuje od začátku alba), takže stačí ji otevřít a pustit prezentaci.
  - **Snímek na TV:** 1920×1080, fotka celá na černém pozadí, nahoře datum, dole popisek (pruh, serifové písmo, nejvýš 6 řádků) – stejný vzhled jako při „Pustit na televizi“; vykresluje PC (SkiaSharp), snímky se drží krátce v paměti. Názvy fotek na TV jsou číslované („012 · 5. 7. 2019 …“), aby zůstalo pořadí.
  - **Technika:** SSDP (UDP 1900, odpovědi na M-SEARCH + pravidelné NOTIFY), HTTP na vlastním portu (jen z domácí sítě), ContentDirectory (Browse, stránkování) a ConnectionManager. Katalog se obnovuje nejdéle po 45 s. TV nikdy nedostane cestu k souboru – jen neprůhledná čísla (hash cesty).
  - **Ověřit na skutečné TV:** řazení názvů, spuštění prezentace a rychlost listování (Samsung UE46F5400).
- **Bezpečnost:** jen domácí síť, jen čtení, žádné změny ani mazání; při prvním spuštění jednorázové povolení ve Firewallu Windows (potvrdí správce).
- **Podmínka:** PC musí běžet (Fotoalbum je u hodin).
- Ověřit až na skutečné TV (zobrazení, rychlost listování, prezentace).

### 2.4 Nastavení (jen pro správce)
- Kořenová složka s fotkami, AI služby a klíče, styl popisků, slovníček jmen a míst.
- Pro dědu skryté (heslo / klávesová zkratka).

### 2.5 Velké složky (stovky fotek) a pokračování
Jedna dovolená může mít **500 a více fotek** a **ne každá potřebuje popisek**.

**Stavy fotky** (barva a značka na miniatuře):

| Stav | Význam | Značka |
|---|---|---|
| Nepopsaná | zatím nikdo neřešil | bez značky |
| Rozepsaná | je diktát, ale ne hotový popisek | ✎ oranžová |
| Popsaná | hotový popisek | ✓ zelená |
| **Bez popisku** | záměrně přeskočena, popisek nepotřebuje | – šedá |
| Ke smazání | označena, smaže se při zavření | ✕ červená |

- Tlačítko / akce **„Bez popisku“** (v menu ⋯ i klávesou) – fotka se počítá jako vyřízená a přeskočí se.
- **Postup složky** = (popsané + bez popisku) / celkem, např. „Vyřízeno 214 z 500“.
- **„Další nepopsaná“** – skok na nejbližší fotku, která ještě nic nemá (přeskočí popsané i „bez popisku“).
- **Pruh postupu** pod pásem miniatur: tenký barevný pruh celé složky (zelená/oranžová/šedá/prázdná), kliknutím se skočí na dané místo – v 500 fotkách je hned vidět, kde je hotovo a kde ne.
- **Přehled složky** (mřížka velkých miniatur se stavy) pro rychlé procházení, výběr i hromadné „bez popisku“.
- **Pokračování:** aplikace si pro každou složku pamatuje poslední fotku a globálně poslední složku. Po otevření složky se pokračuje na posledním místě (první fotka jen u nové složky). Poslední místo je součástí sdílených dat, takže jde pokračovat i na jiném zařízení.
- Čtecí režim ve výchozím stavu ukazuje jen fotky s popiskem.

### 2.6 Kopírování fotek z karty (součást aplikace)
**Není to samostatný program** – je to součást Fotoalba. Fotoalbum proto běží na pozadí jako ikona u hodin a spouští se s Windows (stejně to bude potřeba pro tablet):
- „Zavřít program“ v okně zavře jen okno (předtím souhrn mazání a uložení); Fotoalbum dál hlídá kartu. Úplné ukončení: menu ikony → „Ukončit Fotoalbum“.
- Nové spuštění Fotoalba (ikona na ploše), dvojklik na ikonu u hodin = otevře okno.
- Menu ikony: Otevřít Fotoalbum, Zkopírovat fotky z karty, Spouštět s Windows, Ukončit.

- **Poznání karty:** disk, který má v kořeni složku `DCIM` a v ní podsložky podle standardu DCF (3 číslice + 5 znaků), např. **`100_PANA`, `101_PANA`** (Panasonic), `100CANON`, `100NIKON`, `100MSDCF` (Sony). Běžný USB disk bez této struktury se ignoruje.
- **Spuštění:** automaticky po zasunutí karty (zpráva Windows o novém disku), při startu počítače se zkontrolují už zasunuté karty; ručně z menu ikony.
- **Co se kopíruje:** fotky JPG a **videa** (MP4, MOV, MTS/M2TS, AVI…), která ještě nejsou v počítači. Videa se hledají v `DCIM/…` a ve složkách `PRIVATE/AVCHD/BDMV/STREAM` (AVCHD, Panasonic/Sony) a `PRIVATE/M4ROOT/CLIP` (Sony) – jen na kartě, která má i DCIM. Ve Fotoalbu (Pracovna) se zatím zobrazují jen fotky. Duplicita se pozná podle **názvu souboru + data a času pořízení** (EXIF u fotek, datum vytvoření u videí; bez data podle velikosti) – funguje i u fotek, ke kterým už byl doplněn popisek. Fotky jednou zkopírované se podruhé nekopírují, ani když je uživatel v PC smazal (evidence `import.db`).
- **Kam:** do složky s fotkami, podsložka **„rok období“** podle data pořízení: jaro (3–5), léto (6–8), podzim (9–11), zima (12–2); např. „2026 léto“. **Zima nese rok, ve kterém začala:** prosinec 2026, leden a únor 2027 → „2026 zima“ (fotky jdou za sebou podle času; složky „2026 jaro / léto / podzim / zima“ se tak i abecedně řadí chronologicky).
- **Karta se nemění** – fotky se kopírují, nic se z ní nemaže. Kopie se ověří (velikost), zachová se datum souboru. Jiná fotka se stejným názvem dostane název `P1000001 (2).JPG`.
- **Bez interakce:** malé okno vpravo dole ukazuje průběh („45 z 312 · P1000045.JPG do složky „2026 léto““), tlačítko Zastavit. Po dokončení „Hotovo – zkopírováno N fotek … Kartu můžete vyjmout.“, okno se samo zavře po 30 s; při chybě zůstane otevřené.
- Zapnutí/vypnutí v nastavení Fotoalba (Ctrl+Alt+S); záznam o kopírování v `%LOCALAPPDATA%\Fotoalbum\import.log`.
- Karta se vkládá do **čtečky karet** (disk s písmenem). Fotoaparát připojený kabelem v režimu MTP se nepodporuje; RAW soubory se nekopírují.

### 2.7 Úpravy po prvním testu ve Windows (schváleno 12. 11. 2026)
Mají přednost před starším textem této specifikace, kde se liší.

**Ikona:** vlastní moderní ikona, motiv **fotka v rámečku s perem** (popisování), barvy aplikace (tmavě zelená + světlá). Platí pro okno, lištu, plochu i ikonu u hodin.

**Druh složky – „Dovolená“ / běžné:**
- Druh se nastavuje **jen celé složce**, ne jednotlivým fotkám (z menu Více mizí „Označit jako cestovní/běžnou“).
- Štítek ve stromu i přepínači se jmenuje **„Dovolená“**; běžné složky **štítek nemají**.
- **Výchozí druh je běžná** (i pro složky vytvořené kopírováním z karty, např. „2026 léto“); dovolenou označí uživatel.
- Složka dovolené je na stejné úrovni jako sezónní složky, např. „2025 Turecko“ vedle „2025 léto“.
- Filtr **„Ukázat jen dovolené“** schová ve stromu běžné složky; uvnitř složky se podle druhu nefiltruje.
- *Smíšená karta* (běžné fotky → dovolená → běžné): zatím se nepředpokládá. Návrh řešení na později: v Pracovně „Přesunout vybrané fotky do nové dovolené“ (rozsah od–do → nová složka např. „2025 Turecko“, označená jako Dovolená).

**Ukládání a Zpět:**
- Psaní se **neukládá průběžně** a jednotlivá slova nejsou kroky historie. Popisek se uloží **při kliknutí na jakékoli jiné tlačítko** (Další, Předchozí, jiná fotka/složka, Bez popisku, zavření…).
- **Zpět / Znovu** vrací celé akce: přechod na jinou fotku, uložený popisek (celý text najednou), Bez popisku, otočení, označení ke smazání, přepsání textu AI korekturou (etapa 2).
  Příklad: napíšu text → Další → *Zpět* vrátí na předchozí fotku → *Zpět* smaže celý napsaný text.
- Historie platí **jen do zavření okna** a **jen v rámci aktuální složky** (nejde přes jinou složku).

**Tlačítko „Bez popisku“:**
- Je **trvale vidět** mezi hlavními tlačítky (ne ve Více); klik fotku označí a **hned přejde na další**.
- Má-li fotka popisek, nejdřív se zeptá (ochrana před omylem).
- Tlačítka rozmístit s dostatečnými mezerami, aby se omylem nekliklo na sousední.

**Smazat popisek:** tlačítko je přímo v rámečku s popiskem.

**Označení ke smazání** (zůstává ve Více):
- Po označení se **hned přejde na další fotku**.
- Na označené fotce je jen **klidný nápis přes fotku** „Bude smazána při zavření“ a malý odkaz „vrátit“ – nesmí vypadat jako dialog, který čeká na kliknutí.

**Souhrn při zavření:** místo názvů souborů **malé náhledy** fotek ke smazání a **název alba** u každé.

**Název fotky (nadpis):**
- Windows zobrazuje popisek v polích *Název* i *Předmět* (čte stejné pole). Nově:
  - **Název** = krátký nadpis (např. „Západ slunce nad Masai Marou“) – vytvoří AI při korektuře; u ručního textu první věta. Zápis: XMP `dc:title`, `XPTitle`.
  - **Předmět / Komentáře / popis** = celý popisek (XMP `dc:description`, IPTC `Caption-Abstract`, EXIF `ImageDescription`, `XPSubject`, `XPComment`).
- Ve Fotoalbu se nadpis zobrazuje **v záhlaví fotky místo názvu souboru JPG**, jakmile existuje.
- Pozor na limit IPTC (~2000 bajtů ≈ 1000 znaků s diakritikou); delší text zůstává celý v XMP.

**Korektura (etapa 2):**
- Odchod z fotky s napsaným/nadiktovaným textem bez korektury → dotaz „Odejít bez korektury?“ – **vždy** (i u běžných fotek, bez volby „neptat se“).
- Fotka s ponechaným ručním textem dostane **vlastní značku „jen ruční text“** (miniatura i pruh postupu); je to povolený stav.

**Schválit a další fotka (12. 11. 2026):**
- „Schválit a další fotka“ uloží text tak, jak je (i bez korektury – je to vědomá volba, proto se **neptá** „Odejít bez korektury?“; ruční text dostane značku ✍) a ukáže další fotku. Na poslední fotce jen uloží.
- Korekturu lze stisknout i během nahrávání – nahrávání se samo zastaví a text se rovnou upraví.
- *(Vyzkoušené vyskakovací okno pro diktování se neosvědčilo – nahrazeno rozložením 2.10.)*

**Servisní složky ve složce s fotkami** (ve stromu se nezobrazují):
- databáze a zálohy: **„Fotokronika – databáze (nemazat)“** (dříve `_fotoalbum`, „Fotoalbum – …“, „Fotokronikář – …“; přejmenuje se sama),
- originály před odstraněním vepsaného textu (etapa 4): **„Fotokronika – originály (nemazat)“** (dříve `_originaly`).

**Ověřeno uživatelem:** zápis popisků do fotek (ExifTool OK), ikona u hodin, kopírování z karty, ostatní funkce etapy 1.

**Stav:** implementováno (kromě bodů pro etapu 2 – korektura, značka „jen ruční text“, nadpis od AI). Nadpis je zatím první věta popisku. Rozepsaný text se pro případ nečekaného zavření drží v okně aplikace (neukládá se do fotky ani do historie) a po dalším otevření se nabídne.

### 2.9 Název aplikace (12. 11. 2026)
- Aplikace se jmenuje **Fotokronika** (vystihuje hlavní funkci: z fotek s popisky vzniká kronika). Krátce se jmenovala „Fotokronikář“ – název s „ř“ dělal potíže nástroji na aktualizace, proto od verze 0.4 „Fotokronika“.
- Přejmenované je vše, co vidí uživatel (okno, ikona u hodin, zástupce, instalátor, nápisy, servisní složka „Fotokronika – databáze (nemazat)“ – starší „Fotoalbum – …“ a „Fotokronikář – …“ se přejmenují samy).
- Vnitřní názvy zůstávají (repozitář, projekty, `Fotoalbum.exe`, data v `%LOCALAPPDATA%\Fotoalbum`, identifikátor aktualizací `Fotoalbum.App`), aby aktualizace a data fungovaly bez přeinstalace.

### 2.10 Rozložení Pracovny v2 (schváleno 12. 11. 2026, verze 0.4)
- **Bez vyskakovacích oken pro diktování.** Rozložení: vlevo strom složek, uprostřed velká fotka a **pod ní široké pole popisku**, vpravo **svislý pás miniatur**.
- Pole popisku pod fotkou (přes celou šířku fotky, vejde se 4–6 řádků):
  - nahoře stav popisku (Popisek / Rozepsáno / Jen ruční text…), při diktování červené „● Diktujete 0:24“, Uloženo, Původní text, Smazat text;
  - vpravo od textu: **Diktovat** (při nahrávání červené „Zastavit 0:24“, po korektuře „Diktovat úpravu“), **Korektura** („Upravit znovu“ / „Použít úpravu“), **Schválit a další fotka**;
  - pod textem menší tlačítka: Předchozí, Další, Bez popisku – další fotka, Zpět, Znovu, Více (když se nevejdou, ukážou se jen ikony).
  - Při diktování má pole červený rámeček a text se posouvá, aby bylo vidět poslední větu; text lze kdykoli opravit ručně.
- Svislý pás miniatur: nahoře „Fotka 5 z 486 · vyřízeno …“ a barevný pruh postupu (klepnutím skok), dole „Další nepopsaná“.
- Písmo je menší než ve verzi 0.3 (test na 15" notebooku); **velikost písma** jde nastavit v Nastavení (⚙): 80–140 %, po 10 %, ukládá se v počítači (zvětší i tlačítka).
- Náhled: `docs/maketa/pracovna-v2.html`.
- **Nastavitelná šířka panelů:** levý panel (složky) i pravý panel (miniatury) půjde **rozšířit / zúžit myší** tažením za okraj (široký, dobře viditelný úchyt). Miniatury vpravo se se šířkou panelu **zvětší**. Zvolené šířky se pamatují v počítači; dvojklik na úchyt vrátí výchozí šířku.
- **Čitelný strom při hlubokém vnoření:** v úzkém panelu se název složky láme po písmenech („tem / p“) a štítek „Dovolená“ s počtem mu bere místo; při mnoha úrovních podsložek by strom byl nečitelný. Řešení:
  - název složky se **nikdy nedělí uprostřed slova**; když se nevejde, zkrátí se „…“ a celý se ukáže v bublině po najetí myší (a vždy celý v záhlaví fotky / nad miniaturami),
  - **menší odsazení** každé úrovně (cca 12 px) a tenké svislé vodicí čáry, aby bylo vidět, co pod co patří,
  - štítek „Dovolená“ jen jako **malá ikona** (např. ☀/✈) a počet fotek menším písmem; obojí se při nedostatku místa schová dřív než název,
  - u hluboké cesty **drobečková navigace** nad stromem („Pictures › 2025 › Keňa › Masai Mara“) a sbalení vzdálených větví – rozbalená zůstává jen cesta k aktuální složce,
  - spolu s rozšiřováním panelu myší (viz výše) si děda může strom rozšířit.
- **Ovládání v záhlaví:** tlačítka **Zpět**, **Znovu** a **Více** se přesunou z řady pod popiskem **úplně nahoru doleva do záhlaví** (hned za název aplikace); **verze programu** (a upozornění na aktualizaci) se přesune **v záhlaví doprava** (vedle ⚙ a „Zavřít program“). V řadě pod popiskem zůstane Předchozí, Další a Bez popisku – další fotka.

### 2.11 Hlavní obrazovka čtení a hlasové vyhledávání
**Hlavní obrazovka čtecího režimu:**
- Výchozí zobrazení: **jen dovolené** (složky se štítkem „Dovolená“) jako **velké dlaždice s titulní fotkou**, názvem a obdobím. Běžné fotky jde zobrazit přepínačem „Ukázat i běžné fotky“.
- **Vlevo zůstává stromová struktura složek** (stejná jako v Pracovně); klepnutí na složku ukáže její dlaždice / fotky.
- **V záhlaví vyhledávací pole s mikrofonem** 🎤 – hledat jde psaním i diktováním. Podle výsledku se dlaždice a fotky **hned vyfiltrují**; křížkem ✕ se filtr zruší a vrátí se výchozí zobrazení.

**Vyhledávání (psaním i hlasem):**
- Hledá se v **názvech složek/alb, nadpisech, popiscích a úvodních textech alb**, i v datech (rok, roční období).
- Diktát se přepíše stejně jako u popisků; přirozený dotaz („fotky ze safari v Keni, kde zapadá slunce“, „Turecko loni v létě“) AI převede na hledaná slova, místa a období. Hledá se i bez diakritiky a v různých tvarech slov (Keňa / Keni).
- Výsledky: nahoře **nalezená alba** (dlaždice), pod nimi **nalezené fotky** (miniatury s nadpisem); klepnutím se otevře album nebo fotka ve čtení.
- Vyhledávání funguje i v Knihovně (2.1); bez internetu jen psaním (bez převodu dotazu přes AI).

### 2.12 Záložky, miniatury na požádání a dokončení složky
- Pracovna a Čtení se přepínají záložkami v záhlaví (samostatná Knihovna zrušena, viz 2.13). Aktivní záložka je výrazně označená a skupina je vizuálně oddělená od akčních tlačítek Zpět, Znovu a Více.
- Cesta k vybrané složce se v Pracovně zobrazuje nad velkou fotkou a v úzkém okně se zalamuje. Přes fotku se zobrazuje její nadpis nebo název souboru a datum.
- V pravém pruhu Pracovny se miniatury načítají podle právě viditelné části. Po přesunu posuvníku mají přednost nově zobrazené fotky. Při překreslení stavu se pruh neposouvá zpět k vybrané fotce. Při výběru jiné fotky nebo složky se vybraná fotka zobrazí.
- Pravé tlačítko na složce v Pracovně i ve Čtení nabídne **Označit složku jako hotovou**. Fotky přímo v této složce, které zatím nikdo neřešil, se označí **Bez popisku**. Existující popisky, rozpracované fotky, fotky označené ke smazání a podsložky se nemění. Akci lze vrátit z potvrzení po provedení.
- Zelená fajfka ve stromu označí složku, kde jsou všechny její vlastní fotky vyřízené (popsané nebo Bez popisku). Nová nevyřízená fotka nebo vrácení stavu fajfku odebere.

### 2.13 Čtení místo Knihovny (rozhodnuto 13. 11. 2026)
- **Samostatná záložka Knihovna se ruší** – zbytečně zdvojovala Čtení. Záložky: **Pracovna | Čtení**.
- **Hlavní stránka Čtení:** velké dlaždice **složek označených jako Dovolená** (titulní fotka, název, období), vlevo strom složek, v záhlaví vyhledávání s mikrofonem (2.11), přepínač „Ukázat i běžné fotky“, řazení podle data / názvu.
- **Klepnutí na dlaždici hned otevře čtení na celé okno programu** (záhlaví a strom se schovají). Začíná se úvodem alba, pokud ho album má, jinak rovnou první fotkou. Nahoře lišta: **← Zpět na alba** (i klávesa Esc), název alba, Vzhled (Kniha / Fotka přes celou plochu), Jen fotky s popiskem, Přehrávat samo, **Celá obrazovka** (celé okno Windows přes celý monitor, bez rámečku a hlavního panelu; Esc vrátí), Skrýt / ukázat popisek.
- Popisek je vidět vždy (vedle fotky jako kniha, nebo v poloprůhledném pruhu přes fotku); šipky ← → listují.
- Úvod alba se upravuje v Čtení na úvodní stránce alba („Upravit úvod alba“).

### 2.14 Strom, dovolené, filtry a rychlé Čtení (rozhodnuto 13. 11. 2026, verze 0.4.0-test.5)
Mají přednost před starším textem (2.7, 2.11, 2.12, 2.13), kde se liší.

**Záhlaví:** vlevo název a záložky **Pracovna | Čtení** (ve Čtení vedle nich vyhledávání); vpravo **Zpět, Znovu, Více**, verze, ⚙ a Zavřít program.

**Strom složek (Pracovna i Čtení stejný):**
- Složky označené jako dovolená jsou **tučně a mají ikonu palmy** místo ikony složky.
- Dovolená se nastavuje **pravým tlačítkem na složce** („🌴 Označit jako dovolenou“ / „Zrušit označení dovolené“). Zaškrtávátko „Tato složka je z dovolené“ i filtr „Ukázat jen dovolené“ se ruší.
- **Platí jen pro tu jednu složku** – podsložky druh nedědí (dřívější dědění se ruší).
- Počet u složky = **vyřízené / všechny fotky přímo v této složce** (bez podsložek); složka bez vlastních fotek počet nemá.
- Pod stromem je filtr složek **Vše / Popsané / Nepopsané** (viz 2.15) a **Řadit složky: název / nejnovější / nejstarší** (podle data nejstarší fotky; řadí strom i dlaždice ve Čtení; pamatuje se v počítači).

**Fotky složky:** složka ukazuje **jen své vlastní fotky**; fotky podsložky se zobrazí až po klepnutí na podsložku. **Označit složku jako hotovou** (pravé tlačítko) a zelená fajfka platí jen pro vlastní fotky složky.

**Čtení:**
- Hlavní stránka: uprostřed velké dlaždice **jen složek označených jako dovolená** (titulní fotka, název, období, počet fotek). Načítají se **jen z databáze**, takže se ukážou okamžitě i u velké knihovny (dřív program při otevření Čtení četl všechny fotky celé knihovny a dlouho „načítal“).
- Klepnutí na dlaždici **i na jakoukoli složku ve stromu** rovnou otevře čtení na celé okno (fotka s popiskem). Album = fotky složky a za nimi fotky jejích podsložek. Fotky alba se načtou až při otevření; u velkého alba poprvé chvíli trvá („Načítám fotky alba…“).
- **Vyhledávání v celé knihovně:** program po startu **pomalu na pozadí prochází všechny složky** (čte data a popisky z fotek) a po dokončení to za 30 minut zopakuje (nové fotky z karty). Dokud neprojde vše, ukazuje se u hledání „Připravuji vyhledávání: prošlo X z Y fotek“ a hledá se jen v prošlých fotkách.
- Ve výsledcích: nalezená alba (podle názvu, úvodu nebo data) a nalezené fotky (podle nadpisu, popisku, data); fotky alba nalezeného podle názvu se samostatně neopakují.

### 2.15 Poznatky z testu 0.4.0-test.5 (15. 11. 2026)
- **Označení dovolené:** při práci s fotkami z NASu přes místní síť se u složky se zhruba 500 fotkami palma a tučný název objeví až po 10–15 sekundách. Po uložení změny aktualizovat označení složky hned, bez čekání na načtení jejích fotek nebo celé knihovny.
- **Vrácení dokončení složky:** nabídnout ve stejném kontextovém menu možnost **Vrátit označení složky jako hotové**, dostupnou i po zmizení krátkého potvrzení. Vrátit pouze příznaky **Bez popisku**, které přidalo hromadné dokončení, a respektovat mezitím provedené úpravy jednotlivých fotek. Stav fajfky přepočítat.
- **Více dovolených najednou:** Ctrl+klik ve stromu vybere více složek. V kontextové nabídce jde jejich označení jako dovolené nastavit nebo zrušit hromadně. Výběr je ve stromu vidět.
- **Otevírání velkých složek v Pracovně:** ukázat první dostupné fotky hned po zjištění seznamu souborů a načtené informace z katalogu. Nová metadata doplnit na pozadí. Během prvního čekání ukázat srozumitelný indikátor načítání, pozici stromu ponechat při jeho obnově.
- **Přehled Čtení:** při čtyřech označených dovolených trvá zobrazení přehledu dlouho. Co nejdřív zobrazit názvy a dostupné údaje, titulní náhledy doplňovat průběžně. Nově označená dovolená se po uložení označení zobrazí hned při prvním přepnutí z Pracovny do Čtení, i když složka ještě není zpracovaná katalogem. Dlaždice má hned zobrazit alespoň název složky. Titulní náhled a ukládání fotek do mezipaměti mohou doběhnout na pozadí, bez nutnosti ručně obnovit přehled.
- **Dlaždice dovolených:** chybějící složky skrýt. Z nabídky pravého tlačítka na dlaždici lze zrušit označení dovolené. Nedostupný obal nahradit výchozím náhledem.
- **První fotka ve Čtení:** otevření první fotky k prohlížení má znatelnou prodlevu. Upřednostnit zobrazení vybrané fotky a ostatní snímky alba načítat postupně.
- **Zobrazení fotky ve Čtení:** v otevřeném albu se vždy ukáže celý snímek se zachováním poměru stran, včetně snímků na výšku a otočených fotek. Vedle fotky už není samostatná bílá stránka knihy. Případný popisek je v poloprůhledném rámečku dole přes fotku. U snímku bez popisku se rámeček nezobrazuje. Tento požadavek má přednost před volbou Kniha / Fotka přes celou plochu pro zobrazení jednotlivých snímků. Knižní vzhled zůstává dostupný pro úvod alba.
- **Celá obrazovka ve Čtení:** fotka se zvětší na dostupnou plochu monitoru se zachováním poměru stran. Záhlaví, strom a panely nesmějí zabírat její plochu. Zobrazuje se pouze fotka a případný popisek na průsvitnějším podkladu. Listuje se šipkami vlevo/vpravo nebo kliknutím na levou/pravou polovinu snímku. Esc vrátí původní rozložení.
- **Filtr složek Vše / Popsané / Nepopsané:** přepínač v Pracovně i ve Čtení ovlivňuje pouze strom. Složka je **Popsaná**, když má vlastní fotky a všechny jsou vyřízené: mají hotový popisek, ruční popisek nebo záměrný stav **Bez popisku**. Akce **Označit složku jako hotovou** započítá dosud nevyřízené prázdné fotky jako **Bez popisku**.
- Složka je **Nepopsaná**, pokud alespoň jedna vlastní fotka zůstává prázdná bez označení nebo rozepsaná. Položky označené ke smazání se do stavu nepočítají. Nadřazené složky zůstávají ve stromu kvůli navigaci, pokud některý jejich potomek odpovídá. Přepínač nemění výběr fotek v otevřené složce ani přehled alb ve Čtení.

### 2.16 Stream Deck Mini a místo pořízení z GPS (návrh 12. 12. 2026, upraveno po připomínkách)
Týká se **jen Pracovny**. **Vzhled aplikace zůstává** (rozložení 2.10 / 2.14) – nová „dědova“ obrazovka, společné popisování s vnoučaty ani hra se nedělají. Fotky se do AI posílají jen po stisku „Zjistit polohu“ (2.16.4, 3.4).

#### 2.16.1 Stream Deck Mini (6 tlačítek, 3 × 2)
Názvy, ikony a barvy kláves jsou **stejné jako tlačítka v Pracovně** – děda se neučí nic nového.
```
┌─────────────┬─────────────┬─────────────┐
│ ◀ PŘEDCHOZÍ │ 🎤 DIKTOVAT │  DALŠÍ ▶    │
│             │ (červeně =  │             │
│             │  nahrávám)  │             │
├─────────────┼─────────────┼─────────────┤
│ ↶ ZPĚT      │ ⊖ BEZ       │ ✓ SCHVÁLIT  │
│             │  POPISKU    │  A DALŠÍ    │
└─────────────┴─────────────┴─────────────┘
```
- **Diktovat:** 1. stisk = nahrávat, 2. stisk = konec nahrávání a **korektura se spustí sama** (děda nemusí mačkat Korekturu). Platí stejně pro tlačítko Diktovat na obrazovce.
- **Schválit a další** = jako na obrazovce. Během nahrávání nejdřív ukončí nahrávání a udělá korekturu; uloží až další stisk.
- **Zpět** = celé akce (2.7). **Bez popisku** = „Bez popisku – další fotka“.
- **Stream Deck není podmínkou:** každé tlačítko Stream Decku odpovídá tlačítku, které v Pracovně už je; program jde dál plně ovládat myší a klávesnicí. Pro vyzkoušení bez fyzického zařízení stačí aplikace **Stream Deck Mobile** v telefonu spárovaná s programem Stream Deck v PC – posílá stejné klávesy F13–F18.
- **Ve Čtení** (později, profil se přepne sám): ◀ / ▶ listování, ⏯ Přehrávat samo, ⛶ Celá obrazovka.

**Technika – krok 1 (bez doplňku pro Stream Deck):**
- Aplikace pro Windows zaregistruje **globální klávesy F13–F18** (`RegisterHotKey` v `MainForm`). Běžná klávesnice je nemá, takže nekolidují; Stream Deck je posílá akcí „Hotkey“.
- Po stisku aplikace okno přenese dopředu a pošle příkaz rozhraní stejným mostem jako dnes (`ExecuteScriptAsync` → nová funkce `window.fotoalbum.command(název)`), která volá existující akce (předchozí/další fotka, diktování, schválení, bez popisku, zpět; ve Čtení jejich obdoby).
- Funguje i při kurzoru v poli popisku a i když je aktivní jiné okno (dnešní šipky a „B“ při psaní nefungují).
- V repozitáři hotový profil `streamdeck/Fotokronika.streamDeckProfile` a ikony (72×72, 144×144). Správce ho jednou naimportuje a nastaví automatické přepínání profilu podle `Fotoalbum.exe`.

**Stav (12. 12. 2026):** krok 1 implementován – `GlobalKeys.cs` (F13 Předchozí, F14 Diktovat, F15 Další, F16 Zpět, F17 Bez popisku, F18 Schválit a další; ve Čtení F13/F15 listují), `window.fotoalbum.command`, automatická korektura po zastavení diktování (i tlačítkem na obrazovce), profil a ikony ve složce `streamdeck/` (návod `streamdeck/NAVOD.md`). Když je okno zavřené, první stisk ho jen otevře. Stream Deck (hlavně Mobile) někdy ztratí puštění tlačítka a klávesu pak posílá dokola; souvislý proud stejné klávesy se proto bere jako jeden stisk, další stisk platí až po pauze 0,4 s.

**Načítání při startu:** fotky bývají na síťovém disku, takže strom složek i první složka se mohou načítat desítky sekund. Mezitím je v levém panelu „Načítám složky…“ a místo fotky točící se kolečko „Načítám fotky…“.

**Technika – krok 2: doplněk pro Stream Deck s živými tlačítky** (implementováno 12. 12. 2026, `streamdeck/plugin/`, balíček `Fotokronika.streamDeckPlugin`, Node.js 24 bez knihoven):
- šipka, která už dál nejde (začátek/konec složky), a nedostupná tlačítka (Zpět bez historie, vše při načítání) jsou **zašedlá**;
- **Diktovat** při nahrávání **zčervená a ukazuje čas** („● 1:15 Zastavit“), stejným tlačítkem se zastaví; při čekání na přepis ukazuje „Přepisuji…“, Schválit při ukládání „Ukládám…“;
- když Fotokronika neběží, stisk ji spustí;
- spojení: pojmenovaná roura `Fotokronika-StreamDeck-<uživatel>` jen pro aktuálního uživatele; rozhraní posílá stav přes `chrome.webview.postMessage`, doplněk posílá příkazy (stejné jako F13–F18). Klávesy F13–F18 zůstávají jako záloha (profil „Fotokronika (klávesy)“).
- Stisk ze Stream Decku během ukládání (síťový disk) se nezahodí, provede se po dokončení (nejvýš 8 s staré).

**Pomalé operace:** server zapisuje požadavky delší než 3 s (nebo čekající ve frontě okna déle než 1,5 s) do `%LOCALAPPDATA%\Fotoalbum\pomale.log` – kvůli síťovému disku a pomalé AI. Při čekání na přepis diktátu se ukazuje, kolik sekund už trvá.

#### 2.16.2 Místo pořízení z GPS (offline, bez AI)
- Souřadnice čte přibalený ExifTool (`GPSLatitude`, `GPSLongitude`); dnes se GPS nečte, doplnit do čtení metadat.
- Název místa se hledá **offline** v přibalené tabulce **GeoNames `cities1000`** (obce nad 1000 obyvatel, české názvy zemí, licence CC BY 4.0, cca 10 MB): nejbližší místo k souřadnicím, např. „Antalya, Turecko“. Výsledek se uloží do databáze. Nic se neodesílá, funguje bez internetu.
- **Zobrazení:** hned po načtení fotky se název místa ukáže **v poli popisku pod fotkou** jako samostatný první řádek „📍 Antalya, Turecko“ (nad textem popisku). Datum se dál ukazuje vlevo nahoře přes fotku (2.12). Řádek s místem jde ručně opravit (GPS může ukázat sousední obec); oprava se pamatuje v databázi.
- **Uložení do fotky:** název místa = **nadpis** (Windows „Název“: XMP `dc:title`, `XPTitle`, IPTC `ObjectName`), popisek = **popis** (XMP `dc:description`, IPTC `Caption-Abstract`, EXIF `ImageDescription`, `XPSubject`, `XPComment`, jako dosud 2.7). U fotek s GPS tím nadpis od AI (2.7, 3.4) odpadá; u fotek bez GPS zůstává nadpis od AI jako dosud.
- **Korektura:** AI dostane název místa jako kontext a **z popisku odstraní zmínku o stejném místě**, pokud ji děda nadiktoval („Tady jsme v Antalyi na pláži…“ → „Večer na pláži…“) – místo je už v nadpisu. Jiná místa (výlet do sousedního města) v popisku zůstávají.
- Jen u fotek s GPS (telefony ano, fotoaparáty jen některé modely); u ostatních se řádek s místem neukáže.

#### 2.16.4 Zjistit polohu (AI, na vyžádání)
Na přání uživatele (12. 12. 2026) má Pracovna tlačítko **Zjistit polohu** (vedle Korektury, jen se zadaným klíčem AI). Po stisku se **zmenšený náhled** fotky (1024 px, ne originál) pošle do AI spolu s názvem složky, datem a slovníčkem; AI odhadne místo („hrad Blarney, Cork, Irsko“). Výsledek se ukáže jako odhad a nabídne **Vložit na začátek popisku**; nic se neuloží samo. Když to nejde poznat, aplikace to řekne. Bez stisku tlačítka se fotky do AI neposílají.

#### 2.16.5 Čekání na AI a „Další – bez popisku“
Na přání uživatele (12. 12. 2026): (1) Když AI zrovna přepisuje diktát nebo upravuje text, popisek je **výrazně zašedlý přes celé pole** s velkým nápisem „počkejte“ (u přepisu s uplynulými sekundami) a nejde do něj psát. (2) Když fotka **nemá žádný popisek** (a nic se nediktuje ani nepřepisuje), hlavní tlačítko má **jinou barvu (modrá, čárkovaný okraj) a text „Další – bez popisku“**; kliknutím se fotka označí „bez popisku“ a přejde se dál (stejně jako tlačítko Bez popisku, jde to vrátit tlačítkem Zpět).

Doplnění téhož dne: (3) Když v programu vyskočí **okno s volbami**, volby se objeví na tlačítkách Stream Decku (v pořadí zleva doprava, shora dolů, červeně nebezpečná volba, nepoužitá tlačítka zešedlá) a stisk tlačítka = klik na volbu. (4) **Stream Deck:** tlačítko Schválit je u fotky bez popisku modré s textem „Další bez popisku“. (5) **Korektura nesmí nic domýšlet:** délka popisku je jen horní hranice, album a datum se do popisku nepíšou, dokud je nikdo nezadiktoval, a nepíšou se věty o tom, co v diktátu chybí.

Změna téhož dne (nahrazuje „korektura proběhne sama“ z 2.16.1): (6) **Diktovat jen přepisuje.** Slova se do pole vkládají co nejrychleji (úseky řeči se přepisují souběžně, dělí se už po krátké pauze). Nahrávání lze zastavit a spustit znovu pro doplnění textu; **korekturu AI dělá až tlačítko Korektura**. Na Stream Decku má Korekturu tlačítko „Bez popisku“, jakmile má fotka text (u prázdné fotky zůstává Bez popisku). (7) **Dvě volby v okně jsou na Stream Decku pod sebou** (prostřední sloupec).

Upřesnění téhož dne: (8) „Další – bez popisku“ na Stream Decku **nahrazuje tlačítko Další** (modré, čárkované), ne Schválit; nepřibývá žádné další tlačítko. (9) **Diktovat na fotce, která už popisek má** (Stream Deck): okno „Fotka už má popisek“ s volbami **Přepsat** (začne se od prázdného pole) / **Upravit** (diktuje se změna nebo doplnění) / **Ponechat** (nic se nestane).

Další upřesnění téhož dne: (10) Při **diktování** se text objevuje rovnou v poli (jako při psaní), pole nezašedne; zašedne a čeká se jen při **korektuře AI**. (11) Když text jen nadiktuji nebo napíšu a dám Další, program se **neptá na korekturu**; udělat ji lze po návratu na fotku. (Ptá se jen na nepoužitý nadiktovaný pokyn k úpravě.) (12) Tlačítko **Korektura** na Stream Decku je jiný odstín zelené a ukazuje, zda korektura už proběhla („Korektura hotová“, světlé s čárkovaným okrajem). Korektura se **nedělá znovu nad textem, který se od ní nezměnil** (tlačítko je neaktivní); po úpravě textu je zase k dispozici. (13) Je-li u fotky nadpis s místem, AI ho **neopakuje v popisku** a nadpis ponechá (AI dostává existující nadpis v kontextu).

#### 2.16.6 Ukládání na pozadí, rychlé diktování, značka „popisek už je“
Na přání uživatele (12. 12. 2026): (1) **Ukládání popisku při přechodu na další fotku běží na pozadí** – program ani Stream Deck se kvůli němu nezamknou ani nezašednou. Při chybě uložení se text zachová jako rozepsaný a ukáže se hlášení. (2) Příčina čekání diktování: načítání stromu složek na síťovém disku trvá desítky sekund a ucpávalo frontu spojení. Strom se proto načítá **nejvýš jednou naráz a nejvýš jednou za minutu**, ne po každé akci. (2b) **Přehled složek:** server drží poslední přečtený přehled v paměti a vrací ho hned (stavy popisků bere vždy čerstvé z databáze); na pozadí ho obnovuje nejdříve po 15 s. Podsložky se na disku čtou souběžně (až 8 naráz). Přehled se ukládá i na místní disk (`strom-cache.json`), takže se po spuštění ukáže okamžitě. Při otevření složky se velikost a čas souborů berou z jednoho výpisu složky, ne po jednom souboru. Po zkopírování fotek z karty se čte znovu naplno. (3) Diktát se odesílá po kratších úsecích (po ~1 s řeči a pauze 0,35 s, nejpozději po 5 s), aby se text objevoval co nejdřív. (4) Značka u fotky, která má ručně zadaný popisek, je **velká ikona tužky** (v pásu miniatur i na velké fotce, s textem „Popisek už je“) místo malého znaku ✍.

Další změna (12. 12. 2026): **levé a pravé spodní tlačítko Stream Decku (Zpět, Schválit) je zatím prázdné a nereaguje** (do příští funkce). Uloží se při přechodu tlačítkem Další. V oknech s volbami se tlačítka používají jako dosud.

#### 2.16.7 Patička jen informuje, Zjistit polohu na Stream Decku, paměť míst
Na přání uživatele (12. 12. 2026): (1) Tři tlačítka pod textovým polem (Předchozí, Další, Bez popisku) se z programu **odstraňují** (zůstávají jen skrytě pro Stream Deck a klávesy). **Patička pod textem je jen informační**: co se děje (načítám, nahrávám, AI upravuje, hledám místo, ukládám na pozadí) a co je možné udělat. (2) **Pravé spodní tlačítko Stream Decku = Zjistit polohu** (nahradilo Schválit; levé spodní zůstává prázdné). (3) **Zjistit polohu bere v potaz okolí:** název složky (album) a **místa už určená u okolních fotek** téže složky (nejbližší podle data) a sourozeneckých složek, protože fotka je pravděpodobně ze stejného města nebo státu. Slouží jen k upřesnění, AI je nemá slepě přebírat. (4) Potvrzená místa se ukládají do databáze (`photo_places`, schéma verze 4); AI dostane vždy jen krátký přehled (nejvýš 6 různých míst) relevantní k dané fotce, ne celou historii.

#### 2.16.8 Stavový řádek, statistika útraty, poloha do názvu
Na přání uživatele (12. 12. 2026): (1) **Stavový řádek** je přes celou šířku **prostředního dílu** (pod rámečkem s textem a tlačítky; ne přes celé okno): vlevo informace, co se děje a co lze dělat, vpravo **výsledek poslední akce** s časem (např. „14:32 Korektura hotová“; přepis řeči, korektura, úprava, poloha, uložení). (2) V nastavení programu (AI) je **statistika útraty**: za co se utrácelo (přepis řeči, korektura, hlasová úprava, zjistit polohu, hledání) s počtem a součtem a po měsících. Ukládá se do databáze (`ai_usage`, schéma verze 5); starší útrata rozepsaná není. (3) **Zjistit polohu vkládá místo do názvu fotky** (ne na začátek popisku). Název zadaný z polohy je „zamčený“ (`title_locked`): korektura ani změna popisku ho nepřepíšou, a zapíše se do souboru (XMP/IPTC/Windows „Název“). Stávající automatický název (z první věty) se nahradí bez dotazu; vše lze vrátit novou polohou.

Doplnění (12. 12. 2026): **každá volba v okně má na Stream Decku ikonu a barvu**, aby bylo na první pohled jasné, co udělá: zelená (✓, špendlík, jiskra) = potvrdit/vložit/korektura, modrá (tužka) = upravit, oranžová (kruhová šipka) = přepsat znovu, červená (koš) = smazat, šedá (✓ v kruhu, ×, šipka zpět) = ponechat/zavřít/zůstat. Ikonu a barvu určuje akce volby (`DECK_LOOK` v `app.js`).

Doplnění (12. 12. 2026, 2): (a) **Ceny se zobrazují v korunách** (přibližný přepočet 23 Kč za 1 $, konstanta `USD_CZK` v `app.js`; v databázi zůstávají dolary) a ve stavovém řádku **menším písmem**. (a2) **Cena AI se sčítá ke každé fotce** (diktování, korektury, úpravy, poloha; tabulka `photo_cost`, schéma verze 6) a ukazuje se **vpravo nahoře nad fotkou, na řádku s cestou ke složce** („AI: 0,23 Kč“), ne ve stavovém řádku. Značka polohy u fotky je **jen ikona** bez textu (špendlík). (b) **Zjistit polohu vrací pravděpodobnosti**: AI odpoví až třemi variantami s procenty jistoty. Je-li nejlepší varianta **85 % a víc**, nabídne se jen ta; jinak se nabídnou **až tři varianty s procenty** (setříděné), uživatel vybere tu správnou, nebo Zavřít. Vybraná varianta se zapíše do názvu fotky a do paměti míst.

#### 2.16.9 Automatická poloha
Na přání uživatele (12. 12. 2026): vzhledem k nízké ceně se poloha zjišťuje **automaticky u každé fotky, která dostane popisek**. Jakmile se do fotky začne cokoli vkládat (psaní, začátek nahrávání, text z diktování, úprava), odešle se **na pozadí** požadavek (zmenšená fotka, stejně jako u tlačítka). Fotky **bez popisku** (označené „bez popisku“, smazané, prázdné) se neřeší. Každá fotka se zkouší nejvýš jednou za běh a ne, když už má uložené místo. **Jistá poloha (85 % a víc) se rovnou vloží do názvu fotky** bez dotazu; **nejistá se nabídne k výběru** (až 3 varianty s procenty), ale až když uživatel nenahrává a nemá otevřené okno; po odchodu z fotky se nabídka zahodí. Cena se píše do stavového řádku. Ruční tlačítko „Zjistit polohu“ zůstává **jen v programu** (na Stream Decku je pravé spodní tlačítko opět prázdné) a vždy se zeptá. U fotky je vpravo nahoře pod značkou stavu popisku **modrá kulatá značka se špendlíkem** bez textu (šedá během dotazu; popisek ukáže najetí myší); značka se řídí tím, že má fotka název z polohy. Automatiku lze vypnout v nastavení AI (správce); předává se jen zmenšený náhled.

#### 2.16.10 Výběr více fotek a smazání vytvořených údajů
Na přání uživatele (12. 12. 2026): v pásu miniatur lze **vybrat více fotek** (Ctrl+klik přidá/odebere, Shift+klik vybere rozsah; obyčejný klik výběr zruší a otevře fotku). Vybrané miniatury mají zelený rámeček a ✓. **Pravým tlačítkem na miniaturu** (nebo na výběr) se nabídne **„Smazat vše vytvořené“**: po potvrzení se u všech vybraných fotek smaže popisek, název, diktát, poloha (paměť míst), cena AI a značka „bez popisku“ a vymažou se i metadata v souboru; fotky samotné zůstanou. Starý popisek zůstane v historii popisků v databázi. Tlačítko Zpět tuto akci nevrací (historie Zpět se vyprázdní), proto je potvrzení.

#### 2.16.11 Cena přepisu řeči
Na přání uživatele (12. 12. 2026): přepis 30 s řeči vycházel na ~2 Kč. Příčina: automatický výběr vzal první „google/gemini“ model s audiem, což byl drahý model (`gemini-4-neon`, 3 $ / 1 M vstupních a 15 $ / 1 M výstupních tokenů, k tomu „přemýšlení“ u každého úseku). Zvuk se účtuje podle délky, ne podle počtu úseků, takže poslat nahrávku najednou by cenu zásadně nezměnilo. Řešení: (1) výchozí model pro přepis jsou **levné „lite“ modely** (pořadí: `gemini-3.5-flash-lite`, `gemini-2.5-flash-lite`, `gemini-3.1-flash-lite`; zhruba stokrát levnější), správce může model změnit v nastavení AI; (2) úseky jsou delší (řez při pauze po 2,5 s řeči, nejdéle 8 s), takže se méně opakuje pevná část dotazu. Text se i tak objevuje průběžně. (3) **Používané modely** (přepis i korektura) se ukazují malým písmem vpravo nahoře vedle ceny. (4) V nastavení AI se nabízejí **jen vhodné a levné modely** s orientační cenou (přepis: za minutu řeči; korektura: za popisek): přepis = modely se zvukem s cenou zvuku do 1 $ a výstupu do 5 $ za 1 M tokenů, korektura = Haiku, Gemini flash/lite a GPT mini/nano s výstupem do 6 $ za 1 M; bez „batch“, „free“ a alias variant. (5) Prázdný přepis se zapisuje do `%LOCALAPPDATA%\Fotoalbum\ai-prazdny.log` (odpověď AI bez zvuku) kvůli hledání příčiny. Kvalitu češtiny je třeba ověřit; případné chyby opraví Korektura.

#### 2.16.3 Pořadí etap
1. Klávesy F13–F18 + profil pro Stream Deck (vyzkoušet se Stream Deck Mobile v telefonu).
2. Místo z GPS offline: zobrazení v poli popisku, zápis jako nadpis, úprava korektury.
3. Vlastní doplněk pro Stream Deck se živými tlačítky.

#### 2.17 Výběr podle roků v jednoduchém rozhraní (upřesnění 14. 12. 2026)
- **Hlavní stránka = jen roky** (velké dlaždice) s krátkým popisem, co v roce je (názvy až 3 alb, dovolené první).
- **Po otevření roku** se ukážou všechny složky s fotkami z toho roku (jaro, léto, Turecko…). **Skutečná hierarchie složek na disku se ignoruje** – např. obalová složka „2012 současnost OneDrive“ s podsložkami „2018“, „2019“ nevytváří vlastní album. Rok určuje datum pořízení fotky (bez data název složky).
- Výjimka: složka označená jako **dovolená** drží své podsložky pohromadě jako jedno album; po jeho otevření se vybírá podsložka.
- **Dovolená je poznat:** vpravo nahoře na dlaždici je značka **palma + text „dovolená“** – u dlaždice roku (obsahuje-li dovolenou), u alba dovolené i u jeho podsložek.

**Postup popisování na dlaždicích (14. 12. 2026):** vlevo nahoře na každé dlaždici (rok, album, podsložka) je značka s procenty **hotovo** = (popsané + „bez popisku“) / všechny fotky dané dlaždice v daném roce (fotky ke smazání se nepočítají). Dlaždice alba s více částmi ukazuje součet jeho částí. **Dlaždice roku ukazuje nejvyšší procento z alb tohoto roku** (nejspíš to, na čem se pracovalo naposledy). Při 100 % je značka plná zelená; neúplné procento se zaokrouhluje dolů (99,6 % je 99 %). Zelené tlačítko „Pokračovat v popisování“ při najetí myší / výběru mění barvu celého tlačítka (zelený rámeček by na zeleném podkladu nebyl vidět).

**Hledání i na stránce Popisovat fotky (14. 12. 2026):** vyhledávací pole s mikrofonem a ✕ je v záhlaví také u výběru roků v Pracovně (stejné jako ve Čtení). Hledá se v názvech všech složek včetně podsložek (celá cesta), v nadpisech, popiscích a datech. Výsledky (nalezená alba a fotky) se ukážou místo přehledu roků; **klepnutí na výsledek otevře složku v Pracovně** (u nalezené fotky rovnou na ní). Smazáním hledání (✕) se vrátí přehled roků.

**Stream Deck a klávesnice na výběru roků a alb (14. 12. 2026):** na obrazovkách výběru (roky, alba, složky; v Pracovně i ve Čtení) se tlačítka Stream Decku přepnou na **kurzorové šipky, Otevřít a Zpět**: horní řada ◀ Vlevo, ▲ Nahoru, ▶ Vpravo; dolní řada ↶ Zpět, ▼ Dolů, ✓ Otevřít. Vybraná dlaždice je výrazně orámovaná; šipky se pohybují podle skutečné polohy dlaždic v mřížce, Otevřít = klepnutí na vybranou dlaždici, Zpět = o úroveň výš (z alb na roky, ze složek na alba); **na seznamu roků (úplně nahoře) Zpět nic nevrací, a proto přepíná stránky z horního menu** (Popisovat fotky ⇄ Prohlížet alba, případně další, až přibudou – přepíná postupně dokola); na tlačítku je název stránky, na kterou se přepne. Tlačítko má ikonu a barvu cílové stránky (Prohlížet alba = fialová kniha, Popisovat fotky = zelené pero), aby bylo na první pohled jasné, že přepíná stránku. Při zobrazených výsledcích hledání Zpět hledání zruší. Totéž platí pro klávesy (šipky, Enter, Esc) a pro klávesy F13–F18 (stejné příkazy jako dosud: F13 vlevo, F14 nahoru, F15 vpravo, F16 zpět, F17 dolů, F18 otevřít). Po otevření fotky se tlačítka vrátí k popisování.

**Upřesnění 14. 12. 2026:** Procento „hotovo“ se na dlaždici u 0 % nezobrazuje. Hledání najde i **část slova** (od 3 znaků: „guatem“ najde Guatemalu) a je rychlé i na velkém katalogu. Horní tlačítka stránek mají vzhled záložek (aktivní je výrazná, ostatní tlumené). Tlačítko Pokračovat v popisování zesvětlí při najetí do světle zelené s tmavým textem. Zavírání okna je rychlé: záloha celého katalogu se při zavření dělá jen když poslední záloha je starší než 6 hodin.

#### 2.18 Průvodce programem (návrh 15. 12. 2026)
Na přání uživatele: interaktivní průvodce „pro úplné začátečníky“, který dědu provede rozhraním včetně Stream Decku.
- **Kdy se spustí:** sám **při prvním spuštění** (po načtení programu, ne v nastavení). Znovu kdykoli tlačítkem **„? Jak na to“** v záhlaví (vedle ozubeného kola). Že už průvodce proběhl, se pamatuje v počítači (i když ho uživatel přeskočí – pak krátce oznámí, kde ho najde).
- **Vzhled:** velká karta s krátkým textem (2–4 věty, velké písmo), ukazatel postupu („Část 2 z 5: Výběr fotek“) a **velká zelená tlačítka „Další ▶“**, menší „◀ Zpět“ a „Ukončit průvodce“. Zbytek obrazovky ztmavne a **popisovaný prvek je vysvícený** v rozhraní (tlustý pulzující rámeček), karta stojí vedle něj. Krok, jehož prvek teď není vidět (např. chybí klíč AI), se přeskočí.
- **Učení zkoušením:** na výběru roků průvodce vyzve „Klepněte na rok, potom na album“ – vysvícená plocha je klikací a průvodce pokračuje sám, až se otevře fotka. Tlačítko **„Vyber za mě“** to udělá místo uživatele (Pokračovat v popisování, jinak první dlaždice).
- **Obsah:** záložky Popisovat fotky / Prohlížet alba, tlačítko Jak na to, výběr roku (Pokračovat, dlaždice, procenta, palma), fotka a šipky, pole popisku, Diktovat, Korektura, Schválit a další / Další – bez popisku, Zpět, pás miniatur, Vybrat složku, stavový řádek, **Stream Deck** (volitelný), Prohlížet alba, závěr se shrnutím ve třech bodech.
- **Stream Deck v průvodci:** obrázek šesti tlačítek ve stejných barvách a s týmiž nápisy jako skutečná tlačítka – pro popisování, pro výběr roků (šipky, Otevřít, Zpět) a pro okna s volbami. Uživatel může **zmáčknout skutečné tlačítko** (nebo klepnout na obrázek) a průvodce ukáže, co dělá; Stream Deck v tu chvíli zobrazuje stejné rozložení. V ostatních krocích má Stream Deck v horní řadě **◀ Zpět · Konec · Další ▶** pro ovládání průvodce.
- **Upřesnění 16. 12. 2026:** (1) Krok o procentech a palmě vysvítí **dlaždici, která obě značky skutečně má**; když taková není, vezme dlaždici s aspoň jednou z nich, a když žádná, doplní značky **jen na ukázku** na první dlaždici (s poznámkou v textu; po kroku zmizí). (2) Krok o pásu miniatur ukazuje **skutečné ikony** značek (✓, tužka, ✎, –, ✕) s popisem, ne jen jejich slovní popis.
- **Klávesy:** Enter a → = Další, ← = Zpět, Esc = ukončit. Průvodce nic nemění na fotkách ani v nastavení; jediná skutečná akce je otevření složky při zkoušení.

#### 2.19 Úpravy po testu na tabletu (22. 12. 2026)
- **Stavový řádek (výsledek poslední akce vpravo)** patří vždy jen k jedné fotce: po přepnutí na jinou fotku se vymaže a výsledek akce, která doběhne až po přepnutí (např. „Popisek uložen“ u předchozí fotky), se už neukáže. Nic se neukládá.
- **Poloha (úprava 2.16.9 a 2.16.4):** nabízí se jen u **veřejně známých a zajímavých míst**, která jdou z fotky skutečně poznat (památka, hrad, náměstí, vyhlídka, známé město či letovisko). Nenabízí se u interiérů, zahrad, domů a okolí domova, běžné krajiny (les, pole, jezero, řeka…) ani obecných údajů typu „les v Česku“. Fotky z **domácí oblasti** (správce ji napíše do slovníčku, např. „Domov: Olomouc a blízké okolí“) bez významné památky bez místa; významná místa v ní (hrad, poutní místo) se nabídnou. Zadání pro AI to říká a aplikace to navíc **hlídá sama**: obecné názvy zahodí a **nejlepší odhad pod 50 %** se nenabízí vůbec (jedna varianta s 30 % je zbytečná); další varianty pod 20 % se vynechají. Jistá poloha (85 % a víc) se vkládá jako dosud.
- **Zoom na tabletu:** přiblížení dvěma prsty zvětšuje **jen fotku**, ne celou stránku (viewport bez uživatelského zoomu). Po přiblížení se fotka posouvá jedním prstem a **dvojité klepnutí** vrátí původní velikost. Přiblížení platí jen pro jednu fotku, po přepnutí se vrací.
- **Šipky a klávesy „dál“ (Pracovna – PC i tablet):** šipka ▶ na fotce, klávesa → a PageDown se chovají jako tlačítko Další na Stream Decku: u **nepopsané** fotky ji označí „bez popisku“ a přejdou dál (jde vrátit Zpět), u popsané jen přejdou. Šipka ◀, klepnutí na miniaturu a posouvání či přejíždění pásu miniatur **nic neoznačují**, jen zobrazí fotku.
- **Počítadlo na tabletu:** nahoře vedle cesty ke složce je velké **15/250** = vyřízené (popsané i „bez popisku“) / všechny fotky otevřené složky (fotky ke smazání se nepočítají).

#### 2.20 Stream Deck v Pracovně u otevřené fotky – úpravy (22. 12. 2026, implementováno)
Požadavek uživatele po zkoušce: u otevřené fotky jsou na Stream Decku **dvě stejná tlačítka „Bez popisku“** (uprostřed dole a vpravo nahoře, kde „Další – bez popisku“ nahrazuje Další). Zbytečné a matoucí. Nově:
- **Uprostřed dole: „Určit polohu“** místo druhého „Bez popisku“. Slouží pro případ, kdy chce uživatel zadat jen polohu bez textu (poloha se jinak zjistí sama, jakmile se začne diktovat – 2.16.9). Stisk = totéž co ruční tlačítko **Zjistit polohu** v programu (2.16.4: vždy se zeptá, nabídne varianty s procenty, vkládá do názvu fotky). Používá se i u fotky bez popisku; po určení polohy se fotka **nepovažuje za „bez popisku“** (má název z polohy).
- **Vpravo nahoře zůstává „Další – bez popisku“** (označí nepopsanou fotku a jde dál, 2.16.5 / 2.19) – to je jediné tlačítko „bez popisku“.
- **Vlevo dole: „Výběr složek“** (návrat do výběru roků/složek, tj. totéž co „Vybrat složku“ v programu). Nahrazuje dosud prázdné levé spodní tlačítko (2.16.6). Uloží se rozepsaný popisek jako při přechodu na další fotku; nic se nemaže, vše vratné.
- Hotovo v `ui/app.js`, `deckview.js`, `tablet.js`, `tour.js` a v doplňku `plugin.js`. Platí **stejně na PC i na tabletu** (společný `deckState`/`command`, 2.18 a `ui/deckview.js`, při změně vzhledu upravit i `streamdeck/plugin/…/plugin.js`) a v průvodci (obrázek Stream Decku).
- **Korektura (rozhodnuto 22. 12. 2026):** prostřední spodní tlačítko je **Určit polohu**, dokud má fotka prázdný text. **Jakmile má fotka text, změní se na Korekturu** (jako dosud v 2.16.6), protože poloha se v tom případě zjišťuje automaticky (2.16.9). Ruční Zjistit polohu zůstává v programu.
- **Zoom fotky ve Windows aplikaci (22. 12. 2026, implementováno):** v Pracovně jde fotku přiblížit stejně jako na tabletu (2.19), tj. zvětšuje se **jen fotka**, ne stránka. Ovládání: **kolečko myši** nad fotkou (přibližuje k místu kurzoru), po přiblížení se fotka **posouvá tažením myší**, **dvojklik** (nebo Ctrl+0) vrátí původní velikost. Přiblížení platí jen pro jednu fotku, po přepnutí se vrací. Nic se nemění v originálu ani v metadatech.

#### 2.21 Značky stavů, pravé tlačítko na miniaturě, mazání fotek (22. 12. 2026, implementováno)
Zjištěno v kódu: „Ke smazání“ **funguje** – fotku označí tlačítko „Smazat fotku“ v nabídce **Více** (`markDelete`, příznak `marked_delete`); fotka se zatím **nemaže**, jen se označí a jde to vrátit (stejné tlačítko „Vrátit, nemazat fotku“). Skutečné smazání je až při zavření programu: souhrn s miniaturami a volby **Přesunout do koše Windows / Ponechat fotky / Zpět do programu** (do koše Windows, odkud jdou fotky obnovit; originál se nemaže nevratně). Pravé tlačítko na miniaturě ale nabízí jen „Smazat vše vytvořené“ (2.16.10), což je nejasné (děda neví, jestli jde o popisky, nebo o fotky).
Požadavky:
- **Nabídka pravým tlačítkem na miniaturě** (a na výběru více fotek) má dvě jasně pojmenované položky: **„Smazat všechna data fotky“** (u výběru „…u N fotek“; popisek, název, poloha, cena AI, značky i zápis v souboru – dělá to, co dnes „Smazat vše vytvořené“, jen s jasným názvem; fotka zůstane; samotný popisek se maže tlačítkem dole v editoru, proto zde není) a **„Smazat tuto fotku“** (u výběru „Smazat N fotek“; jen **označí ke smazání** jako v nabídce Více, jde vrátit, do koše Windows až při zavření programu po potvrzení). Pro už označenou fotku: „Vrátit, nemazat fotku“. Potvrzovací okno u mazání popisků zůstává, u označení fotky se nic nepotvrzuje (vratné).
- **Průvodce (legenda značek):** stavy musí odpovídat skutečnosti. **„Rozepsáno“ (stav Draft) se z legendy odstraní** – program už rozepsaný stav neukládá (popisek se ukládá vždy jako hotový, `isDraft=false`); odstranit i z kódu značek, pokud není využit. **„Hotovo“** = fotka **má popisek po korektuře** (text popsaný a opravený AI). Ručně napsaný popisek má vlastní značku (modrá tužka) a text legendy musí říkat, co která značka znamená (zkontrolovat s obrazovkou Prohlížení/Pracovny, `tour.js`, `app.js` `badgeFor`).
- Ke kontrole při implementaci: legenda v průvodci a značky na miniaturách musí používat tytéž ikony a texty.

#### 2.22 Televize LG OLED – úpravy po zkoušce (22. 12. 2026)
- **Datum nahoře se ze snímku odstraňuje** (černý poloprůhledný rámeček s datem rušil). Snímek na TV je jen fotka a dole případný popisek (platí pro DLNA server i „Pustit na televizi“ z tabletu/PC; změna 2.3.1, 2.3.2). Datum zůstává v názvu položky v seznamu na TV.
- **Ovládací lišta přehrávače LG se při každé změně fotky vysouvá a ruší.** Příčina: s každým snímkem se TV posílá `SetAVTransportURI` a hned `Play`. Úprava: **`Play` se posílá jen když to TV potřebuje** (po `SetAVTransportURI` se zeptáme na stav `GetTransportInfo`; je-li `PLAYING` nebo `TRANSITIONING`, `Play` se nepošle). Nepodaří-li se tím lištu potlačit (lištu může vykreslovat sama TV), je to omezení přehrávače LG – ověřit na skutečné TV; další možnosti: `SetNextAVTransportURI` nebo promítání přes zrcadlení obrazovky (2.3.1).
- **Přehrávání samo ve Čtení (22. 12. 2026):** tlačítko „Přehrávat samo“ z horní lišty se **odstraňuje**. Místo něj je **ikona ▶ Přehrát / ⏸ Pozastavit mezi šipkami Předchozí a Další** dole (velká, čitelná, s popiskem pro čtečku a při najetí). Po spuštění přehrávání se ▶ změní na ⏸ a zvýrazní se. Platí na PC i na tabletu (včetně promítání na TV, které přehrávání spouští samo).
- **Jemnější barvy na tabletu (22. 12. 2026):** podbarvení stránek (zelená Popisovat fotky, fialová Prohlížet alba) a záložek je na tabletu méně sytá než na PC; světlý i tmavý režim (`tablet.css`). Na PC se barvy nemění.
- **Ověřeno na LG OLED (22. 12. 2026):** procházení přes DLNA server z dálkového ovladače TV (2.3.2) funguje normálně, včetně popisků ve snímcích. Je to **doporučený způsob promítání na LG**. „Pustit na TV“ z tabletu/PC posílá TV jednotlivé snímky bez seznamu: TV ukazuje vlastní lištu přehrávače a její tlačítka nereagují (omezení LG); ovládá se z tabletu (▶/⏸, šipky). Alternativa bez lišty: zrcadlení obrazovky tabletu.

### 2.8 Automatické aktualizace (schváleno 12. 11. 2026)
- Zdroj: **GitHub Releases** repozitáře (veřejné, bez přihlášení). Nástroj **Velopack** (MIT): instalace do profilu uživatele bez práv správce, rozdílové aktualizace, kontrola celistvosti.
- **Dva kanály:**
  - **stabilní** – jen verze schválené správcem („vydej to dědovi“); výchozí, má ho děda,
  - **testovací** – každá nová zkušební verze; **jen pro správce**, přepíná se ve skrytém nastavení (Ctrl+Alt+S → Aktualizace). Z GitHubu se nic ručně nestahuje.
  - Návrat z testovacího na stabilní kanál nainstaluje poslední stabilní verzi.
- **Kontrola:** minutu po spuštění a pak každých 6 hodin; nová verze se **stáhne potichu na pozadí**.
- **Instalace:** jen když se nepracuje – **při příštím startu** programu/počítače, nebo **po zavření okna** (Fotoalbum běží jen u hodin) → po instalaci se samo znovu spustí u hodin. Nikdy uprostřed práce.
- **V záhlaví programu** je vidět aktuální verze (u testovací „· test“). Je-li stažená nová verze: malá nenápadná zpráva „Nová verze X – nainstaluje se po zavření okna“; po aktualizaci krátké oznámení „Fotoalbum bylo aktualizováno na verzi X“.
- Data (nastavení, databáze, náhledy) zůstávají v `%LOCALAPPDATA%\Fotoalbum`; program se instaluje do `%LOCALAPPDATA%\Fotoalbum.App`.
- Vydání: tag `vX.Y.Z-test.N` = testovací (pre-release), `vX.Y.Z` = stabilní. Sestavuje GitHub Actions (instalátor `Setup.exe` + balíčky aktualizací). Jednorázově je potřeba program nainstalovat instalátorem.

## 3. Diktování a AI

### 3.1 Dvě vrstvy textu u každé fotky
1. **Surový diktát** – přesný přepis řeči včetně přeřeknutí; nikdy se nemaže.
2. **Výsledný popisek** – vytvořený AI, zapisuje se do fotky.

### 3.2 Pracovní postup
1. Stisk 🎤 = start, další stisk = stop. Během nahrávání výrazný stav „● Nahrávám 0:42“. Pojistka: automatické zastavení po delším tichu.
2. Přepis se zobrazuje **živě** (streamovací přepis řeči, čeština).
3. ✨ **Vylepšit** → AI pochopí, jak to bylo myšleno, a vytvoří srozumitelný, poutavý popisek.
4. **Hlasové opravy**: další diktát typu „není to Keňa, ale Tanzanie, a přidej…“ AI rozpozná jako pokyn k úpravě a změní jen dotčené části.
5. Historie verzí, ↶ Zpět / ↷ Znovu.

**Omezení délky diktování (26. 12. 2026):** nahrávání se samo ukončí po **8 sekundách ticha**, nejpozději po **30 sekundách** (i když je v místnosti hluk). Platí pro popisek, úpravu popisku i hlasové hledání, na PC i tabletu. Důvod: zapomenutý mikrofon nesmí dál čerpat kredit. Další stisk Diktovat text doplní.

### 3.3 Pravidla pro AI
- Styl: neosobní cestopis; délka nastavitelná.
- **Nevymýšlet fakta**, která nebyla nadiktována.
- Kontext pro AI: název složky, datum (EXIF), popisky okolních fotek, slovníček jmen a míst.
- AI běží **pouze v cloudu**. Bez internetu: jasné upozornění, ruční psaní funguje dál.

### 3.4 Služby (rozhodnuto 12. 11. 2026)
- Dědův počítač je starší → **přepis řeči i korektura běží online**, přes **OpenRouter** (jeden klíč správce).
- **Přepis řeči:** nahrávka se posílá po krátkých úsecích (dělí se v pauzách řeči, cca 3–10 s) modelu, který umí zvuk; text naskakuje po větách s malým zpožděním. Model se vybírá v nastavení ze živého seznamu OpenRouteru (modely se vstupem „audio“).
- **Korektura textu:** výchozí model **Claude Haiku 5.5** (nejlevnější současný Claude; odhad ~0,0003 $ za popisek). Lze přepnout na Claude Sonnet 5.5 (kvalitnější, dražší).
- AI vrací **popisek** a krátký **nadpis** (Windows „Název“, záhlaví fotky).
- **Klíč** se zadává ve skrytém nastavení, ukládá se šifrovaně (Windows DPAPI) jen v počítači; rozhraní ho nikdy nezobrazí celý.
- **Útrata** za AI se sčítá z údajů OpenRouteru a je vidět v nastavení.
- Do cloudu jde jen zvuk diktátu a text (popisek, název alba, datum, okolní popisky, slovníček) – fotky ne.
- **Slovníček jmen a míst** (nastavení) se posílá s každým přepisem i korekturou.
- **Fotky se do AI neposílají**, s jedinou výjimkou: po stisku **Zjistit polohu** jde zmenšený náhled fotky (2.16.4, přání uživatele 12. 12. 2026). Místo pořízení z GPS se zjišťuje **offline** (GeoNames, 2.16.2), nic se neodesílá; ke korektuře jde jen jeho název jako text.
- Bez internetu / bez klíče: diktování a korektura nejsou dostupné, ruční psaní funguje dál.

## 4. Ukládání

- Automaticky při přechodu na jinou fotku **a** průběžně během psaní; indikátor „✓ Uloženo“.
- Popisek do JPG metadat: **XMP `dc:description`, IPTC `Caption-Abstract`, EXIF `ImageDescription`** (UTF-8).
- Zápis metadat bez přepočítání obrazových dat (např. ExifTool).
- Surový diktát, historie verzí, stavy fotek, poslední pozice a katalog alb: databáze aplikace – zpočátku lokální (SQLite), s výhledem na sdílenou databázi (kap. 9).
- Datum fotky se bere vždy z EXIF.

## 5. Mazání fotek

- „Smazat fotku“ fotku jen **označí** (zčervená, štítek „Bude smazána“), zůstává viditelná a jde jedním klikem vrátit.
- Při zavření programu souhrn: „Označeno N fotek. Přesunout do koše?“ → přesun do **koše Windows**, nikdy trvale.

## 6. Běžné vs. cestovní fotky

- Běžné fotky zůstávají a lze je také popisovat.
- Označení: **podle složky** (složka = běžná / cestovní) + **ruční výjimka** u jednotlivé fotky.
- Filtr „skrýt běžné fotky“.

## 7. Staré vepsané popisky ve fotkách

Část fotek (celé roky) má v obraze popisek přidaný dříve v editoru. **Vypálené datum se nemění**, řeší se jen popisek.

**Zjištěno:** text je **dole přímo v obraze** (ne na pruhu), většinou na stejném místě a stejným písmem. **Originály bez textu neexistují** → záloha je povinná a nesmí se nikdy mazat automaticky.

1. AI starý text **přečte** a vloží ho jako výchozí podklad popisku (surový diktát).
2. Text se z obrazu **odstraní domalováním** (inpainting) – jen v oblasti textu, zbytek obrazu se nemění.
3. **Šablona oblasti:** protože je text většinou na stejném místě, správce jednou označí oblast pro složku / období a ta se použije hromadně; AI navíc ověří, že je text skutečně uvnitř. Fotky, kde text mimo šablonu přesahuje, se zařadí ke kontrole.
4. Před úpravou se originál přesune do zálohy (`_originaly` vedle fotek nebo nastavená složka); upravená fotka zachová název souboru i všechna metadata.
5. Uživatel vidí náhled **před / po**; hromadně: mřížka výsledků, nevyhovující se jedním klikem vrátí z originálu.
6. Možnost kdykoli obnovit originál z aplikace.

## 8. Bezpečnost a soukromí

**Repozitář je veřejný – nesmí do něj přijít žádný klíč, heslo ani osobní fotografie.**

- API klíče se ukládají jen na počítači uživatele: **Správce pověření Windows** nebo šifrovaně přes **DPAPI** v `%APPDATA%\Fotoalbum`.
- Konfigurace v repozitáři obsahuje jen ukázku bez hodnot (`*.example.json`).
- `.gitignore` blokuje `.env`, `*.local.json`, `secrets*`, klíče a certifikáty.
- Doporučeno zapnout v GitHubu **Secret scanning + Push protection** (Settings → Code security).
- Testovací fotky v repozitáři jen vlastní / bez osob, nikdy rodinné fotky.
- Fotky se do cloudu posílají jen při akcích, které to vyžadují (čtení / odstranění textu); popisky a diktát se posílají jako text.

## 9. PC jako centrum, tablet jako druhá obrazovka

**Výchozí situace u dědy:** PC, tablet a TV jsou ve **stejné domácí Wi-Fi**. Žádný server u dědy není (Orange Pi i NAS jsou u správce v jiném domě). Fotky jsou **na PC** a **Synology Drive Client** je průběžně zálohuje na NAS správce. Děda nic nezapíná ani nenastavuje – **žádný Tailscale ani VPN**.

### Architektura (schváleno jako směr)
```
                    domácí Wi-Fi u dědy
  Tablet  ───────────────►  PC: aplikace Fotoalbum  ───────────►  TV UE46F5400
  (prohlížeč / aplikace)    • originály fotek + databáze          (DLNA snímky)
                            • vestavěný server v síti
                            • AI klíče, zápis metadat
                                     │ Synology Drive Client (už existuje)
                                     ▼
                         NAS u správce: záloha fotek + záloha databáze
```
- **PC je jediný zdroj pravdy.** Žádná obousměrná synchronizace databází → žádné konflikty.
- **Tablet se připojuje k PC** v domácí síti a pracuje přímo s jeho daty (procházení, popisky, čtecí režim, promítání na TV). Podmínka: **PC musí běžet** (aplikace může běžet minimalizovaná / v oznamovací oblasti a startovat s Windows).
- Párování tabletu s PC jednou při instalaci (správce naskenuje QR kód z PC). Server poslouchá jen v domácí síti a přijímá jen spárovaná zařízení.
- **Probuzení PC z tabletu (Wake-on-LAN):** PC je připojené kabelem → když PC spí, tablet zobrazí „Počítač spí – Probudit“ a jedním stiskem ho probudí. Správce jednou zapne WoL v BIOSu a v ovladači síťové karty.
- Tablet bez PC: v první verzi nepodporováno. Případně později „vzít složku s sebou“ (offline kopie + odeslání změn po návratu).

### Záloha na NAS
- Popisky jsou v metadatech JPG → Synology Drive je zálohuje automaticky spolu s fotkami.
- Databáze aplikace (diktáty, historie, stavy, pozice) se **neukládá živá do synchronizované složky** (riziko zálohy rozepsaného souboru). Aplikace pravidelně a při zavření vytvoří **konzistentní zálohu** do `_fotoalbum/zaloha/` uvnitř zálohované složky (posledních N kopií).
- Složka `_originaly` (originály před odstraněním vepsaného textu) se zálohuje také.
- **Ověřit nastavení Synology Drive** (zatím neznámé): v Synology Drive Client na PC je u úlohy uveden typ **„Synchronizace“** (obousměrná) nebo **„Zálohování“** (jednosměrná).
  - Při synchronizaci se smazání fotky na PC promítne i na NAS → na NAS zapnout **verzování** a **koš** (Synology Drive Admin Console → Týmová složka / Moje Drive → Verzování), případně přidat jednosměrnou zálohovací úlohu.
  - Fotky „Ke smazání“ jdou z aplikace jen do koše Windows; obnova z NAS je druhá pojistka.

### AI a klíče
- Klíče jen na PC (šifrovaně, DPAPI). Tablet posílá požadavky přes PC → klíče nikdy na tabletu.

## 10. Technologie (rozhodnuto v etapě 1)

- **.NET 10 (LTS)**, C#.
- **Fotoalbum.Core** – knihovna fotek, databáze **SQLite** (Microsoft.Data.Sqlite), zápis/čtení metadat **ExifTool** (argumenty přes UTF-8 soubor, diakritika v cestách i textech), náhledy **SkiaSharp** (MIT; respektuje EXIF orientaci).
- **Fotoalbum.Server** – ASP.NET Core minimal API + webové rozhraní (HTML/CSS/JS bez frameworku, přibalené v knihovně). Poslouchá jen na `127.0.0.1`, náhodný port, jednorázový klíč v cookie. Pro tablet se později zapne poslech v domácí síti s párováním (kap. 9).
- **Fotoalbum.Desktop** – WinForms okno s **WebView2**, koš Windows, výběr složky dialogem, jedna instance, zavření přes souhrn mazání v rozhraní.
- Sestavení: GitHub Actions – testy na Linuxu, samostatný balíček pro Windows (win-x64, bez instalace .NET) + ExifTool.
- Popisek se zapisuje do XMP `dc:description`, IPTC `Caption-Abstract` (+ `CodedCharacterSet=UTF8`), EXIF `ImageDescription`. Texty, které do popisu vkládají fotoaparáty (např. „OLYMPUS DIGITAL CAMERA“), se nepovažují za popisek.
- Ukládání: databáze okamžitě, do fotky ~3 s po posledním psaní, při přechodu na jinou fotku a při zavření. Rozpracovaný text (`isDraft`) se do fotky nezapisuje.
- Řazení fotek ve složce: podle data pořízení (EXIF), pak podle názvu.
- Složky začínající `_` nebo `.` a systémové složky Synology (`@eaDir`, `#recycle`) se nezobrazují.
- Otočení fotky se zatím ukládá jen v aplikaci (do souboru se nezapisuje).
- AI: cloudové služby volané z PC (klíče jen na PC, šifrovaně).

### Etapy
1. **MVP – hotovo** (čeká na vyzkoušení ve Windows): strom složek, miniatury, velká fotka, ruční popisek, automatické ukládání do metadat, označení ke smazání, stavy „bez popisku“ a pokračování (2.5), záloha databáze, lokální server + webové rozhraní.
2. **Diktování a AI – implementováno, čeká na test se skutečným klíčem:** 🎤 Diktovat (přepis po větách), ✨ Korektura, hlasové úpravy („Diktovat úpravu“ → „Použít úpravu“), nadpis od AI, značka „✍ Jen ruční text“, dotaz při odchodu bez korektury, slovníček, délka popisku, útrata; vše vratné tlačítkem Zpět. Klávesa F2 = diktovat. Diktuje se do pole pod fotkou, „Schválit a další fotka“ (2.10).
3. **Úvodní texty alb a vyhledávání psaním i hlasem – implementováno** (2.11, 2.13); samostatná Knihovna zrušena.
4. Staré vepsané popisky: přečtení a odstranění (kap. 7).
5. **Čtecí režim – implementováno:** hlavní obrazovka s dovolenými a vyhledáváním (2.11), obě varianty čtení (2.3). Plánováno: „Pustit na televizi“ (2.3.1) a DLNA server pro TV (2.3.2).
6. Tablet jako druhá obrazovka PC (kap. 9): poslech v domácí síti, párování QR kódem, probuzení PC.
7. **Stream Deck Mini a místo z GPS v Pracovně – navrženo (2.16)**, pořadí v 2.16.3. Vzhled aplikace zůstává; program jde plně ovládat i bez Stream Decku.

## 10.1 Zkušební varianta pro snadnější ovládání (13. 12. 2026)

- Samostatné sestavení s prázdným souborem `preview.flag` vedle programu nemění automatické spouštění ve Windows. Sdílí knihovnu a nastavení s instalovanou verzí. Spouští se jen jedna verze současně.
- V nastavení lze přepínat jednoduché (výchozí, hlavní obrazovka s roky – změna 26. 12. 2026) a původní rozhraní se stromem složek nad stejným katalogem. Volba přežije restart; volba uložená verzí 0.4.0 a staršími se jednou nahradí výchozí. Jednoduchá varianta přímo pojmenuje popisování a prohlížení, zvýrazní hlavní akce a nabídne vedle dovolených i další alba.
- Čtení přeskočí prázdný úvod při listování a přehrávání. Na celé obrazovce bude dostupný návrat myší. Vyhledávání má opakovaně využívat připravené údaje.
- Automatické určení polohy je opět výchozí pro popisované fotky (2.16.9). Po prvním neprázdném psaném nebo přepsaném textu jde zmenšený náhled do AI. Pouhé otevření, zapnutí mikrofonu, prohlížení a přeskočení prázdné fotky dotaz nespustí. Správce může automatiku vypnout. Stejný hledaný výraz není třeba opakovaně posílat AI.
- Vyzkoušet přímé promítání z PC dle 2.3.1. Po výběru přijímače zpřístupnit jen aktuální dočasný snímek vybrané TV, po ukončení přenos zavřít. Alternativou je zrcadlení obrazovky. Server alb podle 2.3.2 a párování tabletu zůstávají na později.

### 10.1.1 Návrh živých tlačítek Stream Deck Mini (13. 12. 2026)

Samostatná klikací ukázka `streamdeck/navrh.html` slouží k posouzení vzhledu a změn funkcí. Stávající doplněk, profily a zkratky zůstávají beze změny. Šipky jsou vždy nahoře po stranách. Horní prostřední tlačítko ovládá mikrofon nebo přehrávání alba. Při nahrávání je dostupné jen zastavení. Korektura je volitelná a není na prázdné fotce. Při čtení spodní řada nabízí návrat k albům, zobrazení na celé obrazovce a TV. Přijímač vybírá uživatel na počítači. Barva je vždy doplněna tvarem a textem. Před nasazením ověřit čitelnost na skutečných tlačítkách.

### 10.1.2 Výběr fotek podle roku (13. 12. 2026)

- V jednoduchém ovládání nahradí strom v obou záložkách obrázkový výběr. Při spuštění se nabídnou roky od nejnovějšího a návrat k poslední práci. Původní vzhled včetně stromu lze vrátit v nastavení. Výběr podle roků je výchozí ve všech sestaveních, i ve vydané stabilní verzi (26. 12. 2026).
- Rok vychází z data pořízení v katalogu, jinak z nejbližšího názvu složky s rokem. Zbytek patří pod „Bez roku“. Složka s více roky se nabídne v příslušných letech. Během prvního načítání se zařazení zpřesňuje. Výběr nemění uspořádání souborů.
- Dlaždice roku ukáže místní náhledy, počet fotek a příklady alb. Po výběru roku jsou na jedné úrovni alba (např. Léto, dovolená). Pokud se album skládá z více složek, vpravo se nabídnou všechny složky s vlastními fotkami bez dalšího rozbalování, včetně fotek přímo v albu. Jediná složka se otevře rovnou. Ve Čtení lze také otevřít celé album.
- Po výběru se otevře popisování nebo prohlížení. Při návratu zůstane zachovaný výběr. Popisek se před odchodem uloží. Náhledy i souhrny se vytvářejí bez AI.

### 10.2 Fotokronika na 10″ tabletu (18. 12. 2026)

- Android jako klient PC v domácí síti podle kap. 9. Společná alba, pozice, historie, popisování, korektura, hledání a čtení. Správa počítače, klíče, server, import z SD karty a vysypání označených fotek do koše zůstávají na PC.
- Zachovat vzhled a názvy z PC, výběr podle roků, velké dotykové ovládání v obou orientacích. Hlavní akcí je diktování v češtině, ruční psaní je doplňkové. Nabídnout přepis v zařízení podle dostupnosti a stávající přepis přes PC.
- Z čtení snadno spustit promítání přes PC na TV, listovat, přehrávat automaticky a zastavit. Volitelně připojit Stream Deck Mini dle 2.16 přímo k tabletu přes USB (podporované USB ID 0FD9:0063, 0090 a od 22. 12. 2026 i 00B3 – Mini ve variantě, kterou má správce).
  - **Stream Deck na tabletu vypadá a funguje stejně jako na PC** (22. 12. 2026): tablet používá stejný stav (`deckState`), stejné příkazy (`command`) a stejné kreslení tlačítek (ikony, barvy, čárkované rámečky) jako doplněk pro PC; kreslí je `ui/deckview.js` (kopie vzhledu z `streamdeck/plugin/…/plugin.js`, při změně vzhledu upravit obojí). Okna s volbami, výběr roku/alba, popisování i čtení mají na tabletu tytéž klávesy jako na PC.
  - **Vybraná dlaždice (roky, alba) je při pohybu tlačítky Stream Decku na obrazovce vždy zvýrazněná** (třída `pick-cur`, nezávisle na tom, zda má WebView fokus).
- Cílový tablet je Chuwi HiPad s Androidem 8, 10,1″, 1920 × 1200, 3 GB RAM. Prohlížení na tabletu používá zmenšené snímky z PC. U starého WebView nabídnout aktualizaci.
- Tablet má internet. Výchozí české diktování využívá přednostně službu Google v Androidu pro popisky, úvody i hledání. Offline přepis není potřeba. Při nedostupnosti Google lze využít systémovou službu nebo přepis přes PC. Zachovat ruční volbu přepisu přes PC a samostatnou korekturu AI.

- Na úvodní obrazovce před párováním umožnit zkoušku českého diktování bez uložení do alba. Předem upozornit na případné odeslání hlasu systémovou službou.

- **Rychlejší načítání fotek na tabletu** (22. 12. 2026): podle `pomale.log` trvá první vytvoření náhledu (640 px) nebo zmenšeného snímku (1920 px) na PC často 3–30 s, tablet tedy čeká na PC, ne na síť. PC proto po otevření složky na pozadí postupně (jedna fotka po druhé, s nízkou prioritou, od poslední rozdělané fotky dopředu, nejvýše 80 fotek) připraví náhledy do mezipaměti, takže jsou při listování hotové. Pro tablet se připravuje i zmenšený snímek 1920 px. Připravování se zruší, jakmile se otevře jiná složka. Originály se nemění.
  - **Miniatury ve fotopásu se načítají na pozadí** (22. 12. 2026): nejdřív viditelné, potom všechny ostatní od aktuální fotky směrem ven, nezávisle na posouvání prstem. Neúspěšné miniatury se samy zkusí znovu (až čtyřikrát se zpožděním), nezůstanou prázdné do dalšího posunu.
  - **Gesta při prohlížení na tabletu** (22. 12. 2026): v Pracovně i ve Čtení listuje tah prstem vlevo (další) a vpravo (předchozí fotka), dva prsty fotku přibližují (až 6×), po přiblížení ji jeden prst posouvá a dvojité klepnutí vrátí původní velikost. Při přiblížení tah nelistuje. V Pracovně se tah doleva chová stejně jako tlačítko Další: fotku bez popisku označí „bez popisku“ a přejde dál; tah doprava jen vrátí předchozí fotku, nic neoznačuje.
  - **Mezipaměť fotek v tabletu** (22. 12. 2026, APK 0.3.3): náhledy a zmenšené fotky se po prvním stažení z PC ukládají do mezipaměti aplikace na tabletu (nejvýše 400 MB, nejstarší se mažou), takže se opakovaně zobrazené fotky načtou hned, bez PC a wifi. Originály ani popisky se do mezipaměti neukládají.
  - **Sjednocené názvy stavů** (22. 12. 2026): značka na velké fotce i značka nad polem popisku se jmenují stejně – zelená **Popsáno** (i po korektuře), modrá **Ruční popis** (dříve „Popisek už je“ / „Jen ruční text“). Značka nad polem popisku je u fotky zbytečná, proto se ukazuje jen při diktování („● Diktujete …“).

## 11. Otevřené otázky

1. Ukázkové fotky (2–3) s vepsaným textem pro test čtení a odstranění – dodá uživatel soukromě, ne do repozitáře.
2. Výběr konkrétní služby pro přepis řeči a pro inpainting (po testu na ukázkách).
3. Synology Drive u dědy: typ úlohy (synchronizace / zálohování) a zapnuté verzování na NAS.
4. Na Chuwi HiPad ověřit české diktování, verzi WebView, USB OTG a napájení Stream Deck Mini.
5. Ukládá dědův fotoaparát GPS? Ověřit `exiftool -gps:all` na několika fotkách (2.16.2).

**Vyřešeno:** tablet = Android; PC připojené kabelem (Wake-on-LAN); TV má Screen Mirroring i AllShare.
