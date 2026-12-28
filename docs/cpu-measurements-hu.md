# CPU mérések és terhelési szabály

Az eszközvezetés (PR #7) számítási ideje, és javaslat arra, hogyan figyeljük a terhelést a további változásoknál.

## Miért fontos

10 Hz-es GPS-nél 100 ms jut egy ciklusra. Ebbe kell beleférnie a vezetésnek, a szakaszolásnak és a rajzolásnak, mert mind ugyanazon a szálon futnak. A vezetés a kormányparancs elküldése előtt számol, ezért amennyit késik, annyit késik a parancs is.

Emiatt nemcsak az átlag számít, hanem a leghosszabb ciklus is.

## Hogyan mértünk

- 2026-12-28, a PR #7 `7e7fcb14` állapota
- Intel i7-1185G7 laptop, .NET Framework 4.8, optimalizált fordítás
- Az osztályok a programból kiemelve futottak, rajzolás és szakaszolás nélkül
- A gépen közben más programok is futottak, 100% körüli terheléssel. Az eltelt idők ezért zajosak, üres gépen kisebbek lennének.
- Gyenge tableten és traktoron még nem mértünk

## CToolPilot: a következő 25 méter

Minden pozíciónál lefut. CPU-idő ciklusonként:

| Eset | 64 bit | 32 bit |
|---|---|---|
| Egyenes, 1 vontatott tag | 2,1 ms | 3,0 ms |
| Kanyargós, 1 tag | 2,7 ms | 3,1 ms |
| Kanyargós, 2 tag | 2,9 ms | 3,5 ms |
| Induláskor (12 javító kör), 1 tag | 9,8 ms | 10,6 ms |
| Induláskor (12 javító kör), 2 tag | 9,9 ms | 11,0 ms |

Menet közben 3 javító kör fut, 12 csak akkor, amikor a vezetés elindul vagy újraindul. Ez rendben van.

## CToolApproach: a ráállási ív

Ráállásonként egyszer fut le, de egyetlen ciklusban akár 1875 útvonalat végigszámol. Az okosabb keresés (próbakód, nincs a PR-ben) szögenként egy középső beállításból indul, és egyszerre egy paramétert javít.

105 kiinduló helyzet, 64 bit, eltelt idő:

| | Teljes keresés (PR #7) | Okosabb keresés |
|---|---|---|
| Útvonal, átlag / legtöbb | 1450 / 1875 | 127 / 201 |
| Idő, átlag | 187 ms | 21 ms |
| Idő, 95% ez alatt | 422 ms | 50 ms |
| Idő, leghosszabb | 710 ms | 61 ms |

32 biten, 86 helyzetből: átlag 231 ms és 26 ms, leghosszabb 979 ms és 105 ms.

Az okosabb keresés útja az esetek legalább felében ugyanolyan jó, 95%-ukban legfeljebb kb. 9%-kal rosszabb. A legrosszabb esetben a költsége 4,5-szeres volt.

### Újrapróbálás a következő pozícióknál

Ha az okosabb keresés nem talál utat, a traktor a normál vezetéssel megy tovább, és a következő pozíciónál újra próbálkozik. Szimulált mozgással, 320 kiinduló helyzetből, legfeljebb 20 újrapróbálással:

| Első próbálkozás | Eset | Később talált utat |
|---|---|---|
| Az okosabb keresés talált | 243 | |
| Csak a teljes keresés talált | 7 | 6 (1-9 pozíció után) |
| Egyik sem talált | 70 | 40 |

A 7 eset mind íves vonalon (60 m sugár), 9 m-es vonórúddal fordult elő.

### Javaslat

1. Az okosabb keresés váltsa ki a teljes keresést.
2. Ha nem talál utat, próbálja újra a következő pozícióknál, legfeljebb kb. 10-szer. Most a kód egyszer dönt, és utána nem próbálkozik (`isArmed = false`), ezt módosítani kell.
3. Legyen időkorlát, pl. 20-30 ms ciklusonként. Ha letelik, marad a normál vezetés, és a következő pozíciónál próbálkozik újra.

Az újrapróbálás a rossz minőségű, de elfogadott utakon nem segít, azokat külön meg kell nézni.

## Javaslat: minden változásnál nézzük meg a CPU-terhelést

Minden PR leírásába kerüljön be, hogyan hat a terhelésre:

- **Nem érinti a GPS-ciklust és a rajzolást** (képek, fordítás, beállítóablak): elég ennyit leírni.
- **Érinti:** mérés előtte és utána, ugyanazon a gépen, ugyanazzal a táblával és beállításokkal. Kell az átlag, a 95%-os érték és a leghosszabb ciklus, bekapcsolt és kikapcsolt funkcióval is.

Kiinduló határértékek, a tabletes mérések után pontosítjuk:

| | Határ |
|---|---|
| Egy új funkció ciklusonként, átlagban | 5 ms |
| Egy új funkció leghosszabb ciklusa | 30 ms |
| Kikapcsolt funkció | ne legyen mérhető |
| Teljes ciklus a leggyengébb támogatott tableten | 100 ms alatt |

További szabályok:

- Keresésnek, ismétlésnek mindig legyen felső korlátja.
- A log ciklusonként tartalmazza a vezetés számítási idejét és a teljes ciklusidőt, simítás nélkül. A kijelzett `frameTime` erre nem jó, mert simított, és 80 ms-nál le van vágva.

## A mérések megismétlése

A mérőprogramok a `docs/cpu-benchmark` mappában vannak, nem részei a programnak. Git Bashből, telepített Visual Studióval:

```bash
sh docs/cpu-benchmark/run.sh        # vagy: run.sh x86, run.sh x64 retry
```

- `PilotBench.cs`: a CToolPilot ciklusideje
- `ApproachBench.cs`: a teljes és az okosabb keresés összehasonlítása
- `ApproachRetry.cs`: az újrapróbálás szimulációja
- `CToolApproachX.cs`: a `CToolApproach` másolata, benne az okosabb kereséssel (`ChooseSmart`). Próbakód, az időkorlát még nincs benne.
