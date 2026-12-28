# Adaptív kormányzás

Alap: AgOpenGPS 6.9.0 Easy Drive v9.1. Windowson még nem volt lefordítva, traktoron nem volt kipróbálva.

## Javított hibák (mindig aktívak)
- **CGuidance.cs:** Stanley módban, AB vonalon, az AB iránnyal szemben haladva az integrál rossz oldalra tolta a vonalat, és növelte a hibát.
- **CGuidance.cs:** a Stanley integrálnak nem volt felső határa. Most legfeljebb 0,5 m.
- **CGuidance.cs:** Stanley módban, görbén nem frissült az irányhiba értéke.
- **CContour.cs:** Pure Pursuit kontúrnál a hibát az antennától mérte, a célpontot a hátsó tengelytől. Most mindkettő a hátsó tengely.

Az A+, E és D oldal a kormányzás beállítások kis ablakában, a második ikonsorban van.

## Beállítások
Helye: kormányzás beállítások, nyíl a jobb alsó részen (kibontás), "A+" fül. Járműprofilba mentődik.

| Beállítás | Alap | Tartomány | Mit csinál |
|---|---|---|---|
| Adaptív kormányzás | KI | KI/BE | Kikapcsolva a program nem ad korrekciót a számított szöghöz. |
| **Korrekció ereje** | 100% | 0-150 | Egyetlen szorzó a kormányzás erejére, a tehetetlenségre és a növekvő hibára. A többi érték rejtett, az automata hangolás állítja. |
| **Nyugodt visszatérés** | 3,0 | 1,0-5,0 | Milyen kormányválasszal (Hold) jön vissza, ha 8 cm-nél messzebb vagy 3 foknál ferdébben van. Nagyobb: nyugodtabb. Csak akkor hat, ha az alap Hold ennél kisebb. A vonalon marad az alap Hold. |
| **Tartós eltérés** | 100% | 0-200 | Milyen gyorsan tanulja ki, ha a traktor végig a vonal mellett fut (szenzor nullpont, féloldalas húzás). 0: nem tanulja. Dombon és bekapcsolt Integrálnál nem dolgozik. |

## Eszköz a vonalon ("E" fül)
A traktor helyett a munkaeszköz számított közepét viszi a vonalra görbén és határnyomon, külön gombbal AB egyenesen is. A+ nélkül is működik. A munkaeszköz-profilba mentődik. Alapból ki van kapcsolva.

Fontos: a határnyomon a traktor a kanyarban KIFELÉ tér ki, a táblaszél felé. A legnagyobb kitérést ehhez állítsd.

| Beállítás | Alap | Tartomány | Mit csinál |
|---|---|---|---|
| Görbén | KI | KI/BE | Eszközvezetés görbén és határnyomon. |
| Egyenesen | KI | KI/BE | Csak az AB egyenesre hat. Kikapcsolva ott a traktor megy a vonalon, a kék kijelző megmarad. Görbén és határnyomon az eszközvezetés ettől függetlenül működik. |
| Eszköz rátartás | 100% | 0-200 | Mennyire tér ki a traktor. 100% a megadott méretekből számolt érték. Ha az eszköz még levágja a kanyart, emeld. Ha kifelé megy, csökkentsd. |
| Kitérés kanyarban | 100 cm | 0-300 | Ennél jobban nem megy a vonal mellé. Ha több kellene, az "E" fül alján kiírja, mennyi. |

A program kiszámolja a traktor saját nyomvonalát, amelyen haladva az eszköz a vonalon marad, és az ehhez kellő kormányszöget előre kiadja. A Pure Pursuit reakció (Tartás) már csak a maradék hibát javítja, ezért a kanyar pontossága alig függ tőle.
A "Fordulás" azt mutatja, mennyit fordul valójában a traktor a kerékszöghöz képest. Kanyarokban magától megtanulja, és beszámítja.

A felső zöld kijelző mindig a traktor távolságát mutatja, az alatta lévő kék az eszközét. Az "Eszköz kijelző" gombbal kikapcsolható, és eszközvezetés nélkül is használható.
Ha a Reakció kanyarban be van állítva, a kék kijelző alatt "KANYAR" vagy "EGYENES" látszik az éppen érvényes értékkel.
A vonalakhoz a program nem nyúl, azokat az eredeti kód készíti. Ha egy sarok élesebb, mint amit a traktor be tud venni, ott (előtte 8 m-től) az eredeti vezérlés viszi át, és ha az eszköz is túlért rajta, az eszközvezetés folytatja. Kikapcsolva az eredeti vezérlés megy, azonnal.

Túl éles ívnél a traktor kevésbé tér ki. Ha 3 méteren át nem tudja követni a nyomvonalát, az eredeti vezérlés viszi vissza. A robotkormányt nem kapcsolja ki.

Bekapcsolt eszközvezetésnél a kormányparancs legfeljebb 25 fok/s-mal változik (ráállás közben 18), és bekapcsoláskor a kerék pillanatnyi állásából indul, így átvételkor nincs rántás.
A pontos vonószem-távolság és vonórúdhossz (vonószemtől az eszköz tengelyéig) nélkül nem lesz jó. Az eszköz valódi oldalra csúszását a program nem látja.
Fordulóban, tolatáskor, kontúrkövetésnél és rögzített útvonalon nem működik.

## Ráállás a vonalra az eszközzel ("E" fül)
Csak vontatott eszköznél, minden vonaltípuson, a robotkormány bekapcsolása, forduló vagy vonalváltás után egyszer. A program a traktor és az eszköz pillanatnyi helyzetéből és a kerékszögből végigszámol sok lehetséges befordulást, és a legjobbat választja: a traktor ugyanabban az ívben kicsit túlmegy a vonalon, majd visszajön.
A traktor mindig átmegy a vonalon, legalább 30 cm-rel (ha a csúszka ennyit enged), akkor is, ha a robotkormányt még a vonal előtt kapcsolják be. 25 m-nél messzebbről a normál vezetés viszi közelebb, és ott kezdődik az ív.
Ez a befordulás elején dől el, később és magától nem indul újra. Véget ér, amint a traktor és az eszköz is 12 cm-en belül van. Közben a kijelzőn "RAALLAS" látszik. Ha a hely annyira kevés, hogy a traktor a határnál 60 cm-rel vagy az eszköz 30 cm-rel jobban túlmenne, vagy a traktor 1 m-nél jobban letér az ívről, a normál ráállás megy tovább.
A túlmenés felső határa a "Túlmenés ráálláskor" csúszka.

| Beállítás | Alap | Tartomány | Mit csinál |
|---|---|---|---|
| Ráállás | BE | KI/BE | |
| Túlmenés ráálláskor | 60 cm | 0-200 | Ennyivel mehet túl a traktor a vonalon. 0: nincs ráállási ív, az eredeti vezérlés áll rá. |

## Domboldal
Lejtőn a traktor kissé keresztben halad. Ezt az alapprogram kezeli: az IMU irányát folyamatosan a GPS szerinti haladási irányhoz igazítja. Ehhez az A+ nem nyúl.
A dőlésszög 1,5 és 3 foka között fokozatosan átvált: 3 fok felett csak a hirtelen változásokat (kilökés, ráállás) csillapítja, kb. 70% erővel. Ami tartósan fennáll, azt kb. 5 másodperc alatt elengedi, így a traktor ugyanott marad, ahol A+ nélkül. A tanult szögszenzor-eltérést, a húzás kiegyenlítését és az irányellenőrzést lejtőn nem használja, és nem is tanul ott.
Nincs rá külön beállítás, az erejét a Korrekció ereje csúszka szabja meg. A kanyar íve miatti kitérés és a ráállás íve domboldalon is működik.

## Eszköz helye domboldalon
Lejtőn a traktor keresztben áll, ezért ami mögötte van, lejjebb jár, mint ahogy a program számolná. A program ezt a szöget az IMU és a GPS irányának különbségéből tanulja meg: a különbség oda-vissza menetnél előjelet vált, az IMU ismeretlen eltérése nem. Egy oda-vissza menet elég, minden indításkor újra tanulja.
Függesztett eszköznél az egész eszközt eltolja vele, vontatottnál csak a vonópontot. A vontatott eszköz saját lecsúszását nem látja.
A kék kijelző már ezt a helyet mutatja. A Görbén, illetve Egyenesen gombbal a traktor ennyivel feljebb megy, hogy az eszköz közepe legyen a vonalon. Kikapcsolva a kormányzásra nincs hatása.
Ha a traktor hirtelen legalább kb. 2 fokkal jobban csúszik lefelé a megszokottnál, és ez 3 másodpercig tart, a kék doboz alatt megjelenik: NAGY OLDALCSUSZAS. Ilyenkor a doboz a pillanatnyi csúszással számolt helyet mutatja. A kormányzást ez nem módosítja. Ami tartós, azt idővel megszokottnak veszi.
A felső (traktor) kijelző az oldalcsúszás miatti feljebb menést nem számítja eltérésnek, ha az eszköz vezetése be van kapcsolva.
Tévedhet, ha az IMU ferdén van felszerelve, mert akkor a dőlés az irányát is módosítja.

Ráállási ív csak egyenesen vagy egyenletes íven indul. Sarok után megvárja (legfeljebb 12 m-ig), míg a traktor elhagyta a sarkot. Görbén és határnyomon csak bekapcsolt Görbén gombbal.

## Nyugodt ráállás (az A+ része)
Kanyarban nem néz távolabbra és nem erősíti a kormányszöget, mert az befelé vinné a traktort.

Ha a kormányzás reakció (Tartás) 3,0-nál kisebb, a program a vonaltól 8-38 cm között, vagy 3-11° eltérésnél fokozatosan 3,0-ra emeli, és a vonal közelében visszaadja a beállított értéket. Így egyenesben maradhat az 1,3-1,4.

## Irányellenőrzés (az A+ része)
Kanyar után az IMU iránya pár fokot tévedhet. Ilyenkor a traktor a vonal mellett ragad: 2° és 4 m előretekintés 14 cm. A program a hátsó tengely valódi haladási irányát méri kb. 2,5 méteren, és a különbséget levonja. Lejtőn 1,5-3° dőlés között fokozatosan kikapcsol. Állítani nem kell.

## Fél omega forduló ("D" fül)
A kimenő ág egyenes, az egész kihasasodás a következő sor oldalán van. AB egyenesen, görbén, határnyomon és kézi fordulónál is működik. A főképernyő forduló ikonjával is választható (U, K, spirál, D). A munkaeszköz-profilba mentődik.

| Beállítás | Alap | Tartomány | Mit csinál |
|---|---|---|---|
| Kimenő ív sugara | 0 | 0-30 m | Az első, kifelé forduló ív. 1 m alatt az általános fordulósugár érvényes. |
| Nagy ív sugara | 0 | 0-30 m | A visszaforduló ív. |
| Ráálló ív sugara | 0 | 0-30 m | Az ellenív, amellyel a következő sorra áll. |
| Túlnyúlás a soron legalább | 4 m | 0-20 m | Ennyivel megy túl legalább a következő soron. Keskeny fordulónál a sugarak miatt több lehet. |

A kézi forduló nem figyeli a határt.

## Automata hangolás
Bármikor indítható a munka közben, bekapcsolt adaptív kormányzással.
1. "Automata hangolás" gomb. 90 másodpercnyi vonalon haladást mér, a fordulót kihagyja. A kormányt közben nem mozgatja külön.
2. A végén kiírja az eredményt és a javaslatot. "Alkalmaz" beállítja és elmenti, "Elvet" eldobja.
3. "Vissza" visszaállítja az utolsó alkalmazás előtti értékeket.

Egy futás egy csoportot és egy kis lépést állít, ezért ismételd, amíg "Jó" vagy "Ez a legjobb, amit talált" jelenik meg. Hasonló sebességgel, hasonló terepen futtasd. Mérés közben ne állítsd a csúszkákat.

Sorrend:
1. Hidraulika: P-erősítés, min. PWM, max. PWM. Csak akkor, ha a kerék lassan követi a kért szöget, beragad vagy remeg.
2. A+: Kormányzás ereje, Tehetetlenség korrekció, belengésnél a Növekvő hiba is.
3. Pure Pursuit: 10 km/h alatt a Tartás, felette a Sebességtényező. Ha ráálláskor túllendül, a Ráállási tényező.

A Lejtő eltolást is méri, ha 90 másodperc alatt elég különböző dőlésű terepen jár, és bármelyik lépéssel együtt javasolhatja. A lejtő miatti eltolódást nem számítja hibának.
Ha a mérés áll, kiírja az okát (robotkormány ki, 2 km/h alatt, forduló, nincs vonal, nincs GPS).

Az Integrálhoz nem nyúl. Ha egy lépés ront, a legjobb ismert beállításhoz tér vissza, és azt az irányt annál a sebességnél nem próbálja újra. A program újraindításakor ezt elfelejti.

## Átfedések elkerülése
- A vonaltartás, irány, irány előretartás, vonalra állás és max. kormányzási sebesség csúszka kikerült, mert az alapbeállításokkal vagy a kormányzás erejével fedtek át.
- Ha az alap Oldallejtő kompenzáció nem 0, az A+ lejtő korrekciója magától kikapcsol.
- Ha az Integrál nem 0, a Húzás kiegyenlítés kikapcsol, mert ugyanazt végeznék.
- A szenzor nullpont változtatásakor a tanult szögeltérés törlődik.

**Lengésfigyelő:** ha a kormány gyorsan ide-oda leng, a program magától visszaveszi a tehetetlenség-, lejtő- és növekvőhiba-korrekciót, majd lassan visszaadja. Az állapotsorban az "Erő" mutatja, 100% a teljes.


Kikapcsol tolatáskor, rögzített útvonalon és szabad vezetésnél. Fordulóban csak a tanult eltérés marad.

## Érintett fájlok
Új: CSteerAssist.cs, CSteerAutoTune.cs, CToolGuide.cs, CHalfOmega.cs, CToolApproach.cs, CCornerTurn.cs, CToolPilot.cs, CCourseCheck.cs, CSlopeSlip.cs, FormSteer.Assist.cs, FormSteer.Tool.cs, FormSteer.Turn.cs és a hozzájuk tartozó tesztek.
Módosított: CABCurve.cs, CYouTurn.cs, GUI.Designer.cs, CGuidance.cs, CContour.cs, CVehicle.cs, VehicleSettings.cs, ToolSettings.cs, FormGPS.cs, Position.designer.cs, OpenGL.Designer.cs, FormSteer.cs.

## Szimulátor
Az eredeti szimulátor mindig 2 m-es tengelytávval fordult (CSim.cs), a vezérlés viszont a beállítottal számolt, ezért ívben belül ment. Most a beállított tengelytávval fordul. Valódi gépre nincs hatása.

## Éles sarok külső oldala
Az eredeti programban határnyomon, éles sarok külső oldalán nem volt kormányparancs, a traktor egyenesen továbbment (CABCurve.cs, GetCurrentCurveLine). Most a sarokpontot veszi legközelebbinek, és visszafordul a vonalra. A vonalakat ez nem módosítja.

## S-kanyar, nagy szög, tolatás ("E" fül)
- Két ellentétes kanyar között a traktor hosszan elnyújtva vált oldalt, nem 4 méteren belül. Kevesebb kormánymozgás, pontosabb eszköz.
- Ha a traktor vagy a vonórúd 45 foknál ferdébben áll a vonalhoz képest, az eszközvezetés visszavesz, 75 foknál nem dolgozik.
- Tolatáskor a vontatott eszköz számított helye bizonytalanná válik. Előremenetben vonórúdnyi távonként kb. 63%-kal pontosodik. Addig a kék dobozban kérdőjel látszik, a helyzet javítása ennek arányában dolgozik, és a ráállási ív megvárja a 60%-ot.
- Ráállási ív továbbra is csak egyenesen vagy egyenletes íven indul. S-kanyarra tervezve a próbában rosszabb volt, mint a sima eszközvezetés.

## ALAP állás
Az A+ és E oldalon minden csúszka bal széle "ALAP": az a rész nem szól bele a kormányzásba. Onnan fokozatosan erősödik.
- E: ha az Eszköz rátartás VAGY a Kitérés kanyarban ALAP, az eszközvezetés ki van kapcsolva. A Túlmenés ALAP állásban a ráállási ívet kapcsolja ki.
- A+: mindhárom csúszka ALAP állásban ugyanaz, mint a kikapcsolt Adaptív.

## Éles sarok ("E" fül, "Éles sarkon túlmenés")
Ha a vonal sarka élesebb, mint amit a traktor be tud venni (és legalább kb. 60 fokos), a program folyamatosan kiszámolja, hol jönne ki, ha most fordulna. Akkor kezdi a fordulót, amikor már csak a beállított távolsággal menne túl a következő szakaszon. Ekkor a legnagyobb kormányszögig teker, és csak akkor engedi vissza, amikor a traktor már majdnem irányban áll. A sarokból így kimarad egy darab. Kisebb érték: előbb fordul, többet vág le. ALAP: az eredeti vezérlés megy.
A fordulás után a traktor élesen jön vissza a vonalra. Ez nem függ a gép nézőtávjától (Hold, Nyugodt visszatérés). Utána legfeljebb 40 m-en át, amíg az eszköz be nem áll, a traktor akár 1,5 m-re is átmehet a vonal túloldalára, akkor is, ha a Kitérés kanyarban ennél kisebb.
A vonalat nem módosítja. Csak bekapcsolt Görbén gombbal, görbén és határnyomon működik. Alap: 300 cm. A csúszka a nagyon hegyes saroknál is számít: nagyobb értéknél ott is később kezd fordulni. Nagyon hegyes saroknál (kb. 130 fok felett) ennél többre is kimehet, a leghegyesebbeket is ez viszi át. Sarok előtt a traktor nem lendül ki az ellenkező oldalra. Az eszközvezetés éles sarok előtt nem nyit ki az ellenkező oldalra. A sarok utáni visszaállás közben a program már figyeli a következő sarkot.

## Előre számoló eszközvezetés (CToolPilot.cs) - EZ VÁLTOTTA A KORÁBBIT
Bekapcsolt Görbén, illetve Egyenesen gombnál minden pozíciónál végigszámolja a következő 25 métert a traktor, a vonórúd és az eszköz valódi helyzetéből, és azt a kormánymozgást választja, amelynél az eszköz a legkevésbé tér el. A ráállást, a kanyart és az S-kanyart is ez viszi, ezért a fenti, eszközvezetésről szóló régebbi részek (KANYAR/EGYENES, S-kanyar oldalváltás, 45 fokos visszavétel) már nem élnek.
- Kijelző: ESZKOZ, éles sarokban (kb. 60 foktól) SAROK.
- Kitérés kanyarban: ennyit mehet a traktor a vonal mellé, efölött egyre jobban ellenáll. Szűk ívhez és hosszú vonórúdhoz több kell: kitérés = gyök(sugár2 + vonórúd2) - sugár.
- Eszköz rátartás: 100% teljes, ALAP az eredeti vezérlés, közte a kettő keveréke.
- Túlmenés ráálláskor és a Ráállás gomb csak akkor számít, ha az AB egyenesen az Egyenesen gomb KI van kapcsolva.
- 8 m-nél messzebb, vagy 90 foknál ferdébben az eredeti vezérlés viszi közelebb.

## Kijelző gomb ("E" fül), három állás
- BE: az eszköz távolsága a vonaltól, és a NAGY OLDALCSUSZAS figyelmeztetés.
- csúszás: csak a figyelmeztetés, vonal nélkül és kikapcsolt eszközvezetésnél is.
- KI: egyik sem.

A figyelmeztetéshez a programnak indítás után meg kell tanulnia a szokásos keresztben menést: lejtőn, egyenesen, oda és vissza.

## Méretek
Az eszközvezetés a beállított méretekkel számol: hátsó tengely - forduló csapszeg, csapszeg - eszköz tengelye, munkapont a tengelyhez képest, és két tagnál az első tag hossza. Az éles sarok fordulójának kezdete csak a traktortól függ.

## Új traktorok
MTZ és Zetor a jármű képei között (Beállítások, jármű). A képek a program saját sablonjából készültek: ResourcesBrands/Brands/Tractor/TractorMTZ.png és TractorZetor.png, 256 x 256 képpont, cserélhetők.

## Függesztett front és hátsó egyben (kombinált kasza)
Beállítások, eszköz, felszerelés módja: ötödik gomb. A vonóhorog oldalon állítható az első eszköz távolsága a hátsó tengelytől, a szélessége, az eltolása, a színe, és hogy a mögötte lévő hátsó szakasz üres-e. A hátsó eszköz szélessége a szakaszoknál, eltolása az eltolás oldalon van.

- A vezetés a hátsó eszközzel számol. A vonalak kódja nem változott, csak a kettő közös szélességét és közös közepét kapja.
- Az első eszköz külön látszik, külön színnel fest, és a saját helyén kapcsol be és ki (táblahatár, forgó, már kész terület).
- Üres középnél a front mögött teljesen elférő hátsó szakasz nem dolgozik. Ennek a gombja és reléje az első eszközt kezeli. Ha nincs ilyen szakasz, az első a hátsó szakaszok gombjait követi.
- Kód: Forms/FormGPS.FrontTool.cs, Forms/Settings/FormConfig.FrontTool.cs, CTool.cs, CPatches.cs.
