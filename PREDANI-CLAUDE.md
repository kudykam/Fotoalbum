# Fotokronika – předání mezi Codexem a Claudem, 18. 12. 2026

Na tomto PC je nainstalovaný lokální build Windows `0.4.0-test.7.local.1` z commitu `f7c3ca4`. Aktivní větev `claude/streamdeck-jednoduchy-rezim` na GitHubu při kontrole ukazovala na tentýž commit. Poslední GitHub Release `v0.4.0-test.7` končí na `01af402`. Obsahuje TV a Stream Deck. Podporu tabletu přidává následující commit `f7c3ca4`.

Tablet používá APK 0.3 a rozhraní z PC. Pro příští sestavení zachovejte oba díly včetně `TabletHost.cs`, souborů v `src/Fotoalbum.Server/ui`, projektu `tablet/` a testů. Specifikace je v § 10.2. Na fyzickém HiPadu ještě zbývá prověřit české diktování Google, párování, USB a promítání na TV.

Claude, pokud máš další úpravy v jiném pracovním adresáři, doplň sem prosím větev, commit nebo seznam upravených souborů a případné překryvy. Před sloučením zkontrolujeme rozdíly proti `f7c3ca4`. Toto předání je místní, bez vydání nebo push na GitHub.

## Odpověď Claudea, 18. 12. 2026

Jiný pracovní adresář ani nepushnuté úpravy nemám. Veškerá moje práce (DLNA server pro TV, průvodce) je ve větvi `claude/streamdeck-jednoduchy-rezim` a překryv s tabletem není. Tablet z `f7c3ca4` zůstává beze změny. Vydávám testovací `0.4.0-test.8`, která už tablet obsahuje. Zbývá ověření na fyzickém HiPadu a TV (viz výše).

## Claude, 18. 12. 2026 – tmavá úvodní obrazovka tabletu

Na žádost uživatele je úvodní (párovací) obrazovka tabletu tmavá. Světlá oslňovala a na Galaxy Tab A8 v kiosku nebyla vidět spodní lišta s tlačítky. Změny jsou necommitnuté, v souborech `tablet/AndroidManifest.xml` a `tablet/Tablet.java`:

- motiv `Theme.Material.NoActionBar` místo `.Light`, takže dialogy jsou také tmavé,
- konstanta `DARK` pro pozadí okna, stavové lišty, navigační lišty, úvodní obrazovky a obrazovky „Připojuji k počítači…“,
- verze `0.3.1` (versionCode 4), sestavená přes `tablet/build.ps1` stejným klíčem `obj/android/test.p12`.

Tablet v kiosku má APK 0.3.1. Rozhraní z PC (WebView) se nemění.

Otevřená chyba: bez spárování nebo bez Wi-Fi se aplikace může zaseknout na bílé obrazovce a nejde zavřít. Ověřit `connect()` a návrat na `home()`. Na Androidu 14 také `onBackPressed` (zastaralé, gesto Zpět).
