# AgOpenGPS 6.9.1 – közösségi build / community build

> [!WARNING]
> **NEM HIVATALOS közösségi build – UNOFFICIAL community build.** Nem az AgOpenGPS csapat adta ki, a hibákat itt jelezd. · Not released by the AgOpenGPS team, report problems on this fork.

**Letöltés / Download:** lent az *Assets* alatt / below under *Assets* – `AgOpenGPS_<verzió>_Setup.exe` (telepítő / installer) vagy / or `AgOpenGPS_<verzió>.zip`.

<details>
<summary><b>🇭🇺 Magyar leírás – kattints a kinyitáshoz</b></summary>

**Ez egy NEM HIVATALOS, közösségi build.** Nem az AgOpenGPS csapat adta ki. A hivatalos 6.8.6 kiadásra, a `develop` ág még ki nem adott javításaira és a `tracksForTC` ág saját fejlesztéseire épül. Használat előtt olvasd el az alábbi listát, és először szimulátorban vagy biztonságos körülmények között próbáld ki. A hibákat a fork oldalán jelezd, **ne** a hivatalos AgOpenGPS csapatnak.

## Mi új a 6.9.0 óta
- **D forduló**, negyedik fordulóstílusként, és legkisebb fordulósugár minden fordulónál
- **Easy Drive** gomb a főképernyőn, gyors AB egyenes, megmarad a betöltött munkaeszköz
- **Kormánynapló** a méréshez és hibakereséshez
- **Faültetés:** szakaszvezérlés a vonalaknál
- **MTZ és Zetor** a járműképek között
- **AgIO:** az NTRIP-kapcsolat létrejöttekor azonnal elküldi a pozíciót
- **Javítások:** a szimulátor a beállított tengelytávval fordul, a távoli vonal a jó oldalon jelenik meg, áttekinthetőbb munkaeszköz-beállítások

A részletek lent, a teljes listában vannak.

## Újdonságok

### U-kanyar (forduló)
- **Spirál forduló** – az U / K stílus mellett új harmadik stílus. Mindig a jelölő nyila szerinti irányba fordul, és minden fordulónál változtatja a kihagyást: balra fordulva eggyel többet hagy ki, jobbra fordulva eggyel kevesebbet. A számláló a kihagyás-mezőben beállított értékről indul.
<img width="312" height="117" alt="image" src="https://github.com/user-attachments/assets/588261ff-86d1-45f1-8198-3b4c6a9814cd" />

- **D forduló** – negyedik stílus az U / K / spirál után, saját ikonnal. Egyenesen megy ki a sorból, és a forduló széles része teljes egészében a következő sor felőli oldalra esik, így az elhagyott sor oldala szabad marad. A kiállás íve, a beállás íve és a túlnyúlás külön-külön, a kormánybeállítások „D" fülén állíthatók, rajzzal, munkaeszközönként. A két ív az U forduló sugarához képest nagyobb vagy kisebb lehet, és vele együtt változik. Ha egy helyen nem fér el, a program a szokásos U fordulót készíti. A teteje a táblavéggel párhuzamosan halad, ferde szélnél is. A túlnyúlás mínuszban az elhagyott sor oldalára esik, és kérhető, hogy az oldalát, a méretét vagy a sima U fordulót a táblavég szöge szerint válassza ki a program.
- **Legkisebb fordulósugár** – a program egyik fordulónál sem használ kisebb sugarat annál, amit a gép be tud kormányozni. A határt a tengelytávból és a legnagyobb kormányszög 90%-ából számolja.
- **Kihagyás gomb (bal alsó sarok)** – most mutatja a következő kihagyást és a fordulás irányát (nyíl). Spirálnál a számlálót, a váltakozó kihagyásnál az „N / N-1" párost (a következő kiemelve), a munkált nyomok módnál a kiválasztott kihagyást. A számok ugyanazok, mint a kihagyás-mezőben (0 = a szomszédos nyom). Spirálnál a gombra koppintva újraindul a spirál.
<img width="195" height="85" alt="image" src="https://github.com/user-attachments/assets/18d52f74-6136-42db-ad5c-cff986f65d8f" /><img width="222" height="91" alt="image" src="https://github.com/user-attachments/assets/3ea21da5-1e98-4732-aa5b-ce1c8f74460d" /><img width="195" height="87" alt="image" src="https://github.com/user-attachments/assets/064533d7-45dc-47dc-88f2-d39efddc9777" />

- **Automatikus kihagyás a már megművelt nyomokra** – a program most a festett (lefedett) terület alapján dönt: egy nyom „megművelt", ha a lefedési cél (legalább 50%, legfeljebb 95%) szerint le van fedve. Így akkor is működik, ha a tábla felét kézzel vezetted végig. Minden forduló megjelöli a nyomot, amit elhagy, a kézi fordulás gomb is. A lefedettségi térkép háttérszálon készül, az első ilyen fordulóvonal a táblán kicsit később jelenhet meg.
<img width="195" height="80" alt="image" src="https://github.com/user-attachments/assets/fd5e609b-8734-4800-a4f6-201fd4200732" />

- **Munkaeszköz-eltolás a fordulóvonalon** – az eltolt munkaeszköz kilóg a jármű egyik oldalán. A fordulóvonal mostantól a forduló irányától függően eltolódik (a jármű szélességét a „nyomtáv" beállításból veszi), így a kilógó oldal nem éri el a kerítést.
<img width="400" height="300" alt="image" src="https://github.com/user-attachments/assets/c4b94115-f7cf-473a-b15f-c1ed9ae057c0" />
<img width="437" height="322" alt="image" src="https://github.com/user-attachments/assets/f9823595-d97d-4f2e-adc2-cce13de4e008" />


- **Kattintható nyomszámok (0–9)** – a Beállítások > Megjelenítés alatt bekapcsolható („Pass Numbers”). A jármű mindkét oldalán a szomszédos nyomokra 0–9 számokat rajzol, 10 méterenként, 60 m-re előre és hátra. A szám ugyanaz, mint a kihagyás-mezőben (0 = a szomszédos nyom). Egy számra koppintva a kihagyás erre az értékre áll, és a tervezett forduló azonnal frissül; a másik oldalon lévő számra koppintva a forduló iránya is átvált. A következő forduló oldala világosabb, a kiválasztott kihagyás sárga. Váltakozó vagy munkált nyomok módban a 0 visszakapcsol normál kihagyásra.
- **Távolság a tábla széléig fordulósáv nélkül** – ha a „Fordulósáv távolság” be van kapcsolva, de nincs fordulósáv (vagy ki van kapcsolva), a számláló most is látszik: bekapcsolt U-kanyarnál a fordulóvonalig („Turn:”), egyébként a tábla határáig („Edge:”) mér. A hangjelzés ugyanúgy működik.

### Easy Drive
- **Easy Drive gomb a főképernyőn** – az EASY DRIVE gomb a bal oldali sáv alján van, nem kell a menüben keresni. A szélesség megadása után indulhat a munka, tábla létrehozása nélkül.
- **Gyors AB egyenes** – egyetlen nagy A/B gomb: A pont, B pont (legalább 1 m után), és kész a vonal. Easy Drive közben a főképernyő gombja „+", azzal bármikor új AB egyenes vehető fel. Görbe és A+ a nyomok menüjéből készíthető.
- **Megmarad a betöltött munkaeszköz** – az Easy Drive a betöltött eszközprofillal indul (szakaszok vagy zónák, eltolás, átfedés). A szélesség, a forgópont távolság és a vontatott mód az induló ablakban, csak erre az alkalomra módosítható.

### Egyéb
- **Irány szűrő (VTG)** – új csúszka az Irány beállításoknál (egyantennás csoport), 0–98%. Azt adja meg, hogy az előző irányból mennyi marad meg: 0% = az új értéket használja változtatás nélkül, 30% = 30% régi + 70% új. Körkörösen számol (359° és 1° átlaga ≈ 0°), és megállás után újraindul. **Sorvezetős** (lightbar) traktoroknál a hepehupás talajon ugráló irányt nyugtatja. Alapértéke 0, tehát semmi sem változik, amíg nem használod. Csak a VTG-alapú irányra hat.
<img width="1232" height="692" alt="image" src="https://github.com/user-attachments/assets/0381f00a-f12b-4088-9dea-6ec93666d2be" />

- **Kormánynapló** – a Beállítások > Megjelenítés alatt bekapcsolható. Minden GPS-ciklusban kiírja a mért és számolt értékeket és a ciklusidőt, induláskor az összes beállítást, utána minden változást (mi, miről, mire, mikor). A szakaszok kért és tényleges állapota és a kiszámolt fordulók íve is benne van. Táblánként egy zip a `Logs` mappában (1 GB fölött a legrégebbiek törlődnek), az oszlopok leírása: `docs/steering-log.md`. Alapból ki van kapcsolva.
- **Régi profilok automatikus átalakítása** – ha nincs új típusú Jármű/Eszköz profil, de vannak régi (`Vehicles` mappa) profilok, az első indításkor mindet átalakítja, az utoljára használtat kiválasztja, a környezeti beállításokat egyszer átveszi, és értesítést mutat.
- **Első és hátsó függesztett eszköz együtt** – például kombinált kaszához, vagy permetezőhöz, aminek elöl van a kerete és egy szakasza hátul. Függesztett eszköznél a Munkaeszköz menüben új oldal van: „Első eszköz is van” (elöl függesztettnél „Egy szakasz a jármű mögött van”) kapcsoló, ennek a szakasznak a szélessége és eltolása; a távolsága a vonóhorog oldalán van. A szakaszok a szokásos oldalon állíthatók, legfeljebb 16: a számára koppintva választható ki, melyik van a jármű másik végén. A helyén zöld 0 látszik: az a többinél kimaradó rész, csak a szélességét kell megadni, 0 is lehet. 8 szakaszig a felső sor helyén kiírja, melyik szám micsoda. Mindegyiknek saját gombja és reléje van. Ez a szakasz a többi színének sötétebb árnyalatával fest. A vezetés a többivel számol, a fogás szélessége a kettő együtt, a megmunkált területbe a közös rész egyszer számít. Eddig csak szimulátorban lett kipróbálva.
- **ISOBUS nyomok PGN** – új PGN a nyomok ISOBUS felé küldéséhez (lásd `docs/pgn-protocol.md`).
- **Windows telepítő** – első ízben van telepítő (`AgOpenGPS_<verzió>_Setup.exe`), magyar és angol nyelvvel. Felhasználónként telepít, választható az asztali ikon és a `Dokumentumok\AgOpenGPS` mappa (táblák, beállítások) telepítés előtti mentése.
- **Telepítő – automatikus indítás és tűzfal** – új opció: az AgOpenGPS a Windows-zal együtt indul (az AgIO-t ő maga indítja). A régebbi AgOpenGPS / AgIO / GPS_Out verziók automatikus indítását kikapcsolja, hogy ne induljon el egy régi példány is. Egy másik opció az AgIO-t és a GPS_Out-ot engedélyezi a Windows tűzfalon magán- és nyilvános hálózatokon is.
- **Kormányzás varázsló** – az „Alapértékek betöltése” most gombos (Button) kormányzás-engedélyezést, bekapcsolt áramérzékelős (Current Turn Sensor) automatikus megszakítást 40%-on és 15-ös proporcionális erősítést állít be. A varázsló összes felirata, gombja és üzenete lefordítható, magyarul már elérhető.
- **Osztott képernyő** – új gomb a navigációs panel alján (a nappali/éjszakai mód és a fényerő gombok mellett). Bekapcsolva a térkép a traktorral és az összes vezetési kijelzéssel (sorvezető, U-kanyar gombok, nagyítás) a képernyő bal felére kerül, a jobb fél üres marad, például a webkamera ablaknak. A szakaszgombok is a bal fél alá rendeződnek. A beállítást megjegyzi.
- **VT gomb** – új „VT” gomb a felső sávban, a töltésjelző bal oldalán. Ha az AgISO Virtual Terminal nem fut, elindítja (az AgOpenGPS mappájából vagy a `C:\Program Files\AgISOVirtualTerminal\bin` mappából). Ha fut, előre hozza; ha már elöl volt, kis méretre teszi, így a gombbal oda-vissza lehet váltani. Indításkor üzenet jelzi, hogy a VT indul, és amikor megjelenik az ablaka, a térkép osztott képernyőre vált.
- **MTZ és Zetor** a járműképek között. A járműbeállítások előnézeti képén mostantól minden traktornál az első kerekek is látszanak, a főképernyővel egyező helyen és méretben.
- **AgShare – csak a változások feltöltése** – a tábla mentésekor már nem tölti fel újra a teljes határt és az összes vezetővonalat, csak azt, ami változott (a határt, illetve a hozzáadott vagy törölt vonalakat). Az első feltöltéskor, vagy ha a felhőben lévő tábla azonosítója megváltozott, a teljes táblát küldi, ahogy eddig. Ha egy táblát a táblaválasztóban törölsz, a felhőből is törlődik. *Köszönet: Richard Klasens, #1256.*
- **Faültetés mód** – új „Faültetés” menüpont a Tábla eszközök menüben. Egy kiválasztott AB vonalhoz párhuzamos vonalhálót épít a megadott rácstávolsággal (alapértéke 4,8 m) és oldalanként megadott számú vonallal, a tábla határára vágva. A szem gombbal ki- és bekapcsolható. Bekapcsolva a térképen a legközelebbi vonalon célkör és a munkaeszköztől odamutató vonal látszik, a térkép bal szélén pedig egy függőleges sorvezető mutatja, milyen messze van menetirányban a következő vonal (LED-enként 5 cm, a távolság számmal mindig látszik): zöld ▲ = még előtted, narancs ▼ = már elhagytad. Az „Előre / hátra tolás” gombokkal a háló menetirányban tolható (lépésköz a vonaleltolással azonos), a középre igazítás gombbal a legközelebbi vonal pontosan a munkaeszközre kerül (a fák nullázása). A „szögkimenet” bekapcsolásával a távolság kormányszögként megy ki a modul felé (PGN). A beállításokat és a tolást a munkaeszköz-profil tárolja. A legenerált vonalak azonnal megjelennek, és a tábla újranyitásakor maguktól visszajönnek.
- **Faültetés – szakaszvezérlés a vonalaknál** – a Faültetés ablakban bekapcsolható: az Auto állású szakaszok minden vonalnál egyszer, rövid időre bekapcsolnak (pl. ültetőgép, jelölő). A bekapcsolás hossza másodpercben vagy méterben adható meg, átkapcsolható. A relé a szokásos előretekintés idejével a vonal előtt kapcsol, a festés a térképen ott jelenik meg, ahol a munkaeszköz ténylegesen áthalad a vonalon. A határon kívül, a fordulósávban, tolatáskor és a minimális sebesség alatt nem kapcsol; a lefedettséget ebben a módban nem nézi.
- **Határ importálása a földhivatali térképről (OENY / HRSZ)** – a Határ ablakban a „HRSZ (OENY)” gombbal a traktor helye körüli földrészletek (helyrajzi számok) betölthetők, és a kiválasztottakból tábla határ lesz; a szomszédos parcellák egy határrá olvadnak össze. Az OENY korábbi letöltési módját a szerver letiltotta, ezért a program most a traktor alatti parcellától indulva a szomszédokat kérdezi le, amíg a keresési méret felén belül van, majd a kimaradt lyukak közepét is. A parcellák már keresés közben megjelennek a térképen, és ki is jelölhetők, a háttérben halványan az OENY ortofotó látszik. Az OENY a határt kb. 2 m-rel kitolva adja vissza; a program ezt visszahúzza, így a határ néhány cm-re egyezik a földhivatali adattal. Sok keresés után az OENY egy percre korlátozhatja a lekérdezéseket – ilyenkor a program kiírja, és magától kivárja.
- **AgIO ISOBUS – új CAN adapterek és állapotjelző** – az ISOBUS fülön új adapterek: CandleLight, Kvaser, Proemion (CANlink Wi-Fi) és CANsub. A Proemion és a CANsub hálózaton csatlakozik, ezeknél a csatornalista helyén egy **Cím** (Address) mező van: IP-cím vagy hostnév, Proemionnál opcionálisan `:port`, CANsubnál `@csatorna` (1–4). Az AgIO főablakában a Machine gomb alá ISOBUS gomb került „TC” felirattal: zöld, amíg az AOG-TaskController fut, piros, ha az ISOBUS be van kapcsolva, de a TC nem fut. Rákoppintva megnyílik az ISOBUS ablak. Az új adapterekhez olyan AOG-TaskController kell, amelyik már ismeri őket.
- **ISOBUS – a tábla mérete a Task Controllernek** – az AgOpenGPS elküldi a TC-nek a megnyitott tábla méretét (külső határ mínusz a belső határok), hogy a gazdálkodási program a feladatot a táblához tudja kötni. A használatához olyan AOG-TaskController kell, amelyik már feldolgozza. *Köszönet: Sujan Dumaru, #1265.*
- **GPS_Out 1.2.5** – az RMC és VTG mondatban kitölti az NMEA módjelzőt, a koordinátákat 8 tizedessel küldi, szimulációban pedig az AgOpenGPS sebességét használja. *Köszönet: Richard Klasens és SK21, #1254.*
- **`$PASHR` mondat** – az AgIO beolvassa belőle az irányt és a dőlést (pl. Trimble, Hemisphere vevők). *Köszönet: aortner, #1222.*
- **Licenc** – a programmal szállított licencszöveg GPLv3 helyett Apache 2.0, a hivatalos AgOpenGPS-szel egyezően (#1238).
- **Hibakereső értékek elrejtése** – a Beállítások > Megjelenítés alatt a „Debug Values” gombbal elrejthető a GPS-lépés távolsága (bal felül), az irányszög (jobb felül) és a rács léptéke (bal alul, „x5”). Alapból látszanak, ahogy eddig. *Köszönet: Richard Klasens, #1230.*
- **Magyar fordítások** – az Easy Drive szövegei, az új beállítások, a kormányzás varázsló és a telepítő magyarul is elérhető.
- **Beállítások, vontatott eszköz** – a kerekek és a munkaeszköz távolságának oldala csak vontatott eszköznél látszik, mert a program csak ott számol vele. A beírt érték megmarad. A traktor forgópont távolsága vontatott eszköznél a munkaeszköz távolságainál is beállítható, nem kell érte a traktor oldalára menni.
- **Omega forduló simítása** – kikerült a beállítások közül, mert 2024 óta semmilyen hatása nem volt. A fordulók nem változnak.
- **Easy Drive gomb** – nyitott táblánál nem látszik, mert ott nem használható.

## Javítások
- **Webkamera ablak** – a tábla váltását már nem akadályozza, nyitva maradhat. Bezáráskor leállítja a kamerát; korábban a kamera és az AgOpenGPS folyamat is életben maradt a program bezárása után.
- **AgIO – Task Controller napló** – a TC kimenete már nem blokkolhatja az AgIO felületét (bővítve a hibakimenet olvasásával is; tesztekkel). *Köszönet: Marek, #1221.*
- **NTRIP kapcsolat** – az ügyfél már nem fogadja el csendben az elutasított kapcsolatot: ellenőrzi a caster válaszát, felismeri azt a casztert, amely „200 OK"-t küld de RTCM adat nélkül lezár, újraoldja a caster nevét (dinamikus DNS), és látható hibaüzenetet ad. *Köszönet: aortner, #1219.*
- **NTRIP – késleltetett adatfolyamú mountpointok (pl. Centipede NEAR / legközelebbi bázis)** – a figyelő (watchdog) most már akkor is nullázódik, amikor a caster elfogadja a kapcsolatot, így az a mountpoint, amely csak a GGA után kezd RTCM adatot küldeni, nem esik végtelen újracsatlakozási körbe. *Köszönet: aortner.*
- **NTRIP internet nélkül** – a caster nevének feloldása (DNS) a háttérben fut. Internet nélkül eddig az újracsatlakozási kísérletek néhány másodpercre megakaszthatták az AgIO-t, és vele az összes modulkommunikációt – erre az időre az automata kormányzás is leállt.
- **Pontok kijelölése nagyított nézetben** – a határ-, rács- és művelőút-szerkesztőben nagyításkor a kattintás rossz helyre került. *Köszönet: MST6170, #1244.*
- **Automata nyomválasztás** – kanyarban és párhuzamos nyomoknál már nem választ rossz nyomot; az eszköz eltolását és a nyom eltolását is figyelembe veszi. *Köszönet: Richard Klasens, #1253.*
- **Vezetővonal a kormányzás kikapcsolása után** – az AB vonal és a görbe azonnal újraszámolódik; eddig az előző nyomon ragadhatott. *Köszönet: Richard Klasens.*
- **Automatikus mentés hibája** – ha a mentés nem sikerül, a vezetővonal frissítése már nem áll le, és a napló megmutatja, melyik lépés hibázott. *Köszönet: Richard Klasens.*
- **Hibás jármű- és eszközprofil** – a napló megmutatja, miért nem tölthető be a profil. *Köszönet: Richard Klasens, #1229.*
- **ISOXML import** – a tábla belső határai (kihagyott területek) importáláskor megmaradnak. *Köszönet: Claniel, #1267.*
- **ISOBUS sebesség** – az AgOpenGPS az aktuális sebességet másodpercenként akkor is újraküldi a TC-nek, ha nem változik, így egy elveszett csomag vagy a TC újraindítása után is helyes marad. *Köszönet: Sujan Dumaru, #1261.*
- **AgIO – UDP fogadás** – az egyszerre érkező UDP-csomagok már nem keveredhetnek össze, és egyetlen fogadási hiba után sem áll le a fogadás. *Köszönet: Sujan Dumaru, #1262.*
- **Új tábla létező névvel** – az Új tábla és a KML-ből ablak most már a feladat megnyitása előtt ellenőrzi, hogy foglalt-e a név. Eddig a „már létezik” üzenet után a meglévő tábla határa és vonalai elveszhettek vagy felülíródhattak. *Köszönet: Sujan Dumaru, #1265.*
- **Hamis „Field Origin" távolság-figyelmeztetés** a tábla bezárása után. *Köszönet: Richard Klasens.*
- **ISOBUS nyomok PGN U-kanyarnál** – bekapcsolt U-kanyarnál a PGN már a forduló indításakor a következő nyom számát küldte, miközben a munkaeszköz még az aktuális nyomon dolgozott. Most a forduló végéig az aktuális nyomot küldi, és csak utána vált a következőre. Megszakított fordulónál az eredeti nyom marad.
- **Régi (v5) táblák AB- és görbe vonalai** – a v5 a vonalakat az `ABLines.txt` és `CurveLines.txt` fájlban tárolta. A 6.3/6.4 még átalakította ezeket, a későbbi verziók azonban nem, így egy v5-ös tábla vonalak nélkül nyílt meg. Indításkor (a profilok automatikus átalakítása után) a program most minden ilyen táblát átalakít `TrackLines.txt`-re, és a tábla megnyitásakor is. A régi fájlok megmaradnak.
- **Forduló beállításai munkaeszközönként** – a 6.9-ben a forduló beállításai minden profilban közösek lettek, így ha az egyik profilban átírtad például a táblaszéltől való távolságot, az összes többiben is megváltozott. Most újra profilonként tárolódnak, a munkaeszköz-profilban: táblaszéltől való távolság, kihagyás, fordulási sugár, hosszabbítás, stílus, simítás és kompenzáció. Munkaeszköz váltásakor az új értékek azonnal érvényesek, a fordulóvonal újraépül.
- **U-forduló be- és kivezető egyenese** – az U alakú (széles) fordulónál a forduló eleji és végi egyenes szakasz a fordulási sugár kb. 1%-ával (5 m-es sugárnál 5 cm, 7 m-esnél 7 cm) a vezetővonal mellett, a forduló belső oldala felé futott. Ezért a forduló indításakor az XTE hirtelen ennyit ugrott, és a traktor belerántott a kormányba; a forduló végén, a vonalra visszaálláskor ugyanez történt. Most mindkét szakasz pontosan a vonalon fut. Az omega fordulót nem érintette.
- **Telepítő – biztonsági mentés** – a Dokumentumok\AgOpenGPS mappa mentése sok táblánál sokáig tartott, és közben a telepítő lefagyottnak tűnt. Most sokszor gyorsabb (egy 300 fájlos mappán 13 másodperc helyett 1), és két külön választható része van: a **beállítások** (profilok, AgIO – gyors) és a **táblák**. Mentés közben a telepítő kiírja, mit ment. A két mentés külön zip fájlba kerül a Dokumentumok mappába (`AgOpenGPS_backup_settings_<dátum>.zip`, `AgOpenGPS_backup_fields_<dátum>.zip`). Egy futó AgOpenGPS / AgIO által nyitva tartott fájl már nem akasztja meg a mentést; ha a mentés mégsem sikerül, a telepítő megkérdezi, folytassa-e.
- **Művelőutak görbe vonalon** – rövid görbe vonalnál a művelőutak kb. 100 m-rel a görbe vége után véget értek, és nem érték el a tábla határát. Most mindkét irányban a határig futnak, ahogy az AB vonalnál. *Köszönet: Richard Klasens, #1237.*
- **Szimulátor** – a beállított tengelytávval fordul. Eddig mindig kb. 2 m-essel számolt, ezért a hosszabb gép a valóságosnál élesebben fordult. Ha az antenna a hátsó tengely előtt van, a gép kanyarban már nem csúszik oldalra: a hátsó tengely gurul a köríven.
- **Távolság a vonaltól** – 32,7 m fölött rossz szám és rossz oldal jelent meg. Most a messzi vonal is a jó oldalon számít. A képernyőn a szám 999 cm-nél (angolszász mértékegységnél 999 hüvelyknél) megáll, a számítás 31 m-ig megy.

## Frissítés előtt olvasd el
- **Munkaeszköz-eltolás:** ha eddig kézzel adtad hozzá az eltolást a fordulótávolsághoz, hogy a kasza ne vigye ki a kerítést most ez kétszer számít. Állítsd újra a fordulótávolságot.
- **Régi profilok:** az automatikus konvertálás automatikusan lefut, ha még egyetlen új típusú Jármű/Eszköz profil sincs. A régi fájlokat nem törli.
- **Irány szűrő:** magas érték késleltetést okoz (kb. 1/(1−szűrő) mérésnyit). Autosteerhez nem javasolt. Sorvezetőhöz igen.
- **Kormányzás varázsló:** az „Alapértékek betöltése” új értékeket ír (Button, áramérzékelő 40%, P erősítés 15). Ha a saját beállításaidat használod, ne nyomd meg.
- **Telepítő:** a „rögzítés a tálcán" opció csak Windows 7/8-on működik; Windows 10/11-en jobb gombbal rögzítsd kézzel.
- **Telepítő – tűzfal:** a tűzfalszabályokhoz rendszergazdai jóváhagyás kell, ezért a telepítő egyszer rákérdez (UAC). Ha elutasítod, a telepítés folytatódik, és leírja, hogyan engedélyezd kézzel.
- **Telepítő – automatikus indítás:** a régi verziók indítási bejegyzéseit csak kikapcsolja, nem törli; a Feladatkezelő > Indítási alkalmazások alatt visszakapcsolhatók.
- **Forduló beállításai:** frissítés után minden munkaeszköz a mostani (közös) forduló-értékekkel indul, semmi sem változik. Utána munkaeszközönként külön állíthatók. Egy kivétel van: ha a beállított fordulósugár kisebb annál, amit a gép be tud kormányozni, a forduló nagyobb lesz.

## Ismert korlátok
- A D forduló, a spirál forduló, a lefedettség-alapú automatikus kihagyás és az eltolás-alapú fordulóvonal **még nem járt éles terepen**, csak szimulátorban lett kipróbálva. Kérjük, jelezd a tapasztalatokat.
- A „megművelt nyomok" jelölései csak a memóriában élnek; újraindítás után a festett terület alapján épülnek újra.
- A hivatalos fejlesztői ág új NTRIP-kliense (#1246, #1255) szándékosan **nincs benne**, a régi, javított NTRIP maradt.
- Az Irány beállításoknál nincs külön VTG választógomb, ehhez a profilban kell VTG-re állítani a forrást.

## Köszönet
Marek (#1221), aortner (#1219, #1222), Richard Klasens, Sujan Dumaru (#1261, #1262, #1265), MST6170 (#1244), Claniel (#1267), SK21, valamint a Weblate fordítók és az AgOpenGPS közösség.

</details>

<details>
<summary><b>🇬🇧 English release notes – click to expand</b></summary>

**This is an UNOFFICIAL community build.** It is not released by the AgOpenGPS team. It is based on the official 6.8.6 release, the not-yet-released fixes on the `develop` branch, and the own work on the `tracksForTC` branch. Read the lists below before using it, and try it in the simulator or under safe conditions first. Report problems on this fork, **not** to the official AgOpenGPS team.

## New since 6.9.0
- **D turn** as a fourth turn style, and a smallest turn radius for every turn
- **Easy Drive** button on the main screen, quick AB line, the loaded implement is kept
- **Steer log** for measuring and finding problems
- **Tree planting:** section control at the lines
- **MTZ and Zetor** in the vehicle pictures
- **AgIO:** sends the position as soon as the NTRIP connection is accepted
- **Fixes:** the simulator turns with the wheelbase that is set, a line far away is shown on the correct side, clearer implement settings

The details are in the full list below.

## What's new

### U-turn
- **Spiral turn** – a third style next to U and K. It always turns the way the marker arrow points and changes the skip on every turn: a left turn skips one more, a right turn one less. The counter starts at the value set in the skip box.
- **D turn** – a fourth style next to U, K and spiral, with its own icon. It leaves the line straight and all of the wide part is on the side of the next line, so the side of the line it leaves stays free. The arc out of the line, the arc onto the next line and how far it goes past the line are set separately on the "D" tab of the steer settings, with a drawing, per implement. Both arcs are larger or smaller than the radius of the U turn, and change with it. Where it does not fit, the normal U turn is made. It runs parallel to the end of the field, also when that is slanted. A negative value puts the wide part on the side of the line it leaves, and the side, the size or a plain U turn can be chosen by the angle of the field end.
- **Smallest turn radius** – no turn uses a radius that is tighter than the vehicle can steer. The limit comes from the wheelbase and 90% of the max steer angle.
- **Skip button (bottom left)** – now shows the skip of the next turn and the turn direction (arrow). For the spiral it shows the counter, for alternate skip the "N / N-1" pair (the upcoming one highlighted), and for worked tracks the skip it chose. The numbers are the same as in the skip box (0 = the next track). Tapping the icon in spiral mode starts the spiral over.
- **Auto-skip of worked tracks** – it now decides by the painted (covered) area: a track counts as worked when it is covered up to the coverage target (at least 50%, at most 95%). This also works when you drove half the field by hand. Every turn marks the track it leaves, including the manual turn button. The coverage grid is built on a background thread, so the first turn line in a field can appear a little later.
- **Implement offset in the turn line** – an offset implement sticks out on one side of the vehicle. The turn line now moves depending on the turn direction (vehicle width is taken from the track width setting), so the side that sticks out stays away from the fence.
- **Clickable pass numbers (0–9)** – turn on in Settings > Display ("Pass Numbers"). Draws the numbers 0–9 on the neighbouring passes on both sides of the vehicle, every 10 m, 60 m forward and back. The number is the same as in the skip box (0 = the next pass). Tapping a number sets the skip to it and the planned turn updates at once; tapping a number on the other side also switches the turn direction. The side of the next turn is brighter and the selected skip is yellow. In alternate or worked-tracks mode, tapping 0 switches back to normal skipping.
- **Distance to the field edge without a headland** – with "Headland Distance" on but no headland (or headland off), the counter is now shown too: it measures to the turn line ("Turn:") when U-turn is on, otherwise to the field boundary ("Edge:"). The warning sound works the same way.

### Easy Drive
- **Easy Drive button on the main screen** – the EASY DRIVE button is at the bottom of the left panel, no need to look for it in the menu. Enter the width and work can start, without making a field.
- **Quick AB line** – one large A/B button: point A, point B (after at least 1 m), and the line is there. During Easy Drive the button on the main screen is "+", to make a new AB line at any time. Curves and A+ are in the tracks menu.
- **The loaded implement is kept** – Easy Drive starts with the loaded implement profile (sections or zones, offset, overlap). Width, hitch length and trailing mode can be changed in the start window, for this time only.

### Other
- **Heading filter (VTG)** – a new slider in the Heading settings (single antenna group), 0–98%. It sets how much of the previous heading is kept: 0% uses the new value as it is, 30% is 30% old + 70% new. It works around the circle (the average of 359° and 1° is about 0°) and starts fresh after standing still. It calms the jumping heading of lightbar tractors on bumpy fields. Default is 0, so nothing changes until you use it. It only affects the VTG based heading.
- **Steer log** – turn on in Settings > Display. Writes the measured and calculated values and the cycle time for every GPS cycle, all settings at the start, and every change after that (what, from, to, when). The state of the sections, asked for and real, and the way of the calculated turns are in it too. One zip for every field in the `Logs` folder (above 1 GB the oldest are deleted), the columns are explained in `docs/steering-log.md`. Off by default.
- **Automatic conversion of old profiles** – if there is no new style Vehicle/Tool profile but there are old ones (`Vehicles` folder), all of them are converted on first start, the last used one is selected, the environment settings are taken over once, and a notice is shown.
- **Front and rear mounted implement together** – for example a mower combination, or a sprayer with its boom in front and one section behind. With a mounted implement there is a new page in the Tool menu: a switch for the front implement (with one mounted in front: for a section behind the vehicle), its width and its offset; its distance is on the hitch page. The sections are set on the usual page, 16 at most: tap the number of the one that is at the other end of the vehicle. A green 0 is shown in its place: that is the part the others leave out, only its width is set and it can be 0. Up to 8 sections, the text in place of the upper row tells what every number is. Each has its own button and relay. That section paints in a darker shade of the section color. Guidance uses the others, the pass width is that of both together, and what both work counts once in the worked area. Only tried in the simulator so far.
- **ISOBUS Tracks PGN** – a new PGN for sending tracks to ISOBUS (see `docs/pgn-protocol.md`).
- **Windows installer** – first time there is an installer (`AgOpenGPS_<version>_Setup.exe`), in English and Hungarian. It installs per user, with optional desktop icon and an optional backup of `Documents\AgOpenGPS` (fields, settings) before installing.
- **Installer – auto-start and firewall** – a new option starts AgOpenGPS with Windows (it starts AgIO itself). Startup entries of older AgOpenGPS / AgIO / GPS_Out versions are disabled, so an old copy does not start as well. Another option allows AgIO and GPS_Out through Windows Firewall on both private and public networks.
- **Steer Wizard** – "Load Defaults" now selects the Button steer enable mode, turns on the Current Turn Sensor automatic cancelling at 40% and starts the proportional gain at 15. Every label, button and message of the wizard can now be translated; Hungarian is included.
- **Split screen** – a new button at the bottom of the navigation panel (next to day/night and brightness). When on, the map with the tractor and every guidance overlay (lightbar, U-turn buttons, zoom) moves to the left half of the screen and the right half stays free, e.g. for the webcam window. The section buttons line up under the left half too. The setting is remembered.
- **VT button** – a new "VT" button in the top bar, left of the charge indicator. If AgISO Virtual Terminal isn't running it starts it (from the AgOpenGPS folder or `C:\Program Files\AgISOVirtualTerminal\bin`). If it is running it brings it to the front, and if it was already in front it minimizes it, so the button toggles back and forth. While the VT is starting a message says so, and when its window appears the map switches to split screen.
- **MTZ and Zetor** in the vehicle pictures. The preview in the vehicle settings now also shows the front wheels for every tractor, in the same place and size as on the main screen.
- **AgShare – upload only the changes** – saving a field no longer re-uploads the whole boundary and every guidance line, only what changed (the boundary, or the added or removed lines). The first upload, or a changed cloud field ID, still sends the whole field as before. Deleting a field in the field picker also deletes it in the cloud. *Thanks: Richard Klasens, #1256.*
- **Tree planting mode** – a new "Tree Planting" item in the Field Tools menu. From a chosen AB line it builds a grid of parallel lines at the given spacing (4.8 m by default) with the given number of lines per side, clipped to the field boundary. The eye button shows or hides it. When on, the map shows a target circle on the nearest line and a line pointing to it from the implement, and a vertical lightbar on the left edge shows how far the next line is along the travel direction (5 cm per LED, the distance is always shown as a number): green ▲ = still ahead, orange ▼ = passed. The "Forward / Back Shift" buttons move the grid along the travel direction (same step as the side shift), and the snap button puts the nearest line exactly on the implement to zero the tree positions. With "Angle Output" on, the distance is sent to the module as the steer angle (PGN). The settings and the shift are stored in the tool profile. Built lines show up straight away and come back by themselves when the field is reopened.
- **Tree planting – section control at the lines** – can be turned on in the Tree Planting window: auto sections turn on once at every line for a short time (e.g. a planter or marker). The on length is set in seconds or meters, switchable. The relay turns on ahead of the line by the usual look ahead time, and the map is painted where the implement actually crosses the line. It stays off outside the boundary, in the headland, when reversing and below the minimum speed; coverage is ignored in this mode.
- **Boundary import from the Hungarian cadastral map (OENY / HRSZ)** – the "HRSZ (OENY)" button in the Boundary window loads the land parcels around the tractor, and the selected ones become the field boundary; neighbouring parcels are merged into one boundary. OENY has disabled its old download service, so the program now starts from the parcel under the tractor and asks for its neighbours while they are within half the search size, then also aims at any gap left uncovered. Parcels appear on the map while the search runs and can be selected right away, with the OENY orthophoto faded in the background. OENY returns each border pushed out by about 2 m; the program pulls it back, so the boundary matches the cadastral data to a few cm. After many searches OENY may throttle requests for a minute – the program says so and waits it out.
- **AgIO ISOBUS – more CAN adapters and a status button** – the ISOBUS tab offers CandleLight, Kvaser, Proemion (CANlink Wi-Fi) and CANsub. Proemion and CANsub connect over the network, so for them the channel list is replaced by an **Address** field: IP address or host name, with an optional `:port` for Proemion or `@channel` (1–4) for CANsub. The AgIO main window has an ISOBUS button with a "TC" label under the Machine button: green while AOG-TaskController runs, red when ISOBUS is on but the TC is not running. Tapping it opens the ISOBUS form. The new adapters need an AOG-TaskController build that knows them.
- **ISOBUS – field size for the Task Controller** – AgOpenGPS sends the size of the open field (outer boundary minus the inner ones) to the TC, so farm software can match a task to its field. It needs an AOG-TaskController build that uses it. *Thanks: Sujan Dumaru, #1265.*
- **GPS_Out 1.2.5** – fills in the NMEA mode indicator in RMC and VTG, sends coordinates with 8 decimals and uses the speed of AgOpenGPS in simulation. *Thanks: Richard Klasens and SK21, #1254.*
- **`$PASHR` sentence** – AgIO reads heading and roll from it (e.g. Trimble and Hemisphere receivers). *Thanks: aortner, #1222.*
- **License** – the license text shipped with the program is Apache 2.0 instead of GPLv3, the same as in the official AgOpenGPS (#1238).
- **Hide the debug values** – the "Debug Values" button in Settings > Display hides the GPS step distance (top left), the heading (top right) and the grid scale (bottom left, "x5"). They are shown by default, as before. *Thanks: Richard Klasens, #1230.*
- **Hungarian translations** – the Easy Drive texts, the new settings, the Steer Wizard and the installer.
- **Settings, trailing implement** – the page with the distance between the wheels and the implement is only shown for a trailing implement, as it is not used for others. The value that was set is kept. The hitch length of the tractor can also be set on the page with the distances of a trailing implement, no need to go to the tractor page.
- **U-turn smoothing** – removed from the settings, it had no effect since 2024. The turns do not change.
- **Easy Drive button** – not shown while a field is open, as it can not be used there.

## Fixes
- **Webcam window** – it no longer blocks changing fields and can stay open. It stops the camera when it closes; before, the camera and the AgOpenGPS process stayed alive after closing the program.
- **AgIO – Task Controller log** – TC output can no longer block the AgIO UI (also reads the error output now; with tests). *Thanks: Marek, #1221.*
- **NTRIP connection** – the client no longer silently accepts a rejected connection: it checks the caster's response, detects casters that answer "200 OK" but close without RTCM data, re-resolves the caster name (dynamic DNS) and shows a visible error message. *Thanks: aortner, #1219.*
- **NTRIP – delayed-stream mount points (e.g. Centipede NEAR / nearest base)** – the watchdog is now reset when the caster accepts the connection, so a mount point that only starts sending RTCM after it gets a GGA no longer falls into an endless reconnect loop. *Thanks: aortner.*
- **NTRIP without internet** – the caster name (DNS) is now looked up in the background. Without internet, reconnect attempts could freeze AgIO for a few seconds, and with it all module communication – autosteer stopped for that time.
- **Selecting points when zoomed in** – in the boundary, grid and tramline editors a click landed in the wrong place when zoomed in. *Thanks: MST6170, #1244.*
- **Auto track** – it no longer picks the wrong track in corners and on parallel tracks, and takes the tool offset and the nudge into account. *Thanks: Richard Klasens, #1253.*
- **Guidance line after switching autosteer off** – the AB line and the curve are recalculated at once; before, they could stay on the previous pass. *Thanks: Richard Klasens.*
- **Failed autosave** – when a save fails, the guidance line no longer stops updating, and the log shows which step failed. *Thanks: Richard Klasens.*
- **Broken vehicle and tool profiles** – the log shows why a profile could not be loaded. *Thanks: Richard Klasens, #1229.*
- **ISOXML import** – inner boundaries (areas left out of the field) are kept on import. *Thanks: Claniel, #1267.*
- **ISOBUS speed** – AgOpenGPS resends the actual speed to the TC once a second even when it does not change, so it stays right after a lost packet or a TC restart. *Thanks: Sujan Dumaru, #1261.*
- **AgIO – UDP receive** – UDP packets that arrive at the same time can no longer get mixed up, and receiving no longer stops after a single error. *Thanks: Sujan Dumaru, #1262.*
- **New field with an existing name** – the New field and From KML dialogs now check whether the name is taken before they open the job. Before, the boundary and the lines of the existing field could be lost or overwritten after the "directory exists" message. *Thanks: Sujan Dumaru, #1265.*
- **False "Field Origin" distance warning** after closing a field. *Thanks: Richard Klasens.*
- **ISOBUS Tracks PGN during U-turns** – with U-turn enabled, the PGN switched to the next track number as soon as the turn was triggered, while the implement was still working the current pass. It now keeps sending the current pass until the turn completes, then switches to the next one. A cancelled turn keeps the original pass.
- **AB and curve lines of old (v5) fields** – v5 stored lines in `ABLines.txt` and `CurveLines.txt`. 6.3/6.4 still converted them, but later versions did not, so a v5 field opened without any lines. On startup (after the automatic profile conversion) every such field is now converted to `TrackLines.txt`, and also when the field is opened. The old files are kept.
- **U-turn settings per implement** – 6.9 made the U-turn settings shared by all profiles, so changing e.g. the distance from the boundary in one profile changed it in every other one. They are stored per profile again, in the tool profile: distance from boundary, skip width, turn radius, extension length, style, smoothing and compensation. Switching the tool applies its values right away and rebuilds the turn line.
- **U-turn lead-in and lead-out lines** – with the U-shaped (wide) turn, the straight parts at the start and end of the turn ran about 1% of the turn radius beside the guidance lines (5 cm with a 5 m radius, 7 cm with 7 m), toward the inside of the turn. When the turn started, the XTE jumped by that much and the tractor jerked the steering to correct; the same happened when it went back onto the line at the end. Both parts now lie exactly on the lines. The omega turn was not affected.
- **Installer – backup** – backing up the Documents\AgOpenGPS folder took a long time with many fields, and the installer looked frozen meanwhile. It is now many times faster (1 second instead of 13 on a 300-file folder) and split into two options: **settings** (profiles, AgIO – quick) and **fields**. The installer shows what it is backing up. The two backups are separate zips in Documents (`AgOpenGPS_backup_settings_<date>.zip`, `AgOpenGPS_backup_fields_<date>.zip`). A file held open by a running AgOpenGPS / AgIO no longer stops the backup; if the backup still fails, the installer asks whether to continue.
- **Tramlines on curves** – on a short curve the tramlines stopped about 100 m past the end of the curve instead of reaching the field boundary. They now run to the boundary in both directions, as on AB lines. *Thanks: Richard Klasens, #1237.*
- **Simulator** – it turns with the wheelbase that is set. It always used about 2 m, so a longer vehicle turned more sharply than in reality. With the antenna ahead of the rear axle, the vehicle no longer slides sideways in a turn: the rear axle rolls along the circle.
- **Distance from the line** – above 32.7 m a wrong number on the wrong side was shown. Now a line far away counts on the correct side too. The number on the screen stops at 999 cm (999 inches with imperial units), the calculation goes up to 31 m.

## Read before upgrading
- **Implement offset:** if you used to add the offset to the U-turn distance by hand, it now counts twice. Reduce the turn distance.
- **Old profiles:** the automatic conversion only runs when there is not a single new style Vehicle/Tool profile yet. It does not delete the old files.
- **Heading filter:** a high value adds lag (about 1/(1−filter) fixes). Not recommended for autosteer.
- **Steer Wizard:** "Load Defaults" writes new values (Button, current sensor 40%, P gain 15). If you use your own settings, do not press it.
- **Installer:** the "pin to taskbar" option only works on Windows 7/8; on Windows 10/11 pin it by hand with a right click.
- **Installer – firewall:** the firewall rules need administrator approval, so the installer asks once (UAC). If you decline, the install continues and explains how to allow them by hand.
- **Installer – auto-start:** startup entries of old versions are only disabled, not deleted; they can be switched back on in Task Manager > Startup apps.
- **U-turn settings:** after upgrading every tool starts with the current (shared) U-turn values, so nothing changes. After that they can be set per tool. One exception: when the turn radius is set tighter than the vehicle can steer, the turn gets larger.

## Known limitations
- The new NTRIP client of the official develop branch (#1246, #1255) is **left out** on purpose; the old, fixed NTRIP client stays.
- The D turn, the spiral turn, the coverage based auto-skip and the offset based turn line have **not been through real field trials**, only the simulator. Please report your experience.
- The "worked tracks" marks live in memory only; after a restart they are rebuilt from the painted area.
- There is no VTG radio button in the Heading settings; to use VTG the source has to be set in the profile.

## Credits
Marek (#1221), aortner (#1219, #1222), Richard Klasens, Sujan Dumaru (#1261, #1262, #1265), MST6170 (#1244), Claniel (#1267), SK21, plus the Weblate translators and the AgOpenGPS community.

</details>
