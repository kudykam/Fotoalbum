# Jak vyzkoušet Fotokroniku

1. U hodin ve Windows klikněte pravým tlačítkem na ikonu Fotokroniky a zvolte **Ukončit**. Zavření samotného okna nechává aplikaci běžet.
2. V projektu otevřete `bin\Fotokronika-Roky\Fotoalbum.exe`. Tato lokální kopie vyžaduje nainstalovaný .NET 10 pro Windows a ASP.NET Core. Soubor `preview.flag` ponechte vedle programu, aby se testovací kopie nezařadila mezi programy spouštěné s Windows.
3. V **Popisovat fotky** nebo **Prohlížet alba** vyberte rok a album. Má-li víc částí, vyberte obrázek složky vpravo. Při prohlížení lze zvolit také **Prohlížet celé album**. Pokud má album jedinou složku s fotkami, otevře se hned.
4. V editoru se tlačítkem **Vybrat složku** vrátíte k výběru. Na přehledu let je po první práci dostupné **Pokračovat v popisování**. V otevřeném albu šipky listují, Esc opustí celou obrazovku a další Esc vrátí přehled.

Rok se bere z data pořízení, případně z názvu složky nebo jejího nadřazeného adresáře. Zbývající fotky hledejte pod **Bez roku**. Při prvním průchodu knihovny se data doplňují. Tlačítko **Obnovit přehled** znovu načte seznam. Fotky zůstávají na původním místě.

Původní strom vrátíte vypnutím **Jednoduchého ovládání** v nastavení přes ozubené kolo nebo Ctrl+Alt+S. Pro návrat k původnímu programu ukončete zkušební kopii u hodin a spusťte běžnou ikonu. Obě verze sdílejí katalog, nastavení i skutečné fotky. Provedené úpravy popisků tedy zůstanou.

## Televize Samsung UE46F5400

Na stejné domácí síti zapněte TV a povolte AllShare. V otevřeném albu stiskněte **Pustit na TV** a vyberte vlastní televizor. Pokud se Windows zeptá na přístup k síti, povolte ho jen v důvěryhodné soukromé síti. Vyzkoušejte fotku na výšku, skrytí popisku, přehrávání a **Ukončit promítání**. PC musí zůstat zapnuté.

TV dostane právě zobrazovaný snímek 1920 × 1080. U dlouhých textů se vejde šest řádků, zbytek je označen třemi tečkami. Celý text zůstane v albu. Kompatibilitu se skutečnou televizí je třeba ověřit. Pokud se TV nenajde, zkuste na ní zdroj **Screen Mirroring** a na počítači s podporou bezdrátového displeje **Windows + K**. Zrcadlení ukazuje i ostatní okna a oznámení.

## Útrata za AI

- Automatická poloha je v této verzi opět předvolená. Po zadání textu nebo přepisu řeči odešle zmenšený náhled fotky do AI, pokud je nastavený klíč a fotka ještě nemá uložené místo. Lze ji vypnout v nastavení AI. Při pouhém vybírání roku, prohlížení nebo přeskočení prázdné fotky se poloha nezjišťuje.
- Běžné psané hledání probíhá místně. Enter u víceslovného výrazu může zapojit AI. Opakování posledního stejného dotazu ve stejném přehledu využije jeho odpověď.
- V nastavení AI porovnejte přepis, korektury a určování polohy podle počtu požadavků a ceny. Pro srovnání použijte cenu za 100 dokončených fotek se srovnatelnou délkou diktátu. Při výběru levnějšího modelu sledujte i chyby ve jménech a počet nutných oprav.
- Další možnou úsporou je doplnit nejprve místní čtení GPS podle části 2.16.2 specifikace a odhad z obrázku ponechat jen fotkám bez souřadnic.
