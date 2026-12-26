# Fotokronika na tabletu

## Chuwi HiPad s Androidem 8

Před prvním párováním aktualizujte v Obchodě Play Chrome a Android System WebView, pokud mají dostupné aktualizace. V aplikaci klepněte na **Vyzkoušet české diktování** a řekněte „Výlet na hory“. Přepsaný text se ukáže na displeji a neuloží se k fotkám. Systémová služba může odesílat hlas na internet. Když tlačítko chybí, tablet nehlásí dostupnou službu rozpoznávání řeči.

Fotokronika 0.3 přednostně používá české diktování Google přes internet. Aktualizujte aplikaci i balíček na PC. V ozubeném kole uvidíte zvolenou službu označenou fajfkou. Pokud se Google nenabízí, ověřte v Obchodě Play, zda je nainstalovaná a povolená aplikace Google. Případně vyberte službu Androidu nebo přepis přes PC. Pro displej 1920 × 1200 aplikace vyžádá z PC snímek s delší stranou nejvýše 1920 pixelů. Pro práci s popisky doporučujeme tablet na šířku.

## První připojení

1. Ukončete předchozí verzi na PC včetně ikony u hodin. Rozbalte celý balíček pro Windows x64 a spusťte `Fotoalbum.exe`. Zkušební vydání sdílí knihovnu a nastavení s instalovanou aplikací. Na první zkoušku použijte kopie několika fotek. Změny popisků se stejně jako na PC zapisují do metadat.
2. V Nastavení zvolte **Připojit tablet**. Pokud se Windows zeptá na přístup k síti, povolte jen soukromou domácí síť. PC přijímá spojení na TCP 48732 z místní podsítě. Port na routeru nepřesměrovávejte.
3. Přeneste `Fotokronika.apk` do tabletu a nainstalujte ji. Zkušební verze je pro Android 8 a novější s aktuálním Android System WebView. V aplikaci povolte fotoaparát a namiřte ho na kód na PC. Kód funguje jednou po dobu pěti minut. Přístup k PC se zapamatuje.
4. Fotokroniku nechte na PC spuštěnou. Při změně adresy PC nebo výměně tabletu vytvořte nový kód. Úspěšné spárování odpojí předchozí tablet. Přístup lze zrušit tlačítkem **Vypnout přístup z tabletu** na PC. Když se nepodaří navázat spojení, ověřte, že zobrazená adresa je adresa domácí sítě a tablet není na Wi-Fi pro hosty.

## Popisky a promítání

- V **Popisovat fotky** zvolte rok a album. Klepněte na **Diktovat**, povolte mikrofon a řekněte popisek. Po přepisu můžete diktovat další větu. **Schválit a další fotka** uloží text na PC. Rozpracovanou fotku neupravujte současně na obou zařízeních.
- Pro hlasový přepis od Googlu není potřeba klíč AI na PC ani stažená čeština. Zvolená služba může zpracovat hlas přes internet. Přepis přes PC a korektury využívají stávající AI a mohou být placené. Nastavení automatického zjišťování polohy na PC platí i při práci na tabletu.
- V **Prohlížet alba** otevřete album a zvolte **Pustit na TV**. Klepněte na název televize. PC jí posílá snímky s popisky přes DLNA. Při více fotkách začne automatické přehrávání. Pro ruční listování stiskněte **Zastavit přehrávání**. Sdílení ukončíte přes **Ukončit promítání**. Televize musí podporovat příjem snímků jako DLNA přehrávač. Samotné procházení složek z TV tuto funkci nezaručuje.
- Volitelný Elgato Stream Deck Mini (USB 0FD9:0063, 0FD9:0090 nebo 0FD9:00B3) připojte přes USB OTG před otevřením aplikace. Povolte přístup k USB. Při nedostatku napájení použijte napájený rozbočovač. Horní řada v editoru ovládá předchozí fotku, mikrofon a další fotku. Spodní řada v editoru: vlevo **Výběr složek**, uprostřed **Určit polohu** (u fotky s textem **Korektura**), vpravo prázdné. Při čtení je vpravo dole TV.
- Tablet nepřebírá správu počítače, import z karty ani přesun fotek do koše. Nepodporuje offline práci ani probuzení PC. Ověření USB, hlasu, fotoaparátu a TV na cílových zařízeních ještě zbývá.

## Sestavení zkušebního APK pro Windows

Z kořene repozitáře spusťte v PowerShellu `./tablet/build.ps1`. Potřebujete Java 21 s keytool a následující soubory v ignorované složce `obj/android`.

- [Android platform 35](https://dl.google.com/android/repository/platform-35_r02.zip) rozbalená do `android-35`
- [Android Build Tools 35](https://dl.google.com/android/repository/build-tools_r35_windows.zip) rozbalené do `android-15`
- [Eclipse ECJ 3.39](https://repo.maven.apache.org/maven2/org/eclipse/jdt/ecj/3.39.0/ecj-3.39.0.jar) uložený jako `ecj.jar`
- [ZXing Core 3.5.3](https://repo.maven.apache.org/maven2/com/google/zxing/core/3.5.3/core-3.5.3.jar) uložené jako `qr.jar` (Apache 2.0)

Výstupem je `bin/Fotokronika.apk`. Skript při prvním spuštění vygeneruje místní zkušební podpis. Pro další aktualizace stejné instalace zachovejte podpisový klíč i heslo soukromě mimo repozitář. Pro distribuci použijte samostatný produkční podpis.
