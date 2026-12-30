# Taktyka jako cała runda: momenty, role, granaty

Projekt dla sesji S4–S7. Opisuje, co zbudować i gdzie. Tam, gdzie coś było do wyboru, decyzja już zapadła, a powód stoi obok.

Stan kodu: `develop` z 2026-12-30 (`323b198`). Nie sprawdzałem algorytmu na prawdziwych demkach: w repozytorium ani obok niego nie ma żadnej demki ani timeline'u. **Wszystkie progi oznaczone „(szac.)” to punkty startowe do poprawienia w S5.**

Spis: [1. Pojęcia](#1-pojęcia) · [2. Model danych](#2-model-danych-s4) · [3. Algorytm z demek](#3-algorytm-z-demek-pro-s5) · [4. Jak rzucić](#4-jak-rzucić) · [5. Ekrany](#5-ekrany-s6-s7) · [6. Podział pracy](#6-podział-pracy)

---

## 1. Pojęcia

| Pojęcie | Znaczenie |
|---|---|
| **Moment** (`TacticStep`) | Odcinek rundy od swojej sekundy do początku następnego momentu. Ma fazę, tytuł i opis. |
| **Gracz** (`TacticPlayer`) | Jedno z pięciu stałych miejsc w taktyce (numer 1–5), np. „Wejście”. Można do niego przypisać osobę albo rolę ze składu. |
| **Pozycja** (`TacticStepPosition`) | Gdzie gracz stoi **na początku** momentu i którędy idzie do pozycji w następnym. |
| **Rzut** (`TacticThrow`) | Granat rzucony **w trakcie** momentu: kto, skąd, dokąd, kiedy, po co. |
| **Rotacja** | Przejście oznaczone na pozycji (`IsRotation`): od tego momentu gracz zmienia część mapy. |
| **Punkt** (`TacticPoint`) | Notatka na radarze w momencie. To dzisiejsze punkty taktyk, zachowane bez zmian. |

Zasada, od której zależy reszta: **strzałki i rzuty wychodzą z momentu do przodu.** W momencie 3 widać, gdzie wszyscy stoją, co teraz leci i dokąd kto zaraz pójdzie. Ostatni moment nie ma strzałek.

Czas to sekundy od końca freeze time, jak `SecondsIntoRound` w `DemoTimeline`. Na ekranie pokazujemy go jako `m:ss` od startu rundy (`formatRoundTime`), nie jako zegar odliczający.

---

## 2. Model danych (S4)

### 2.1 Encje

Nowe pliki w `HarnasHub.Core/Entities` i `Core/Enums`. Enumy zapisujemy w bazie jako tekst, jak w reszcie projektu.

**`Tactic`**: bez zmian w kolumnach. `Points` znika, dochodzą `List<TacticPlayer> Players` i `List<TacticStep> Steps`.

**`TacticPlayer`**: tabela `TacticPlayers`, klucz `(TacticId, Slot)`

| Pole | Typ | Uwagi |
|---|---|---|
| `TacticId` | Guid | FK, kaskada |
| `Slot` | int | 1–5; każda taktyka ma zawsze dokładnie pięć wierszy |
| `Label` | string(40) | np. „Wejście”; domyślnie „Gracz 1” |
| `Task` | string(300)? | zadanie w całej rundzie |
| `AssignedUserId` | Guid? | luźne odwołanie bez FK, jak dziś w `TacticPoint` |
| `AssignedRole` | TeamRole? | nigdy razem z `AssignedUserId` |

**`TacticStep`**: tabela `TacticSteps`

| Pole | Typ | Uwagi |
|---|---|---|
| `Id`, `TacticId` | Guid | FK, kaskada |
| `Order` | int | od 0, bez dziur |
| `Phase` | TacticPhase | patrz 2.2 |
| `Second` | int? | 0–200; null = czas nieznany |
| `Title` | string(80) | wymagany |
| `Description` | string(500)? | |
| `BombX`, `BombY` | float? | leżąca bomba; oba albo żadne |

**`TacticStepPosition`**: tabela `TacticStepPositions`, klucz `(StepId, Slot)`

| Pole | Typ | Uwagi |
|---|---|---|
| `X`, `Y` | float | ułamki radaru 0–1 |
| `Path` | `List<float>` | punkty pośrednie drogi do następnego momentu, na przemian x, y; najwyżej 12 punktów (24 liczby); pusta = linia prosta. W Postgresie `real[]`, jak `List<long>` w `MatchDemoAnalysis` |
| `IsRotation` | bool | |
| `Note` | string(200)? | np. „Pilnuje connectora” |

Brak wiersza = gracza nie ma w tym momencie (zginął albo nie został ustawiony).

**`TacticThrow`**: tabela `TacticThrows`

| Pole | Typ | Uwagi |
|---|---|---|
| `Id`, `StepId` | Guid | FK, kaskada |
| `Order` | int | |
| `Slot` | int? | kto rzuca; null = nieprzypisany |
| `Type` | GrenadeType | |
| `ThrowX`, `ThrowY` | float? | oba albo żadne; null, gdy granat z biblioteki nie ma punktu rzutu |
| `LandX`, `LandY` | float | |
| `Second` | float? | 0–200 |
| `Purpose` | string(200)? | po co |
| `NadeEntryId` | Guid? | luźne odwołanie do biblioteki |
| `Lineup` | `TacticThrowLineup?` | typ własny (`OwnsOne`): `X, Y, Z, Pitch, Yaw` (float), `Movement` (ThrowStyle), `Crouched` (bool), `ApproachX, ApproachY` (float?) |

**`TacticPoint`**: zostaje, ale `TacticId` zastępuje `StepId` (FK do `TacticSteps`, kaskada). Pozostałe pola bez zmian.

### 2.2 Enumy

`TacticPhase` z etykietami (etykiety trzyma frontend w `features/tactics/labels.ts`):

| Wartość | Etykieta | Wartość | Etykieta |
|---|---|---|---|
| `Setup` | Ustawienie | `PostPlant` | Po podłożeniu |
| `MidControl` | Zajęcie mida | `Rotation` | Rotacja |
| `MapControl` | Kontrola mapy | `Hold` | Obrona |
| `ExecuteA` | Wejście na A | `Retake` | Odbijanie |
| `ExecuteB` | Wejście na B | `Other` | Inny moment |
| `Plant` | Podłożenie bomby | | |

`ThrowStyle`: `Standing`, `Walking`, `Running`, `Jumping`.

**S4 i S5 pracują równolegle, więc nie dzielą typów C#.** S5 ma w `Features/BestPlays/Shared` własny `PlayPhase` o identycznych nazwach wartości, a dzisiejszy `ThrowMovement` ma już te same nazwy co `ThrowStyle`. API zapisuje enumy jako tekst, więc JSON jest zgodny. S7 dodaje test porównujący nazwy obu par (`Enum.GetNames`).

### 2.3 Wspólny kształt JSON

Ten sam kształt `players` + `steps` zwraca szczegół taktyki (S4), przyjmuje zapis (S4) i zwraca generator (S5). Dzięki temu odtwarzacz z S6 działa w obu miejscach.

```json
{
  "players": [
    { "slot": 1, "label": "Wejście", "task": "Wchodzi pierwszy na A.", "assignedUserId": null, "assignedRole": "EntryFragger" }
  ],
  "steps": [
    {
      "phase": "ExecuteA", "second": 48, "title": "Wejście na A", "description": "Najpierw dymne, potem flasha.",
      "bombX": null, "bombY": null,
      "positions": [
        { "slot": 1, "x": 0.81, "y": 0.62, "path": [0.77, 0.66], "isRotation": false, "note": null }
      ],
      "throws": [
        { "slot": 3, "type": "Smoke", "throwX": 0.84, "throwY": 0.60, "landX": 0.41, "landY": 0.77, "second": 48.4,
          "purpose": "Odcina pomoc z CT.", "nadeEntryId": null,
          "lineup": { "x": 1200, "y": -300, "z": -160, "pitch": -28.4, "yaw": 171.2, "movement": "Standing", "crouched": false, "approachX": null, "approachY": null } }
      ],
      "points": [
        { "x": 0.5, "y": 0.5, "description": "Uważaj na AWP", "nadeEntryId": null, "assignedUserId": null, "assignedRole": null }
      ]
    }
  ]
}
```

- Kolejność w tablicach jest kolejnością. Odpowiedź nie zawiera `id` ani `order` momentów, rzutów i punktów, bo zapis i tak podmienia całość (jak dziś). Frontend nadaje własne klucze lokalne.
- Generator dodaje pola, których zapis nie przyjmuje: `suggestedRole` w graczu oraz `share` i `effect` w rzucie. Frontend usuwa je przed wysłaniem.

W C# jeden zestaw rekordów na wejście i wyjście: `Features/Tactics/Shared/TacticContentDtos.cs` (`TacticPlayerDto`, `TacticStepDto`, `TacticStepPositionDto`, `TacticThrowDto`, `TacticThrowLineupDto`, `TacticPointDto`). `TacticPointInput` znika.

### 2.4 Endpointy

Uprawnienia jak dziś: czyta każdy członek drużyny, zapisuje Trener/Manager.

| Metoda i ścieżka | Zmiana |
|---|---|
| `GET /api/tactics` | `pointCount` → `stepCount`, `throwCount` |
| `GET /api/tactics/{id}` | `points` → `players`, `steps`; dochodzi `mySlots: int[]` |
| `POST /api/tactics` | dochodzą opcjonalne `players`, `steps`, `addThrowsToNadeLibrary` (domyślnie `false`) |
| `PUT /api/tactics/{id}` | `points` → `players`, `steps`; podmienia całość |
| `GET /api/tactics/my-points` | usunięty, zastępuje go `GET /api/tactics/my-tasks?mapName=` |
| `POST /api/tactics/import-demo` | wejście bez zmian, wynik to momenty (2.7) |
| `DELETE`, `/effectiveness`, `/import-demo/extract` | bez zmian |

**`mySlots`**: gracze przypisani do zalogowanej osoby albo do jednej z jej ról (główna `User.TeamRole` + `UserSecondaryTeamRoles`, dokładnie jak liczy je dziś `GetMyTacticPointsHandler`). Wydziel to do `Shared/MyRolesReader.cs`, bo potrzebują go dwa handlery.

**Nowa taktyka bez `steps`**: pięciu graczy „Gracz 1”–„Gracz 5” i jeden pusty moment `Setup`, „Ustawienie”, sekunda 0.

**`addThrowsToNadeLibrary`**: każdy rzut z punktem startu i bez `nadeEntryId` dostaje wpis w bibliotece. Logikę „znajdź duplikat albo utwórz” przenieś z `ImportTacticFromDemoHandler.LinkOrCreateNade` do `Shared/NadeLibraryLinker.cs`. Tytuł nadaje mechanizm nazw z S2 (typ i strefy mapy). Opis wpisu to `Purpose`.

**Odczyt**: osobne zapytania na momenty, pozycje, rzuty i punkty, złożone w pamięci w `Shared/TacticContentReader.cs`. Jedno zapytanie z kilkoma `Include` mnoży wiersze, a `AsSplitQuery` nie jest dostępne w projekcie Application (odwołuje się tylko do `Microsoft.EntityFrameworkCore`). Z tego czytnika korzystają szczegół, tworzenie i zapis.

**Zapis (`UpdateTacticHandler`)**: graczy aktualizuj w miejscu po `Slot`. Momenty usuń i dodaj od nowa z nowymi `Id`, przez `DbSet`, nie przez nawigację (powód jest w komentarzu w obecnym handlerze). Potwierdzenia przeczytania kasuj jak dziś.

### 2.5 Walidacja

Wspólne reguły w `Shared/TacticContentRules.cs`, używane przez tworzenie i zapis.

| Reguła | Komunikat |
|---|---|
| gracze: dokładnie 5, sloty 1–5 bez powtórzeń | „Taktyka musi mieć pięciu graczy.” |
| gracz: osoba albo rola | „Gracz może mieć przypisaną osobę albo rolę, nie obie naraz.” |
| momenty: 1–20 | „Taktyka może mieć od 1 do 20 momentów.” |
| `Title` niepusty, do 80 znaków | „Moment musi mieć tytuł.” |
| podane sekundy nie maleją (null pomijamy) | „Moment nie może być wcześniejszy niż poprzedni.” |
| pozycje w momencie: slot bez powtórzeń | „Gracz może mieć jedną pozycję w momencie.” |
| `Path`: parzysta liczba wartości, najwyżej 24 | „Droga gracza ma za dużo punktów.” |
| rzuty: najwyżej 10 w momencie i 40 w taktyce | „Za dużo rzutów w taktyce.” |
| punkty: najwyżej 100 w taktyce | komunikat dzisiejszy |
| współrzędne 0–1, sekundy 0–200, limity długości z 2.1 | jak dzisiejsze komunikaty |

### 2.6 Migracja istniejących taktyk

Jedna migracja `AddTacticSteps`. **Niczego nie zgadujemy i nic nie ginie**: dawne punkty zostają punktami w jednym momencie. Nie zamieniamy ich na graczy ani rzuty, bo punktów może być do 100, a z danych nie wynika, który punkt jest pozycją, a który granatem.

1. Utwórz `TacticPlayers`, `TacticSteps`, `TacticStepPositions`, `TacticThrows`.
2. Dodaj `TacticPoints.StepId` jako kolumnę nullable.
3. SQL: dla każdej taktyki wstaw pięciu graczy („Gracz 1”–„Gracz 5”) i jeden moment (`gen_random_uuid()`, `Order` 0, `Phase` `Other`, `Second` null, `Title` „Cała taktyka”). Baza to Postgres 16, funkcja jest wbudowana.
4. SQL: ustaw `TacticPoints.StepId` na moment tej samej taktyki.
5. Ustaw `StepId` jako NOT NULL, dodaj indeks i FK z kaskadą, usuń `TacticId` z jego indeksem i FK.
6. `Down`: odtwórz `TacticId` z `TacticSteps`, potem usuń nowe tabele. Punkty zostają, treść momentów przepada. Napisz to w komentarzu migracji.

EF wygeneruje usunięcie `TacticId` przed przeniesieniem danych, więc kolejność w `Up` trzeba poprawić ręcznie.

Trener porządkuje starą taktykę sam: w edytorze punkt z podpiętym granatem ma przycisk „Zamień na rzut” (S6).

### 2.7 Co jeszcze czyta punkty taktyk

| Miejsce | Zmiana |
|---|---|
| `GetMyTacticPoints` | → `GetMyTacticTasks`, niżej |
| `TacticEffectivenessAggregator.LoadTargetsAsync` | niżej |
| `ImportTacticFromDemoHandler` | niżej |
| `DeleteTeamMemberHandler` | oprócz `TacticPoints` czyści też `TacticPlayers.AssignedUserId` |
| `DeleteNadeHandler` | bez zmian: `NadeEntryId` jest luźne, brakujący granat = brak linku |
| `GamePlanReader`, `ReadReceipts` | bez zmian: czytają tylko taktykę |

**Moje zadania.** `MyTacticTaskDto(TacticId, TacticName, MapName, Side, PlayerLabel?, StepNumber?, StepTitle?, Second?, Kind, Description?, NadeTitle?)`, gdzie `Kind` to `Player | Throw | Position | Point`. Wiersze powstają tak:
- `Player`: jeden na mój slot, opis = `Task`, bez numeru momentu;
- `Throw`: każdy rzut mojego slotu, opis = `Purpose`;
- `Position`: moja pozycja, ale tylko gdy ma `Note` albo `IsRotation` (samo stanie nie jest zadaniem);
- `Point`: punkt przypisany do mnie albo mojej roli, jak dziś.

Kolejność: mapa, nazwa taktyki, `Player` na początku, dalej po numerze momentu.

**Skuteczność taktyk.** `TacticMatcher` porównuje pozycje z pierwszych 25 s i granaty z pierwszych 40 s. Gdyby dostał całą rundę, każda nowa taktyka wypadłaby źle, a pozycje ze spawnu pasowałyby do każdej rundy. Cele dopasowania:
- rzuty z `Second` ≤ 40: cel „granat” z typem z rzutu;
- pozycje z **jednego** momentu: najpóźniejszego z `Second` od 10 do 25, z pominięciem stref `TSpawn` i `CTSpawn`;
- punkty: jak dziś;
- taktyka bez punktów i z mniej niż 3 celami dostaje pustą listę celów, więc nie jest dopasowywana.

**Import z naszej demki.** Wejście zostaje. Handler układa momenty:
- rzuty po czasie; przerwa ponad 10 s zaczyna nowy moment (`Phase` `Other`, `Second` = sekunda pierwszego rzutu w dół, `Title` „Granaty od 0:14”);
- rzucający w kolejności pierwszego rzutu dostają sloty 1–5, a `Label` to nick ucięty do 40 znaków; szósty i dalszy mają `Slot` null;
- pozycja rzucającego = punkt jego pierwszego rzutu w momencie; więcej import nie wie;
- `Purpose` = podany opis albo null;
- import nie tworzy punktów (pole `positions` usunięte w S7).

### 2.8 Decyzje dopisane przy S4

Tam, gdzie projekt miał lukę, przyjęto najprostsze rozwiązanie:

- **Pusta `label` gracza** zapisuje się jako „Gracz N”.
- **`POST /api/tactics`**: `players` i `steps` są niezależnie opcjonalne; brakująca część dostaje wartości domyślne. `POST` i `PUT` zwracają ten sam szczegół co `GET`, razem z `mySlots`.
- **`addThrowsToNadeLibrary`**: opis wpisu to `Purpose`; rzut bez punktu startu albo z `nadeEntryId` zostaje bez zmian.
- **Tytuł wpisu w bibliotece przy imporcie**: podany `title`, a bez niego nazwa z typu i stref. Dawne „… (z demki)” znika razem z `DemoNadeFormatter.NadeTitle` i `PointDescription`.
- **Import**: nowy moment zaczyna się też po 10 rzutach (limit z 2.5); sekundy powyżej 200 są przycinane; opis dłuższy niż 200 znaków jest w `Purpose` skracany, a w bibliotece zostaje cały.
- **Moje zadania**: `Point` nie ma `PlayerLabel`; `Second` rzutu to jego sekunda w dół, a bez niej sekunda momentu.
- **Skuteczność**: granat z rzutu ma typ rzutu; przy dwóch momentach w tej samej sekundzie pozycje bierze się z późniejszego.
- **Frontend**: `MyTacticPoints` jest już zastąpiony przez `MyTacticTasks`; S6 dodaje do niego otwieranie na momencie (`step`) i grupowanie. Do S6 stary edytor pokazuje tylko punkty pierwszego momentu, więc rzutów (także z importu demki i z „Z demek”) jeszcze w nim nie widać.

---

## 3. Algorytm z demek pro (S5)

### 3.1 Co jest w danych, a czego nie ma

| Potrzebne | Skąd |
|---|---|
| Pozycje graczy co sekundę, broń w ręku, HP | `Positions` (`DemoPlayerTrack`) |
| Rzut: kto, skąd, dokąd, kiedy, wybuch | `Grenades` |
| Ustawienie przy rzucie | `DemoGrenade.Lineup` (od wersji parsera 7) |
| Oślepienia, obrażenia od granatów | `Blinds`, `UtilityHits` (od wersji 7, wcześniej null) |
| Zabójstwa i kto komu pomógł flashem | `Kills` |
| Podłożenie i rozbrojenie, litera site'u | `BombPlant`, `BombDefuse`, `Site` |
| Kto miał AWP | `Economy.PrimaryWeapon == "awp"` |

**Nie ma** (nie wolno tego udawać w tekstach):
- siły rzutu: lewy, prawy czy oba przyciski myszy;
- toru lotu i odbić: znamy tylko start i koniec, więc lot rysujemy linią prostą;
- punktu, na który celować (np. „róg anteny”): są tylko kąty;
- dokąd gracze patrzą poza chwilą rzutu;
- kto niesie bombę: wiadomo tylko, kto podłożył;
- komunikacji i roli IGL;
- nazw drużyn i nicków: timeline'y pro są zanonimizowane (`p1`–`p10`), numer jest stały w obrębie jednego meczu;
- pozycji częściej niż co sekundę.

### 3.2 Przebieg

1. **Pierwszy odczyt**: każda demka pro z bazy, jedna naraz. Z każdej rundy zostaje w pamięci mały skrót (`RoundOutline`): czasy faz, pozycje pięciu graczy w trzech chwilach, istotne rzuty, wynik.
2. **Grupowanie** rund o tym samym schemacie i podobnym przebiegu.
3. **Ocena** grup i wybór najlepszych, dzisiejszymi klasami `Uncertainty` i `IRoundChance`.
4. **Wybór jednej prawdziwej rundy** z każdej grupy.
5. **Drugi odczyt**: tylko demki wybranych rund. Z nich powstają momenty.

Pokazujemy **prawdziwą rundę, nigdy średnią** z wielu. Średnia pozycja potrafi wypaść w ścianie, a uśrednionego ustawienia nie da się rzucić (tę samą zasadę ma dziś `ThrowSelection.Representative`).

**Rundy brane pod uwagę**: te z `RoundStateExtractor.Rounds`, które nie są pistoletowe, mają `FreezeEndTime`, a badana strona ma kupno `Force` albo `Full`. To wybór „Dowolna”; od S10 można też wybrać jeden rodzaj rundy (3.16).

**Tylko demki pro.** Znikają `PlaySource`, `Source` w komendzie i wyniku, odczyt `MatchDemoAnalyses` oraz progi `Own*`. Tabela częstości (`TableChance`) uczy się z demek pro wszystkich map.

### 3.3 Części mapy

`MapZones` są narysowane na oko, a Nuke nie ma w nich site'ów ani mida. Dlatego środek site'u bierzemy z danych (`SiteLocator`):
- środek A i B = mediana pozycji podłożeń (`WorldX/Y/Z`) z tą literą ze wszystkich demek pro tej mapy, jeśli jest ich co najmniej 5;
- inaczej środek wielokąta `BombsiteA/B`: współrzędne świata bierzemy z próbki pozycji, która na radarze leży najbliżej tego środka; gdy mapa nie ma wielokąta, site jest nieznany.

| Określenie | Warunek |
|---|---|
| **na sicie X** | ≤ 600 jednostek w poziomie od środka i ≤ 170 w pionie (szac.) |
| **pod site'em X** | ≤ 1200 w poziomie i ≤ 170 w pionie (szac.) |
| **na midzie** | strefa `Mid` albo „Top Mid” |
| **strona mapy** | najbliższy ze środków A, B, mid; w strefie `TSpawn` brak |

Próg w pionie jest po to, żeby na Nuke odróżnić A od B, które leżą jedno nad drugim. Sprawdź go w S5 na prawdziwych podłożeniach.

### 3.4 Fazy: strona T

Oznaczenia: `kill1` = pierwsze zabójstwo rywala, `plant` = `BombPlant.SecondsIntoRound`.

**Cel rundy (X).** Jest podłożenie: site z `Site`, a gdy null, z `MatchTimelineMapper.ResolveSite`. Bez podłożenia: pierwszy site, na którym w jednej sekundzie jest co najmniej 3 żywych T. Brak celu = runda odpada z taktyk.

| Faza | Początek momentu |
|---|---|
| **`ExecuteA/B`** | `entry` = pierwsza sekunda ostatniego ciągłego pobytu co najmniej 2 T na sicie X przed `plant` (bez podłożenia: pierwszego pobytu). Początek = najwcześniejszy rzut T lądujący pod site'em X w oknie od `entry − 20` do `entry + 5`; bez takiego rzutu `entry − 5`. |
| **`MidControl`** | Co najmniej 2 T na midzie przez 3 kolejne sekundy, przed wejściem. Początek = najwcześniejszy rzut T lądujący na midzie w 15 s przed tą chwilą, inaczej sama chwila. |
| **`MapControl`** | To samo dla strefy typu `Callout`, jeśli zaczyna się co najmniej 15 s przed wejściem. Najwyżej jedna: ta z najdłuższym pobytem. |
| **`Rotation`** | Wcześniej co najmniej 3 T przez 5 s było pod drugim site'em i poleciały tam co najmniej 2 rzuty. Początek = sekunda, w której zostaje pod nim mniej niż 2 T. |
| **`Plant`** | `plant` w dół. Bomba = `BombPlant.Position`. |
| **`PostPlant`** | `plant + 10`, jeśli runda trwa jeszcze co najmniej 3 s po tej chwili. |
| **`Setup`** | Najmniejsza z wartości: 10, sekunda pierwszego istotnego rzutu, `kill1 − 1`, początek pierwszej innej fazy − 1. Nie mniej niż 0. |

### 3.5 Fazy: strona CT

Cel rywala X i początek jego wejścia liczymy dla T tak samo jak wyżej.

| Faza | Początek momentu |
|---|---|
| **`Setup`** | min(15, `kill1 − 1`), nie mniej niż 0. Opis podaje liczbę graczy przy A, na midzie i przy B. |
| **`MidControl`** | Co najmniej 2 CT na midzie przez 3 s i rzut CT lądujący na midzie, przed 40 s. |
| **`Hold`** | Początek wejścia T. |
| **`Rotation`** | Pierwszy CT, który na początku wejścia był po innej stronie mapy, zbliżył się do X o 500 jednostek (szac.). Tylko przed podłożeniem. |
| **`Plant`** | Podłożenie przez rywala, tytuł „Bomba na A”. |
| **`Retake`** | Pierwsza sekunda po podłożeniu, gdy co najmniej 2 CT jest ≤ 1200 od bomby, a w ciągu 10 s pada zabójstwo albo leci rzut CT lądujący ≤ 1000 od bomby. Brak takiej chwili = CT oddali rundę i odbijania nie ma. |

Runda, w której T nigdy nie weszli na site, nie tworzy taktyki CT.

### 3.6 Porządkowanie momentów

1. Posortuj po czasie.
2. `Setup` zostaje zawsze jako pierwszy. Dwa inne momenty bliżej niż 4 s: zostaje ważniejszy. Kolejność: wejście/`Hold`, `Plant`, `Retake`, `Rotation`, `MidControl`, `MapControl`, `PostPlant`.
3. Przerwa ponad 35 s przed wejściem: wstaw w połowie `MapControl` „Utrzymanie pozycji”.
4. Runda trwa jeszcze ponad 10 s po ostatnim momencie: dodaj na końcu `Other` „Końcówka” w sekundzie `Duration − 1`. Bez tego brakowałoby końca rundy.
5. Najwyżej 10 momentów; nadmiar usuwaj od najmniej ważnych, ale `Setup` i „Końcówka” zostają.
6. Mniej niż 3 momenty: runda nie nadaje się na wzór, weź następną z grupy.

**Pozycje**: `track.At(sekunda)`. Gracz może mieć kilka odcinków w jednej rundzie (rozłączenie), więc szukaj tego, który obejmuje sekundę. Martwy gracz nie ma pozycji.

**Droga**: próbki między momentami uproszczone algorytmem Douglasa-Peuckera z tolerancją 0,01 radaru, zwiększaną ×1,5, aż zostanie najwyżej 12 punktów. Gdy gracz ginie w trakcie, droga kończy się na ostatniej próbce, a w następnym momencie go nie ma.

**Rotacja gracza** (`IsRotation`): strona mapy w tym i w następnym momencie jest inna, droga ma co najmniej 1000 jednostek i nie jest to pierwszy moment.

### 3.7 Powtarzalny schemat

**Krok 1, klucz.** T: (`MidControl` / strefa `MapControl` / brak, X, czy była zmyłka). CT: (X, czy było odbijanie). Grupa T poniżej progu łączy się z innymi grupami o tym samym X, bez części o kontroli.

**Krok 2, podobieństwo** w grupie. Odległość dwóch rund od 0 do 1:

| Waga | Składnik |
|---|---|
| 0,4 | Pozycje w trzech chwilach: `Setup`, początek wejścia, 8 s później. W każdej najlepsze przyporządkowanie 5 do 5 (120 ustawień); średnia odległość / 1000, najwyżej 1. Żywy sparowany z martwym = 1, dwóch martwych = 0. |
| 0,4 | Granaty: 1 − (wspólne miejsca / wszystkie miejsca). Miejsce = typ i lądowanie ze `SpotClusterer` (150 jednostek). T: do podłożenia, CT: cała runda. Obie rundy bez granatów = 0,5. |
| 0,2 | Różnica początku wejścia / 40 s, najwyżej 1. |

Skupienie: runda z największą liczbą sąsiadów w odległości ≤ 0,45 (szac.) i ci sąsiedzi. Remis: mniejsza średnia odległość, potem `MatchKey`, `Number`. Odłóż je i szukaj dalej w reszcie grupy. Grupa ma najwyżej 400 rund (najnowsze `PlayedAtUtc`, potem `MatchKey`), żeby liczenie par mieściło się w czasie zadania.

**Krok 3, próg.** Co najmniej 8 rund z 3 serii (dzisiejsze `ProTacticRounds`, `ProSeries`) i dodatni wynik `Uncertainty.Shrink` różnicy między wygraną a szansą na starcie rundy (`StateAt(0)`).

**Krok 4, runda wzorcowa.** Tylko wygrana. Najmniejsza suma: średnia odległość do reszty skupienia + 0,15, gdy na początku wejścia żyje mniej niż 4 graczy badanej strony, + 0,10, gdy mniej niż połowa istotnych rzutów ma `Lineup`.

**Gdy schematów jest za mało.** Przy kilku demkach próg 8 rund może nie dać niczego. Brakujące miejsca wypełnij przykładami: grupa z kroku 1 z co najmniej 3 rundami, runda wzorcowa wybrana jak wyżej, `EvidenceLevel.Example` (nowa wartość 2). Ekran pokazuje „Przykład z jednego meczu, nie powtarzalny schemat” i **żadnych procentów**. Przykłady są zawsze po schematach.

### 3.8 Które granaty pokazać

`powtarzalność` = w jakiej części rund skupienia poleciał ten sam typ w to samo miejsce. Dla przykładu bez skupienia powtarzalność jest nieznana i liczy się tylko efekt i miejsce. „Cel fazy” to środek site'u X, mid albo bomba, zależnie od momentu.

| Typ | Zostaje, gdy (wszystkie progi szac.) |
|---|---|
| Dymna | powtarzalność ≥ 0,4 **albo** ląduje ≤ 1200 od celu fazy i działa w trakcie tej fazy |
| Flasha | oślepiła co najmniej 1 rywala i nie więcej swoich niż rywali **albo** w 3 s po niej padł oślepiony rywal (`AssistedFlash`, a `Assister` to rzucający) **albo** powtarzalność ≥ 0,5 i średnio ≥ 0,5 oślepionego rywala |
| Molotov | zadał ≥ 20 obrażeń **albo** powtarzalność ≥ 0,4 **albo** po podłożeniu spadł ≤ 250 od bomby |
| HE | zadał ≥ 30 obrażeń **albo** powtarzalność ≥ 0,5 i średnio ≥ 20 obrażeń |
| Decoy | nigdy |

Ponadto:
- odrzuć rzut bez lądowania, bez rzucającego albo rzucony pod nogi (lądowanie < 400 jednostek od miejsca rzutu), chyba że flasha oślepiła rywala;
- brak danych o obrażeniach (`UtilityHits` null) = decyduje sama powtarzalność i miejsce;
- `DetonationSecond` null = `GrenadeLifetimes.DefaultFuseSeconds`;
- najwyżej 4 rzuty w momencie i 14 w taktyce. Kolejność ważności: rzuty z wejścia, potem powtarzalność, potem efekt.

Rzut trafia do ostatniego momentu, który zaczął się przed nim.

### 3.9 Po co ten granat

`Purpose` z szablonu. Tekst opisuje miejsce i zmierzony efekt, nie domysły o zamiarach. `{strefa}` = `MapZones`; gdy brak: „rejon A”, „rejon B”, „rejon mida”.

| Typ | Sytuacja | Tekst |
|---|---|---|
| Dymna | mid | „Zasłania {strefa} na czas zajęcia mida.” |
| Dymna | wejście, bliżej spawnu CT niż środka site'u | „Odcina pomoc z CT.” |
| Dymna | wejście, pozostałe | „Zasłania {strefa} na czas wejścia na A.” |
| Dymna | ≤ 300 od bomby | T: „Zasłania bombę.” CT: „Osłania rozbrajanie.” |
| Dymna | CT, `Setup`/`Hold` | „Opóźnia wejście przez {strefa}.” |
| Flasha | po niej zabójstwo | „Flasha pod wejście: {gracz} zabija oślepionego rywala.” |
| Flasha | pozostałe | „Oślepia rywali w: {strefa}.” |
| Molotov | wejście | „Wypala {strefa}, żeby nikt tam nie stał.” |
| Molotov | T, ≤ 250 od bomby | „Blokuje rozbrajanie.” |
| Molotov | CT, `Setup`/`Hold` | „Zatrzymuje wejście przez {strefa}.” |
| HE | zawsze | „Zadaje obrażenia w: {strefa}.” |

`effect` osobno, tylko z pomiaru: „oślepił 2 rywali”, „34 obrażenia”, inaczej null.

### 3.10 Role

Z rundy wzorcowej, w tej kolejności; każdy gracz dostaje pierwszą pasującą.

**T**

| Etykieta | Warunek | `suggestedRole` |
|---|---|---|
| AWP | `PrimaryWeapon == "awp"` | `AWPer` |
| Lurk | na początku wejścia > 1800 od środka X i po innej stronie mapy; najdalszy, najwyżej jeden (szac.) | `Lurker` |
| Wejście | pierwszy na sicie X od początku wejścia | `EntryFragger` |
| Wsparcie | najwięcej istotnych rzutów w wejściu, co najmniej 1 | `Support` |
| Drugie wejście | następny na sicie X | `Rifler` |
| Strzelec | reszta | `Rifler` |

**CT**

| Etykieta | Warunek | `suggestedRole` |
|---|---|---|
| AWP | jak wyżej | `AWPer` |
| Rotacja | pierwszy przy X spośród stojących po innej stronie mapy | `Rifler` |
| Obrona A / Obrona B | w `Setup` najbliżej tego site'u | `Rifler` |
| Mid | w `Setup` na midzie | `Rifler` |

- Powtórzona etykieta dostaje numer: „Strzelec 1”, „Strzelec 2”. Remis rozstrzyga mniejszy numer gracza.
- Sloty 1–5: Wejście, Drugie wejście, Wsparcie, AWP, Lurk, potem reszta; dla CT: Obrona A, Mid, Obrona B, Rotacja, AWP. Brakujące role nie zostawiają dziur.
- `IGL` nigdy nie jest podpowiadany.
- `Task`: co robi w wejściu, lista jego rzutów z czasem, „podkłada bombę” dla `BombPlant.PlayerSteamId64`. Przykład: „Wchodzi pierwszy na A od A Ramp. Rzuca: flasha 0:47.”

### 3.11 Nazwy i opisy

| Sytuacja | Nazwa |
|---|---|
| T, mid | „Zajęcie mida → wbicie na A” |
| T, inna strefa | „Kontrola: Water → wbicie na A” |
| T, zmyłka | „Zmyłka na B → wbicie na A” |
| T, bez kontroli | „Szybkie wbicie na A” (początek ≤ 35 s), „Wbicie na A”, „Późne wbicie na A” (> 75 s) |
| CT, bez odbijania | „Obrona A” + „ z rotacją”, gdy jest faza `Rotation` |
| CT, odbijanie | „Odbicie A” |

Dwie takie same nazwy: dopisz strefę, z której wchodzi „Wejście” („… przez Palace”), a gdy to nie pomaga, „ (wersja 2)”. Progi 35 i 75 s są już w `TSideTendencyAggregator`.

Tytuł momentu to etykieta fazy z miejscem („Wejście na A”, „Kontrola: Water”). Opis ma 1–2 zdania z faktów: kto skąd idzie, co leci najpierw, kto wchodzi. Żadnego „żeby zaskoczyć”.

### 3.12 Granaty (druga połowa wyniku)

`NadeRanker` zostaje. Zmiany:
- **Tylko powtarzalne ustawienie.** „Granat z ręki” to rzut, którego nikt nie powtarza tak samo. Grupa zostaje, gdy co najmniej 60% rzutów z `Lineup` mieści się w 3° od mediany `Yaw` i `Pitch` (szac.; `Yaw` licz po okręgu). Grupa bez żadnego `Lineup` odpada, bo nie da się pokazać, jak rzucić.
- **Tylko z efektem.** Flasha: średnio ≥ 0,4 oślepionego rywala. HE: ≥ 20 obrażeń. Molotov: ≥ 10 obrażeń albo ląduje pod site'em lub na midzie.
- **Tytuł** zawsze mówi skąd i dokąd: „Dymna: T Spawn → Mid”. Bez strefy: rejon. „Flash · 0:07” znika.
- **Etykiety po polsku** („Dymna”, „Flasha”, „Molotov”, „HE”) w `PlayTexts`. `DemoNadeFormatter.Label` należy do S4, nie ruszaj go.
- `Purpose` jak w 3.9; `Description` i tekst `setpos` znikają z backendu (4.3).

### 3.13 Kontrakt

`BestPlaysDto`: bez `Source`; dochodzi `Version = 2`. Wyniki zadań są zapisane w bazie, więc link ze starym `?job=` zwróci stary JSON. S7 po numerze wersji pokaże „Wynik wygasł”.

`BestTacticDto`:

| Pole | Uwagi |
|---|---|
| `Id`, `Name`, `Economy`, `Evidence` | `Economy` jak dziś w `TacticBuilder` |
| `Players`, `Steps` | kształt z 2.3 + `suggestedRole`, `share`, `effect`; `points` zawsze puste |
| `DemoId`, `RoundNumber` | runda wzorcowa |
| `Rounds`, `Wins`, `Series`, `ExpectedWinRate`, `WinDifference` | dla `Example` wszystkie poza `Rounds` null |
| `MainSite`, `PlantShare` | jak dziś |

Znikają `TacticNadeDto`, `TacticPositionDto`, `Nades`, `Positions`, `Note`. Rekordy momentów: `PlayPlayerDto`, `PlayStepDto`, `PlayPositionDto`, `PlayThrowDto` w `BestPlays/Shared`.

`BestNadeDto`: `Description` → `Purpose`; `LineupDto` dostaje `ApproachX/Y` (4.1).

**Nowy endpoint** `GET /api/best-plays/demos/{demoId}/rounds/{roundNumber}/replay` (Trener/Manager) zwraca istniejący `RoundReplayDto` z `RoundReplayMapper.Build`. Trener może wtedy obejrzeć całą rundę sekunda po sekundzie, z rywalami i zabójstwami. Osobny endpoint, bo dołączenie kilkunastu powtórek do wyniku zadania mocno by go powiększyło. Nazwy graczy zamień na „T 1”–„T 5” i „CT 1”–„CT 5”; `Ours` w perspektywie = badana strona, więc endpoint przyjmuje `?side=`.

### 3.14 Przypadki brzegowe

| Przypadek | Zachowanie |
|---|---|
| Brak demek pro na mapie | „Brak demek pro na tej mapie. Dodaje je manager.” |
| Dust2, Inferno | walidator odrzuca jak dziś (radar niesprawdzony) |
| Timeline sprzed wersji 4 | brak pozycji, runda pominięta |
| Wersja 4–6 | brak `Lineup` i obrażeń: taktyka powstaje, „Jak rzucić” pokazuje „brak danych” |
| Ta sama gra z dwóch plików | liczona raz (`GameSignature`), jak dziś |
| Nie 5 na 5, bot, rozłączenie | runda pominięta (`RoundStateExtractor`) |
| Podłożenie bez litery i strefy | runda bez celu, pominięta |
| Demka usunięta między odczytami | weź następną rundę z grupy |
| Mid nieznany (Nuke) | nie ma fazy `MidControl`, reszta działa |

### 3.15 Decyzje dopisane przy S5

Kod jest źródłem prawdy; wszystkie progi z opisem są w `BestPlaysRules`. Od projektu różni się to:

- **Jeden odczyt zamiast dwóch.** Środki site'ów są znane dopiero po ostatniej demce, więc wszystkie rundy badanej strony zostają w pamięci w spakowanej postaci (`PlayerLine`, 14 bajtów na sekundę gracza). Przypadek „demka usunięta między odczytami” nie występuje.
- **Site**: promień 650 zamiast 600; środek z podłożeń od 3 zamiast od 5.
- **Kontrola mida i strefy**: 8 sekund z rzędu zamiast 3 (3 sekundy to samo przejście). Przerwa krótsza niż 3 s nie przerywa pobytu.
- **Część mapy**: nazwane dojścia (`A Ramp`, `Palace`, `A Main`, `Donut`, `Apartments`, `Cave`, `Top Mid`) mają przypisany site na stałe, bo w linii prostej bywa bliżej drugiego. Punkt dalej niż 2000 od każdego środka nie należy do żadnej części.
- **`Setup` CT** nie przesuwa się przez wczesne rzuty: CT rzucają, zanim zajmą pozycje. Te rzuty należą do pierwszego momentu.
- **Lurk** jest oceniany w chwili wejścia grupy na site, a nie przy pierwszym granacie, żeby nie był nim rzucający dymne pod wejście.
- **`IsRotation`**: dodatkowo gracz zbliża się do celu o co najmniej 500. U T liczy się tylko przejście między A i B albo dojście lurka, i tylko przed podłożeniem; droga mid → site to zwykły atak.
- **Dymna** odpada, gdy rozwija się po końcu rundy; dla T celem przed wejściem jest też mid, a przy zmyłce także drugi site.
- **Podobieństwo**: próg 0,55 zamiast 0,45. Przy 0,45 nie powstawał żaden schemat.
- **Runda wzorcowa**: +0,15, gdy rywale grali eco.
- **`Example`**: `rounds` = 1, `plantShare` i pozostałe liczby null. Rodzaj rundy, który ma już schemat, nie dostaje przykładu.
- **Nazwa CT** z fazą mida: „Zajęcie mida → obrona A”.
- **`share` i `effect`** są w `PlayThrowDto`, `suggestedRole` w `PlayPlayerDto`; numer wersji wyniku to `version`.

**Na czym sprawdzone.** Dziesięć własnych meczów z lokalnych powtórek (8 × Mirage, Anubis, Nuke), **nie demki pro**. Potwierdzone na nich: promień i wysokość site'u (najdalsze podłożenie 365 od środka na Mirage; na Nuke site'y dzieli 370 w pionie), czas kontroli, próg podobieństwa (77% i 66% par poniżej 0,55 to ten sam rodzaj rundy, wobec 29% i 34% wśród wszystkich par) i próg tego samego ustawienia (granaty powtarzane 76–100%, przypadkowe 23–50%). Pozostałe progi oznaczone w kodzie „estimate” czekają na demki pro.

**Diagnostyka** (wypisuje rundy z fazami, rolami i powodem odrzucenia granatów; bez nicków i SteamID; folder na timeline'y musi leżeć poza repozytorium):

```bash
dotnet run --project backend/tools/HarnasHub.PlayDiagnostics -c Release -- <folder na timeline'y> Mirage T <pliki .dem lub timeline'y> --rounds
```

### 3.16 Rodzaj rundy (S10)

W „Z demek” można wybrać, z jakich rund badanej strony powstaje wynik (`RoundKind` w `BestPlays/Shared`):

| Wybór | Kupno badanej strony | Jak wybierane są zagrania | Ekonomia po zapisie |
|---|---|---|---|
| „Dowolna” (domyślnie) | `Force` i `Full` | jak w 3.2–3.15, bez zmian | jak dotąd, z rund grupy |
| „Pistolówka” | `Pistol` | po częstości | `Pistol` (nowa wartość) |
| „Eco” | `Eco` i `SemiEco` | po częstości | `Eco` |
| „Force” | `Force` | po częstości | `ForceBuy` |
| „Full buy” | `Full` | jak „Dowolna” | `FullBuy` |

`EconomyType.Pistol` nie wymagał migracji: ekonomia jest w bazie tekstem (`HasMaxLength(20)`).

**Po częstości** (pistolówka, eco, force). Tych rund jest mało i zwykle są przegrywane, więc:

- **Schemat** to rundy tego samego rodzaju: u T (kontrola mida lub strefy, site, zmyłka), u CT (atakowany site, odbijanie). Wystarczą 2 rundy, z jednego meczu też. Nie ma progu podobieństwa ani wymogu dodatniego wyniku; `ExpectedWinRate` i `WinDifference` są null. Kolejność: liczba rund, potem wygrane. Przykładów z jednej rundy nie dokładamy.
- **Runda wzorcowa**: najbardziej typowa wygrana. Gdy żadna nie jest wygrana, najbardziej typowa przegrana (`ModelWon = false`), a ekran mówi o tym wprost. Opis końcówki mówi wtedy o przegranej rundzie.
- **Niedokończone wejście**: gdy T nie weszli na site, celem jest miejsce, do którego szli (2 na sicie, inaczej 2 tuż przed nim, inaczej 2 po tej stronie mapy). Moment wejścia to chwila, w której para była najbliżej site'u, a nazwy mówią „Atak na A” zamiast „Wbicie na A”.
- **Runda bez granatów** jest poprawną taktyką. Wystarczą 2 momenty zamiast 3, a u CT mid liczy się też bez granatu.
- **Granaty w taktyce**: dymna i molotov od 25% rund grupy, flasha i HE od 30%, a rzut widziany tylko w jednej rundzie grupy nie jest „powtarzalny”. Każde obrażenia molotova i HE się liczą. U CT celem rzutów przed wejściem są oba site'y i mid.
- **Granaty osobno** (lista „Granaty”): to samo ustawienie w 2 rundach, kolejność po liczbie rund. Flasha średnio od 0,2 oślepionego, HE od 5 obrażeń, molotov od 1 obrażenia albo pod site'em lub na midzie.

Progi są w `BestPlaysRules` (`Frequent…`) i wszystkie są szacowane.

**Jak często i z jakim skutkiem**: każdy wynik ma zdanie „Zagrane w 9 z 41 pistolówek, wygrane 4.” (`TotalRounds`, `Wins`). Nowy poziom pewności `Frequent` („Często grane”) wymaga co najmniej 5 rund zagrania i 20 rund tego rodzaju, inaczej „Mało rund”.

**Za mało rund**: komunikat podaje, ile rund tego rodzaju przeszukano, w ilu był atak na site i ile potrzeba. Gdy nie ma ani jednej, mówi to wprost.

**Kontrakt**: `Version = 3`, w wyniku `RoundKind`, w `BestNadeDto` `Wins` i `TotalRounds`, w `BestTacticDto` `TotalRounds` i `ModelWon`. Starsze wyniki zadań pokazują „Wynik wygasł”.

**Na czym sprawdzone.** Dziewięć własnych meczów z lokalnych powtórek (7 × Mirage, Anubis, Nuke), **nie demki pro**. Na Mirage wejście dało się wyznaczyć w: T pistolówka 14 z 14 rund, T eco 19 z 20, T force 25 z 26, CT eco 16 z 17, CT force 27 z 32. Jakości progów na demkach pro nie sprawdzono.

**Znane ograniczenie**: u CT rundy są grupowane po tym, gdzie zaatakowali T, a nie po ustawieniu obrony.

W diagnostyce rodzaj rundy wybiera `--kind=Pistol|Eco|Force|Full` (domyślnie `Any`).

---

## 4. Jak rzucić

### 4.1 Co pokazujemy z demki

| Element | Źródło | Jak pokazać |
|---|---|---|
| Gdzie stanąć | `Lineup.X/Y`, na radarze punkt rzutu | znacznik na radarze + nazwa strefy |
| W którą stronę | `Yaw` | strzałka z miejsca stania |
| Jak wysoko | `Pitch` | „Celuj ok. 28° w górę”; ujemny `Pitch` = w górę, między −5 a 5 „na wprost” |
| Ruch | `OnGround`, `Speed` | Stojąc / W marszu / W biegu / Z wyskoku (progi w `BestPlaysRules`) |
| Kucanie | `Crouched` | „Kucnij” tylko, gdy prawda |
| Skąd nabiec | próbka pozycji sekundę przed rzutem | `ApproachX/Y`, przerywana strzałka; null, gdy `Speed` < 15 |
| Kiedy | `SecondsIntoRound` | „0:48” |

**Kierunek na radarze**: wektor (cos `Yaw`, −sin `Yaw`) w **pikselach** obrazu, bo oś Y świata rośnie w górę. Obrazy map nie są kwadratowe, więc na ułamkach 0–1 strzałka byłaby przekrzywiona.

### 4.2 Czego się nie da

Napisz to na ekranie jednym zdaniem: **„Z demki nie wiadomo, którym przyciskiem myszy rzucono ani na co dokładnie celować. Najpewniej pokaże to film.”**

- Siła rzutu: nie ma jej w danych. Nie zgaduj po odległości.
- Punkt celowania: nie ma obrazu z gry. `setpos` ustawia kąt, więc na serwerze celownik widać od razu.
- Film: demka go nie zawiera. Po zapisaniu granatu do biblioteki można dodać własny film albo link; przycisk „Dodaj film” prowadzi do wpisu.
- Rzut w biegu lub z wyskoku: `Lineup` to chwila **wypuszczenia** granatu, nie startu. Pokaż „To miejsce wypuszczenia granatu. Zacznij wcześniej, według strzałki.”

### 4.3 Kopiowanie setpos

Komponent `HowToThrow` (S6) pokazuje wszystko z 4.1–4.3 dla każdego rzutu z `lineup`: w zapisanej taktyce i w „Z demek”. Komendę buduje jedno miejsce: `setposCommand`, przeniesione z `best-plays/labels.ts` do `features/nades/lineup.ts`. Instrukcja przy przycisku:

1. Włącz własny serwer z tą mapą.
2. W konsoli wpisz `sv_cheats 1`.
3. Wklej skopiowaną komendę. Staniesz w miejscu rzutu z ustawionym celownikiem.
4. Rzuć: {ruch, np. „stojąc”}.

**Do sprawdzenia na serwerze, zanim ekran opisze to jako pewne:** dane zawierają pozycję stóp, a kod już dziś odnotowuje, że nie wiadomo, czy `setpos` przyjmuje stopy, czy oczy (`PlayTexts.Setup`). Jeśli po wklejeniu gracz ląduje w podłodze, trzeba użyć `setpos_exact` albo dodać wysokość oczu. Do tego czasu zostaje słowo „przybliżone”.

---

## 5. Ekrany (S6, S7)

Zasady wspólne: teksty proste, bez skrótów; granaty oznaczone tak, jak ustaliła S2 (koniec z „G”); na desktopie radar i opis obok siebie bez przewijania strony; na telefonie radar u góry, opis pod nim.

### 5.1 Odtwarzacz taktyki (`TacticPlayback`)

```
┌ Zajęcie mida → wbicie na A ─────────────── Mirage · T · Full buy ┐
│ [1 Ustawienie][2 Zajęcie mida][●3 Wejście na A][4 Podłożenie]…   │
│ ┌───────────────────────────┐  3 z 6 · 0:48                      │
│ │                           │  WEJŚCIE NA A                      │
│ │     radar                 │  Najpierw dymne, potem flasha.     │
│ │   ①→   ③⟿ dymna           │                                    │
│ │      ②→     ④             │  Kto co robi                       │
│ │               ⑤ ⇢ rotacja │  ① Wejście (TY)  wchodzi pierwszy  │
│ │                           │  ③ Wsparcie                        │
│ │                           │     0:48 Dymna: odcina pomoc z CT  │
│ └───────────────────────────┘  ⑤ Lurk          rotacja na A      │
│ [◀ Poprzedni] [▶ Odtwórz] [Następny ▶]  ──●────────  1x 2x       │
└──────────────────────────────────────────────────────────────────┘
```

- **Wejście**: `content = { mapName, side, players, steps }`, `mySlots`, `stepIndex`, `onStepChange`. Rzut z `lineup` ma rozwijane „Jak rzucić” (`HowToThrow`). Komponent nie pobiera danych i nie wie, skąd są.
- **Klawisze**: ←/→ moment, spacja odtwarzanie. Zasady pomijania pól tekstowych jak w `RoundReplay`. Na telefonie przesunięcie palcem po opisie zmienia moment; po radarze nie, bo tam się klika.
- **Radar**: gracze jako koła z numerem w kolorze strony, ciągła strzałka = dokąd idzie, gruba przerywana = rotacja, linia ze strzałką = rzut, prostokąt „C4” = bomba, małe kropki = punkty z notatką. Kliknięcie gracza wyróżnia jego rzuty i drogę.
- **„Ja”**: gracze z `mySlots` mają obwódkę i podpis „TY”, a ich wiersz jest pierwszy.
- **Odtwarzanie jest skrócone**, bo runda ma do 2 minut, a na radarze liczą się zmiany. Moment trwa na ekranie połowę prawdziwego czasu, ale od 3 do 10 s; bez podanych czasów 5 s. Gracze idą po `Path` przez cały moment. Rzut startuje w tej części momentu, w której poleciał naprawdę (najpóźniej w 70%), i leci 1,2 s. Rzuty bez czasu startują po kolei. Zegar pokazuje czas rundy.
- **Dymna** zostaje widoczna w następnych momentach, dopóki nie minie 18 s czasu rundy od rozwinięcia (ogień 7 s); bez czasów tylko w swoim momencie.
- **Gracz bez pozycji w następnym momencie** przechodzi swoją drogę i znika na jej końcu.
- Zegar i animacja: użyj `useReplayPlayback` (jeden zegar w ref, bez renderowania Reacta co klatkę). Obliczenia trzymaj w czystych funkcjach `playback/tacticTimeline.ts`.
- `prefers-reduced-motion`: bez animacji, strzałki i lot widoczne od razu.
- Moment w adresie: `?tactic=<id>&step=3` (od 1), żeby dało się go wysłać i otworzyć z „Moich zadań”.

### 5.2 Edytor (Trener/Manager)

```
┌ Nazwa [Zajęcie mida → wbicie na A]  Ekonomia [Full buy ▾]  [Zapisz] ┐
│ Momenty: [1 Ustawienie][2 Mid][●3 Wejście][+ Dodaj]  ⧉ Kopiuj 🗑 ◀▶ │
│ ┌──────────────────┐  Faza [Wejście na A ▾]  Czas [0:48]            │
│ │ radar            │  Tytuł [Wejście na A        ]                  │
│ │ przeciągaj ①–⑤   │  Opis  [                    ]                  │
│ │                  │  ─ Gracze ─────────────────────────────        │
│ │                  │  ① Wejście  [Kuba ▾]   notatka  ☐ rotacja      │
│ │                  │  ② …                                           │
│ │ Bez pozycji: ⑤   │  ─ Rzuty ────────────────── [+ Dodaj rzut]     │
│ └──────────────────┘  0:48 Dymna · ③ Wsparcie · odcina pomoc  ✎ 🗑  │
└─────────────────────────────────────────────────────────────────────┘
```

- **Dodaj moment** kopiuje pozycje poprzedniego (bez rzutów, dróg i bomby), bo zwykle zmienia się dwóch graczy, nie pięciu. **Kopiuj** bierze wszystko.
- **Przeciągnięcie gracza** czyści jego `Path` w tym i w poprzednim momencie: zapisana droga z demki przestaje pasować, więc zostaje linia prosta. Dróg nie rysuje się ręcznie.
- **Gracz bez pozycji** czeka w zasobniku pod radarem; przeciągnięcie na radar go ustawia. „Usuń z momentu” odkłada go z powrotem.
- **Dodaj rzut**: wybierz gracza i typ, klik 1 = skąd (domyślnie pozycja gracza), klik 2 = dokąd, potem czas i cel. Albo „Wybierz z biblioteki”: przepisuje typ, punkty i `nadeEntryId`.
- **Punkty** mają osobną, zwiniętą sekcję „Notatki na radarze”. Punkt z podpiętym granatem ma „Zamień na rzut”; działa tylko, gdy granat ma lądowanie.
- **Przypisanie osoby lub roli** jest na graczu i obowiązuje w całej taktyce (`assignee.ts` zostaje).
- Usunięcie momentu pyta o zgodę, gdy moment ma treść. Zapis, `useUnsavedWork` i domyślny podgląd na telefonie jak dziś.
- Uwaga z dawnej zasady: kliknięcie pustego radaru **nie** dodaje już punktu. Robi to tylko wybrane narzędzie.

### 5.2a Decyzje dopisane przy S6 (dla S7)

- `TacticPlayback` (`features/tactics/components/playback/`): `content = { mapName, side, players, steps }`, `stepIndex`, `onStepChange`, opcjonalnie `mySlots`, `playerNames` (slot → osoba lub rola), `pointDetail` i `children` (pod opisem). Nazwę, ekonomię i przyciski pokazuje wywołujący. Przy zmianie wyniku nadaj mu nowy `key`.
- `HowToThrow` (`features/nades/components/`): `mapName`, `type`, `lineup`, `from`, opcjonalnie `second`, `zone`, `showRadar={false}`, gdy radar stoi obok. `lineup = null` pokazuje „Brak danych”.
- `setposCommand` i `formatMovement` są w `features/nades/lineup.ts`. `Lineup` w `bestPlaysApi` nie ma jeszcze `approachX/Y`; `HowToThrow` przyjmuje je jako opcjonalne.
- `ThrowRadar` dostał parametr `clock` (czas z zewnątrz) i `dimmed` na rzucie.
- Na telefonie palcem przewija się opis momentu. ←/→ i spacja należą do odtwarzacza, Shift + ←/→ zostaje dla wywołującego.

### 5.3 Lista taktyk i „Moje zadania”

- Karta: „6 momentów · 9 rzutów” zamiast liczby punktów.
- „Moje zadania” grupują wpisy po taktyce: najpierw rola („Grasz: Wejście”), pod nią rzuty i rotacje z czasem. Wpis otwiera taktykę na swoim momencie.

### 5.4 Widok „Z demek”

```
┌ Strona [T|CT]   Szukaj: 3 taktyk, 5 granatów (Zmień)   [Generuj] ┐
│ [Taktyki 3] [Granaty 5]                                          │
│ ◀  Taktyka 2 z 3  ▶                                              │
│ ┌──────────────────────────────────────────────────────────────┐ │
│ │ TacticPlayback (5.1)                                         │ │
│ └──────────────────────────────────────────────────────────────┘ │
│ Zagrano w 14 rundach (5 spotkań pro), wygrano 9.                 │
│ [Zapisz do Playbooka]  [Zobacz całą rundę]   ▸ Szczegóły         │
└──────────────────────────────────────────────────────────────────┘

┌ ◀  Granat 1 z 5  ▶ ──────────────────────────────────────────────┐
│ Dymna: T Spawn → Mid                              typowo 0:07    │
│ ┌ radar: skąd → dokąd ┐  Po co: zasłania mid na czas zajęcia.    │
│ │                     │  Jak rzucić                              │
│ │   ◉➤ ─ ─ ─ → ☁      │   1. Stań: T Spawn (znacznik ◉)          │
│ │      [Odtwórz]      │   2. Celuj w stronę strzałki, 28° w górę │
│ └─────────────────────┘   3. Rzuć stojąc                         │
│                          [Kopiuj setpos]  ▸ Jak użyć na serwerze │
│                          Z demki nie wiadomo, którym przyciskiem…│
│ [Zapisz do biblioteki]                            ▸ Szczegóły    │
└──────────────────────────────────────────────────────────────────┘
```

- **Jeden wynik na ekranie.** Poprzedni/następny, licznik, gest w bok na telefonie (na pasku tytułu i opisie, nie na radarze). W odtwarzaczu ←/→ zmienia moment, więc wyniki przełączają przyciski albo Shift + ←/→. Wybór w adresie: `&view=tactics&item=2`.
- **Statystyki zdaniem**: „Zagrano w 14 rundach (5 spotkań pro), wygrano 9.” W „Szczegółach”: „Zwykle przy takim ekwipunku wygrywa się 52% rund, tu 64%.” i zakres niepewności. Nie używaj „p.p.”, „serii” ani „szansy z modelu”.
- **Pewność**: `Confirmed` „Sprawdzone”, `Preliminary` „Mało rund”, `Example` „Przykład z jednego meczu”.
- **Zapisz do Playbooka**: okno z nazwą, ekonomią i pięcioma graczami, każdy z listą „osoba albo rola”. Domyślnie `suggestedRole`, ale tylko gdy nie powtarza się u dwóch graczy; inaczej puste. Zaznaczone „Dodaj granaty do biblioteki”. Zapis przez `POST /api/tactics` ze `steps`.
- **Zapisz do biblioteki**: `POST` granatu z punktem rzutu i lądowania; w opisie cel, sposób rzutu i komenda `setpos`, bo biblioteka nie ma osobnych pól na ustawienie.
- **Zobacz całą rundę**: istniejący `RoundReplay` w oknie, źródło `ProDemo`, bez zmiany rundy i bez „Utwórz tablicę”.
- Brak wyników, wynik wygasły albo `version` inne niż 2: jasny komunikat i przycisk „Generuj”.

---

## 6. Podział pracy

Zależności: S4 i S5 równolegle → S6 (po S2 i S4) → S7 (po S5 i S6).

**Między S5 a S7 karta „Z demek” na `develop` nie działa**, bo wynik ma już nowy kształt. Do `main` trafia dopiero całość.

### S4: backend momentów

| Pliki | Praca |
|---|---|
| `Core/Entities/` `TacticPlayer`, `TacticStep`, `TacticStepPosition`, `TacticThrow` (z `TacticThrowLineup`); zmiana `Tactic`, `TacticPoint` | 2.1 |
| `Core/Enums/` `TacticPhase`, `ThrowStyle` | 2.2 |
| `Infrastructure/Database/Configurations/` po jednej na encję; `ApplicationDbContext`; `IApplicationDbContext`; migracja `AddTacticSteps` | 2.1, 2.6 |
| `Features/Tactics/Shared/` `TacticContentDtos`, `TacticContentReader`, `TacticContentRules`, `MyRolesReader`, `NadeLibraryLinker` | 2.3–2.5 |
| `CreateTactic`, `UpdateTactic`, `GetTacticDetail`, `GetTactics`, `ImportTacticFromDemo`; `GetMyTacticPoints` → `GetMyTacticTasks` | 2.4, 2.7 |
| `Shared/Matching/TacticEffectivenessAggregator`, `Roster/DeleteTeamMember` | 2.7 |
| `Api/Endpoints/Tactics/TacticsEndpoints.cs` | 2.4 |
| Frontend: `services/tacticsApi.ts`, `constants/index.ts`, `hooks/useTactics.ts`, `labels.ts` (fazy), nowy `features/tactics/tacticPayload.ts` | typy i klient |
| Frontend, tylko tyle, by działało do S6: `TacticEditor`, `TacticList`, `MyTacticPoints` | niżej |

**Edytor na czas przejściowy**: pokazuje i zapisuje punkty **pierwszego** momentu, a resztę odsyła bez zmian przez `toUpdatePayload(tactic)` z `tacticPayload.ts`. Bez tego zapis w starym edytorze skasowałby momenty.

`Features/BestPlays` nie ruszaj. `best-plays/hooks/useBestPlays.ts` dalej używa `importFromDemo`, więc jego typy muszą się kompilować.

**Testy do napisania lub poprawy**: reguły walidacji; zapis podmienia momenty i zachowuje graczy; nowa taktyka ma 5 graczy i moment; `mySlots` z osoby, roli głównej i dodatkowej; zadania czterech rodzajów; cele dopasowania (spawn i późne rzuty pominięte, stare punkty jak dawniej); import dzieli na momenty; usunięcie członka czyści przypisania.

**Gotowe, gdy**
- [ ] po migracji każda dawna taktyka ma jeden moment „Cała taktyka” z tymi samymi punktami, granatami i przypisaniami;
- [ ] taktykę z kilkoma momentami da się utworzyć, odczytać i zapisać przez API bez utraty pól;
- [ ] „Moje zadania” pokazują też dawne punkty;
- [ ] `dotnet build`, `npm run build` i `npm run lint` przechodzą.

### S5: cała runda z demek

| Pliki w `Features/BestPlays` | Praca |
|---|---|
| `GenerateBestPlays/*` | bez `Source`; dwa odczyty; postęp: czytanie 5–70, liczenie 70–85, układanie momentów 85–100 |
| `Shared/BestPlaysLoader` | tylko `TrainingDemos`; bez drużyny i wykluczeń; zapamiętuje `Id` i `PlayedAtUtc` demki |
| `Shared/BestPlaysRules` | nowe progi, każdy z opisem; usunięte `Own*` i okna 20/35 s |
| `Shared/PlayExtract`, `Shared/PlayExtractor` | skrót rundy zamiast okna (`PlayWindow` znika) |
| nowe `SiteLocator`, `RoundOutline`, `PhaseDetector`, `RoundSimilarity`, `PatternFinder` | 3.3–3.7 |
| nowe `ThrowRelevance`, `ThrowPurpose`, `RoleAssigner`, `StepBuilder`, `PathSimplifier` | 3.6, 3.8–3.10 |
| `PlayTexts`, `NadeRanker`, `ThrowSelection`, `ThrowEffects`, `BestPlaysDtos`, `Uncertainty` (`Example`) | 3.11–3.13 |
| usunięte: `TacticRanker`, `TacticBuilder`, `ClosedSetMiner` | zastąpione |
| nowe `GetProRoundReplay/` + `BestPlaysEndpoints.cs` | 3.13 |
| `Jobs/Shared/JobRegistry.cs` | limit czasu zadania z 5 na 10 min |

Czyste funkcje bez bazy i plików: `PhaseDetector`, `RoundSimilarity`, `PatternFinder`, `ThrowRelevance`, `RoleAssigner`, `StepBuilder`. Wynik ma zależeć tylko od danych, nie od kolejności plików (jak dziś). Nie dodawaj migracji i nie zmieniaj `Features/Tactics` ani frontendu.

**Diagnostyka** (osobny projekt w `backend/tools`, wzór: `HarnasHub.Benchmarks`): dla pliku `.dem` albo timeline'u wypisuje rundy z fazami, rolami i powodem odrzucenia każdego granatu. Bez tego progów nie da się poprawić. Jeśli nie ma na czym jej uruchomić, napisz to wprost w podsumowaniu.

**Testy**: każda faza na sztucznej rundzie; zmyłka; runda bez podłożenia; Nuke (dwa site'y jeden nad drugim); scalanie momentów; tabela 3.8 wiersz po wierszu, także z `UtilityHits` null; role, remis i brak AWP; wynik niezależny od kolejności; próg schematu i przejście na `Example`; granat o rozrzuconych kątach odpada. `BestPlaysEndpointsTests` zakłada jeden endpoint i wymaga poprawki.

**Gotowe, gdy**
- [x] taktyka ma co najmniej 3 momenty, od ustawienia do końca rundy, i pięciu nazwanych graczy;
- [x] każdy rzut ma rzucającego, cel i sekundę;
- [x] żadna nazwa nie ma postaci „Typ · czas”;
- [x] w kodzie i tekstach generatora nie ma „Nasze mecze”;
- [x] progi sprawdzone na prawdziwych demkach albo jasno napisane, że nie było na czym.

### S6: edytor i odtwarzacz

| Pliki w `frontend/src/features/tactics` | Praca |
|---|---|
| `playback/tacticTimeline.ts` + test | czas momentów, pozycja gracza i granatu w chwili t |
| `components/playback/` `TacticPlayback`, `TacticRadar`, `StepStrip`, `StepDetails` | 5.1 |
| `components/TacticEditor.tsx` + `components/editor/` `StepEditor`, `PlayersEditor`, `ThrowEditor`, `RadarNotes` | 5.2 |
| `TacticList`, `MyTacticPoints` → `MyTacticTasks`, `TacticsTab` (`step` w adresie), `AddTacticForm` (tekst) | 5.3 |
| nowe `features/nades/lineup.ts` i `features/nades/components/HowToThrow.tsx`; `best-plays` importuje `setposCommand` i `formatMovement` stamtąd | rozdział 4 |
| `app/routes/PlaybookPage.tsx` | zmiana karty usuwa z adresu także `step` |
| `components/import/*` | po zapisie otwiera taktykę z momentami |
| usunięte: `TacticPin`, `TacticPointEditor`, gdy nic ich nie używa | |

Radar z rzutami dostarcza S2. Najpierw go przeczytaj; tego projektu S2 nie znała. Jeśli nie przyjmuje czasu z zewnątrz, rozszerz go o taki parametr zamiast pisać drugi. Przeciąganie: `useRadarPinDrag`.

**Gotowe, gdy**
- [ ] Trener tworzy taktykę z 3 momentami, rzutem i rotacją bez dotykania pól współrzędnych;
- [ ] Gracz przewija momenty przyciskami, suwakiem i klawiszami i widzi, które zadania są jego;
- [ ] dawna taktyka otwiera się ze wszystkimi punktami;
- [ ] na 1366×768 radar i opis mieszczą się bez przewijania strony, a na 375 px nic nie wychodzi w bok;
- [ ] `TacticPlayback` nie importuje niczego z `services` poza typami.

### S7: widok „Z demek”

| Pliki | Praca |
|---|---|
| `services/bestPlaysApi.ts` | kontrakt z 3.13 |
| `features/best-plays/components/` `BestPlaysTab`, `GenerateForm` (bez źródła), nowe `ResultPager`, `TacticResult`, `NadeResult` (z `HowToThrow` z S6); `SaveTacticForm` | 5.4, 4 |
| usunięte: `NadeCard`, `TacticCard`, `NadeResults`, `TacticResults`, `RadarSection` | zastąpione |
| `labels.ts`, `hooks/useBestPlays.ts` | teksty, zapis przez `createTactic` |
| `app/routes/PlaybookPage.tsx` | zmiana karty lub mapy usuwa z adresu także `view` i `item` |
| `services/replayApi.ts`, `hooks/useRoundReplay.ts`, `RoundReplay.tsx` | źródło `ProDemo`, bez tworzenia tablicy |
| Backend: `ImportTacticFromDemo` bez `Positions`, gdy nic ich już nie wysyła | sprzątanie |
| Backend, test zgodności nazw `PlayPhase`/`TacticPhase` i `ThrowMovement`/`ThrowStyle` | 2.2 |

**Gotowe, gdy**
- [ ] na ekranie jest zawsze jeden wynik i licznik, bez długiej listy;
- [ ] przy każdym granacie widać gdzie stanąć, w którą stronę celować i jak się ruszać, albo „brak danych”;
- [ ] nie ma „G”, „p.p.” ani wyboru „Nasze mecze”;
- [ ] zapisana taktyka otwiera się w Playbooku z tymi samymi momentami, rzutami i drogami;
- [ ] stary link z `?job=` pokazuje komunikat, a nie błąd.

### 5.4b Decyzje dopisane przy S10

- Obok strony jest lista „Rodzaj rundy” (3.16). Przy wyborze po częstości formularz mówi to jednym zdaniem, a przy „Eco” dodaje, że obejmuje semi-eco.
- Po odświeżeniu strony formularz bierze stronę i rodzaj rundy z pokazanego wyniku.
- Zdanie o wyniku to teraz „Zagrane w 14 z 123 rund z zakupem, wygrane 9.”, przy granacie „Rzucony tak w …”. Liczba spotkań pro jest w „Szczegółach”.

### 5.4a Decyzje dopisane przy S7

- Liczby wyników (`nadeCount`, `tacticCount`) są schowane pod „Zmień”; strona widoczna od razu.
- Widok i numer wyniku w adresie: `view=tactics|nades`, `item` od 1. Nowe generowanie zaczyna od pierwszego.
- Moment taktyki z „Z demek” nie jest w adresie (jest tylko dla zapisanych taktyk).
- Lot i kierunek celowania są na jednym radarze granatu (`AimArrow`, wspólny z `HowToThrow`).
- Zakres niepewności taktyki to przedział różnicy dodany do zwykłego procentu wygranych, przycięty do 0–100%.
- `POST /api/tactics/import-demo` nie przyjmuje już `positions`.

---

## Do potwierdzenia przez użytkownika

Nic z tego nie blokuje pracy; w nawiasie to, co robimy domyślnie.

1. Czy `setpos` z danych demki stawia gracza poprawnie. Wystarczy jedna próba na serwerze (opis „przybliżone”).
2. Czy pokazywać pojedyncze rundy pro, gdy demek jest za mało na powtarzalny schemat (tak, z wyraźnym podpisem).
3. Czy dawne taktyki mają zostać jako jeden moment z punktami do ręcznego uporządkowania (tak).
