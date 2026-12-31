# Analiza naszych meczów na podstawie demek pro — projekt

> Status: projekt (sesja A1, 2026-12-31). Nic z tego nie jest jeszcze w kodzie. A2 robi backend, A3 ekrany.
> **[szacunek]** = wartość startowa do sprawdzenia na prawdziwych demkach. **[niepewne]** = nie da się tego potwierdzić w repo.
> Przy pisaniu nie było ani jednej prawdziwej demki pro, więc żadna liczba poniżej nie jest zmierzona na danych.
> Ścieżki `Features/…` liczą się od `backend/src/HarnasHub.Application/`.

## 0. Decyzje w skrócie

1. Model szansy na rundę uczy się **tylko na demkach pro**. Nasze mecze służą do sprawdzenia i nie blokują włączenia.
2. Wnioski „dobrze / źle” powstają z porównania z drużynami pro na tej samej stronie i, gdy starcza demek, na tej samej mapie. Stałe progi typu „≥ 70% dobrze” znikają.
3. Gdy próba pro jest za mała, **nie ma oceny**. Nie wracamy po cichu do starych progów.
4. Porównujemy **drużynę z drużyną**. Dzisiejsze `ProBenchmarks` są na gracza i zostają bez zmian dla trendów graczy.
5. Bez zewnętrznego AI. Bez usuwania danych. Jedna migracja, która tylko dodaje.

**Skutek, o którym trzeba wiedzieć:** dopóki nie ma demek pro, listy „Co poszło dobrze”, „Co poszło źle” i „Do przećwiczenia” będą puste, z informacją, ile demek wgrać. To wynika wprost z punktu 3.

## 1. Trening modelu tylko na demkach pro

### Dane

| Krok | Dziś | Po zmianie |
|---|---|---|
| Uczenie i test | `TrainingDemos` + nasze `MatchDemoAnalyses` | tylko `TrainingDemos` |
| Ten sam mecz u nas i w demkach pro (`GameSignature`) | liczy się jako nasz | wypada z uczenia i testu, zostaje do sprawdzenia |
| Nasze mecze | uczą albo testują | czytane osobno, dopiero po dopasowaniu modelu |
| Nieczytelny plik naszego meczu | wlicza się do `TooManyUnreadable` | pomijany z wpisem w logu, nie blokuje treningu |

`TrainingMatchLoader` ma dwie metody: `LoadProAsync` i `LoadOwnAsync`. Obie czytają po jednym pliku, z pominięciem `TimelineMemoryCache`, i trzymają w pamięci tylko `RoundModelMatch`. Sygnatury naszych meczów bierz z `OwnMatchSignatures`, bez drugiego sposobu liczenia.

`RoundModelTraining.Run` dostaje `pro` i `own` jako dwa osobne parametry. `own` trafia wyłącznie do `ModelEvaluator`. Nie może wpłynąć na podział, wybór kary, wagi ani tabelę częstości (`FrequencyBaseline`).

### Podział

Bez zmian w `DataSplit`: 30% do testu, całe serie razem, najnowsze nowe serie do testu, a mecz raz użyty w teście nigdy nie wraca do uczenia. Stare wpisy naszych meczów w `SplitJson` zostają i niczemu nie szkodzą, bo cel liczy się tylko z meczów podanych w danym przebiegu.

### Warunek włączenia

| Kryterium (`GateCheck`) | Po zmianie |
|---|---|
| `MinimumData` | 100 meczów i 2000 rund, **tylko pro** |
| `MinimumTestMatches`, `BeatsBaseline`, `BeatsConstant`, `Calibration` | progi bez zmian, liczone na teście pro |
| `NotWorseThanActive` | bez zmian; wyjątek: gdy włączona wersja uczyła się na naszych meczach → `NotApplicable`, żeby stary model nie zatrzymał przejścia |
| `OwnMatches` | liczone na **wszystkich** naszych czytelnych meczach (żaden nie uczył modelu), min. 10. Gorszy wynik niż tabela → nowy stan `GateStatus.Warning`, **nie blokuje** |

- `Passed` = żadne kryterium nie ma stanu `Failed`. `Warning` dopisz **na końcu** enuma. Nazwy pól w `EvaluationJson` zostają, żeby stare wersje dalej się czytały.
- Nie podnoś `RoundFeatures.Version`: cechy się nie zmieniają.
- Tekst ostrzeżenia: „Na naszych meczach model myli się bardziej niż prosta tabela. Kluczowe momenty sprawdzaj uważniej.”

### Obecne wersje i akceptacje

| Co | Zachowanie |
|---|---|
| Wersja z `OwnMatchCount > 0`, wyłączona | zostaje na liście z plakietką „Uczyła się na naszych meczach”; włączenie zwraca nowy błąd `RoundModel.LearnedFromOwnMatches` |
| Wersja z `OwnMatchCount > 0`, włączona | działa dalej z tą samą plakietką, aż włączysz nową. Nie wyłączamy jej automatycznie |
| Nowe wersje | zapisują `OwnMatchCount = 0`; liczba naszych meczów ze sprawdzenia jest w `EvaluationJson.TestOwnMatches` |
| Zatwierdzone kluczowe momenty | mechanizm bez zmian: odcisk zawiera `VersionId`, więc po zmianie wersji trener zatwierdza je ponownie. Wiersze zostają w bazie |

Tekst błędu: „Ta wersja uczyła się także na naszych meczach. Wytrenuj nową, tylko na demkach pro.”

`TrainingDataSummary.IsEnough`, `MatchCount`, `RoundCount` i `SeriesCount` liczą tylko pro. Nasze mecze zostają osobno, bo panel pokazuje, ile z nich nadaje się do kluczowych momentów. `ReadinessAdvice` nie może już radzić wgrywania naszych demek po to, żeby model się uczył.

## 2. Wnioski i progi z pro

### Miary drużynowe

Jedna obserwacja = jedna drużyna, jedna strona, jedna demka. Jedna demka pro daje więc po dwie obserwacje na stronę.

`TeamStatCalculator.Compute(DemoTimeline timeline, IReadOnlySet<long> team)` to czysta funkcja, **ta sama dla pro i dla nas**. Zwraca zdarzenia: miara, strona, numer rundy, wartość. Dla pro wołaj ją dwa razy, z drużyną z T i z CT pierwszej rundy. Stronę w rundzie daje `TimelineTeamResolver.OurSide`. Liczą się rundy ze znanym zwycięzcą i znaną stroną.

Istniejących definicji użyj, nie pisz drugich: `BuyTypeClassifier`, `TradeAnalyzer.FindAvenger` (5 s), `ClutchAnalyzer`, `PlayerMetricRules.SupportRadius` / `SupportHeight`, zasady z `PositionMetrics` dla samotnej śmierci. Potrzebne części wydziel do wspólnej metody. To są **definicje**, nie oceny, i zostają stałe, tak samo jak minimalne próby.

**Miary oceniane po jednym meczu**

| Kod | Strony | Licznik / próba | Lepiej | Min. nasza próba | Zastępuje |
|---|---|---|---|---|---|
| `full-buy` | T, CT | wygrane / rundy na pełnym zakupie | więcej | 4 | `buy-full` |
| `openings` | T, CT | wygrane / pierwsze pojedynki | więcej | 4 | `opening-t`, `opening-ct` |
| `advantage` | T, CT | wygrane rundy / rundy po naszym pierwszym zabójstwie | więcej | 4 | nowa |
| `comeback` | T, CT | wygrane rundy / rundy po stracie pierwszego gracza | więcej | 4 | nowa |
| `after-plant` | T | wygrane / rundy z naszym plantem | więcej | 4 | `post-plant` |
| `retake` | CT | wygrane / rundy z plantem rywala | więcej | 4 | `retakes` |
| `traded` | T, CT | śmierci pomszczone w 5 s / śmierci od rywala | więcej | 10 | `trades` |
| `alone` | T, CT | śmierci bez kolegi w pobliżu / śmierci z pozycją | mniej | 10 | nowa |
| `unused-nades` | T, CT | śmierci z ≥ 2 granatami / śmierci na pełnym zakupie (parser ≥ 5) | mniej | 8 | nowa |

**Miary tylko w statystykach mapy** (w jednym meczu jest ich 1–3, więc ocena byłaby zgadywaniem)

| Kod | Strony | Min. nasza próba | Zastępuje |
|---|---|---|---|
| `pistol` | T, CT | 8 | `pistols` |
| `second-round` (runda po pistolówce, osobno po wygranej i przegranej) | T, CT | 8 | nowa |
| `force`, `eco`, `semi-eco` | T, CT | 8 | `buy-force`, `buy-eco`, `buy-semieco` |
| `against-eco` | T, CT | 8 | `anti-eco` |
| `clutch` (wariant: 1v1, 1v2, 1v3+) | T, CT | 8 | `clutches` |

- Kod wniosku = kod miary + strona, np. `full-buy-t`. To **nowe kody, bo zmienia się znaczenie**: oceny trenera wystawione starym regułom zostają w bazie, ale nie ważą nowych wniosków. Nie trzeba filtrować po `RulesVersion`. Podnieś tylko `MatchInsightRules.Version` na 4.
- `InsightPracticeCatalog.Find` obcina końcówkę `-t` / `-ct` i szuka po kodzie miary.
- Mecz pokazuje miary „tylko w statystykach mapy” jako goły fakt („Pistolówki: 0 z 2”), bez tonu.

**Co z regułami, które nie mają odpowiednika**

| Reguła | Decyzja |
|---|---|
| `opening-zone`, `opening-worst`, `opening-best` | neutralny fakt „Najwięcej pierwszych pojedynków tracicie w: …”. Strefa jest za rzadka na próg, a na Dust2 i Inferno stref nie ma |
| `entry-player`, `clutcher` | neutralny fakt o graczu. Ocenę gracza dają trendy i `ProBenchmarks` |
| `side-imbalance`, `site-preference` | neutralny fakt; przy wyborze bombsite'u pokaż obok podział pro |
| pozostałe reguły w `MapInsightRules` | zastąpione miarami z tabel wyżej |

### Skąd bierze się wartość pro

Bierz pierwszy poziom, który istnieje **dla tej miary, strony i wariantu**:

1. ta mapa, pełna próba,
2. wszystkie mapy razem, pełna próba,
3. wszystkie mapy razem, mała próba,
4. ta mapa, mała próba,
5. brak → bez oceny.

Kolejność jest taka sama jak w `ProComparisonBuilder`. Poziom liczy się według demek z daną miarą: **pełny od 10, mały od 5**, zawsze z **co najmniej 3 różnych serii** (`SeriesKey`). Dodatkowo miara musi mieć w pro co najmniej 30 prób **[szacunek]**.

- Miara udziałowa: wartość pro = suma liczników / suma prób. Zakres = 25–75 percentyl po obserwacjach z minimalną próbą; gdy jest ich mniej niż 8, zakres pusty.
- Miara liczbowa (sekundy, sztuki): wartość = mediana obserwacji, zakres jak wyżej.

### Kiedy piszemy „gorzej” lub „lepiej”

Nasze x z n, pro X z N:

```
p1 = (x + 1) / (n + 2)        p2 = (X + 1) / (N + 2)
z  = (p1 − p2) / √( p1(1 − p1)/(n + 2) + p2(1 − p2)/(N + 2) )
```

| Miejsce | Ocena, gdy |
|---|---|
| jeden mecz | \|z\| ≥ 1,645 **i** \|x/n − X/N\| ≥ 0,10 |
| statystyki mapy (do 20 meczów) | \|z\| ≥ 1,96 **i** \|x/n − X/N\| ≥ 0,05 |

W pozostałych przypadkach: „Bez wyraźnej różnicy”. **Nie pisz „jak pro”**: przy małej próbie brak różnicy nie jest dowodem.

Od ilu w jednym meczu pojawia się ocena (policzone tym wzorem, pro N = 180):

| Nasza próba | Pro | „Gorzej” od | „Lepiej” od |
|---|---|---|---|
| 6 rund | 50% | 0 z 6 | 6 z 6 |
| 6 rund | 70% | 2 z 6 | nigdy |
| 8 rund | 50% | 1 z 8 | 7 z 8 |
| 11 pojedynków | 50% | 2 z 11 | 9 z 11 |
| 35 śmierci (pomszczone) | 25% | 4 z 35 | 14 z 35 |

Wiersze tabeli są gotowymi przypadkami testowymi dla A2.

Jak często reguła się myli **[szacunek]** — policzone dla 9 miar z pierwszej tabeli (16 par miara–strona), przy założonych typowych próbach i wartościach pro, jakby zdarzenia były niezależne:

- drużyna grająca dokładnie jak pro dostanie średnio ok. 0,5 fałszywego „gorzej” i 0,4 fałszywego „lepiej” na mecz,
- prawdziwa różnica 25 pkt proc. wyjdzie w jednym meczu w ok. 40% przypadków, 15 pkt w ok. 20%,
- w statystykach mapy (n = 120, N = 120) różnica 15 pkt wychodzi w ok. 70% przypadków, a fałszywe oceny niemal znikają.

Wniosek: **jeden mecz to wskazówka, statystyki mapy to ocena.** Ekran meczu ma to mówić (rozdział 4).

### Ograniczenie, którego nie da się obejść

Wygrane rundy zależą od rywala: pro grają z pro, my z naszą ligą. 60% na pełnym zakupie u nas i u pro nie znaczy tego samego. Mniej zależą od rywala miary zachowania: `traded`, `alone`, `unused-nades`, granaty i ustawienia. Dlatego w „Do przećwiczenia” przy równym wyniku miara zachowania idzie przed miarą wygranych rund.

## 3. Co jeszcze da się porównać z pól `DemoTimeline`

Te miary nie mają „lepszej” strony, więc są **neutralne**: „inaczej niż pro”, bez tonu i bez listy „źle”. Pokazujemy je, gdy nasza mediana leży poza zakresem 25–75% pro i mamy co najmniej 6 rund. Drużyna grająca jak pro i tak wypadnie z zakresu w ok. 13% przypadków przy 6 rundach i 5% przy 12 (symulacja).

| Kod | Strona | Jak liczyć | Pola | Mapy |
|---|---|---|---|---|
| `first-contact` | T | sekunda pierwszego zabójstwa rywala w rundzie | `Kills` | wszystkie |
| `entry-time` | T | patrz niżej | `Positions`, `BombPlant` | wszystkie |
| `plant-time` | T | sekunda plantu | `BombPlant` | wszystkie |
| `plant-rate` | T | rundy z plantem / rundy T | `BombPlant` | wszystkie |
| `plant-site` | T | udział plantów na A | `BombPlant.Site` (gdy null, pomiń) | wszystkie |
| `entry-smokes`, `entry-flashes`, `entry-fire`, `entry-he` | T | granaty danego typu od 20 s przed wejściem do 5 s po nim, lądujące do 1200 jednostek od plantu | `Grenades` z `Landing` | wszystkie |
| `nades-full-buy` | T, CT | rzucone granaty na rundę pełnego zakupu | `Grenades` | wszystkie |
| `nade-damage` | T, CT | obrażenia HE i ogniem w rywali na rundę | `UtilityHits` (parser ≥ 7, null = brak danych) | wszystkie |
| `ct-setup` | CT | liczba graczy na A / środku / B w 15. sekundzie, najczęstszy układ | `Positions` + `MapAreaResolver.Resolve` | Mirage, Ancient, Anubis, Cache |
| `awp-rounds` | T, CT | rundy pełnego zakupu z AWP / rundy pełnego zakupu | `Economy.PrimaryWeapon` | wszystkie |

**Wejście na bombsite (`entry-time`).** Tylko rundy z plantem. Punkt odniesienia = miejsce tego plantu. Szukaj ostatniego pobytu co najmniej 2 żywych T w promieniu 650 jednostek i do 170 w pionie przed plantem. Wejście = pierwsza sekunda tego pobytu, przerwy do 3 s się nie liczą. Wartości są w `BestPlaysRules` (`OnSiteRadius`, `SiteHeight`, `GroupPlayers`, `StayGapSeconds`, `ExecuteLeadSeconds`, `ExecuteTailSeconds`, `NearSiteRadius`, `CounterTerroristSetupSecond`): użyj ich, nie kopiuj. Nie wołaj `PhaseDetector`, bo wymaga układu mapy z co najmniej 3 plantów. Progi sprawdzono dotąd tylko na naszych meczach **[niepewne dla pro]**.

Rundy bez plantu nie mają czasu wejścia. Ekran ma pisać „w rundach z plantem”.

**Czego nie da się porównać**

| Co | Dlaczego |
|---|---|
| Skuteczność flashy | sprawdzone demki HLTV nie mają zdarzenia `player_blind` |
| Asysty po flashu (`AssistedFlash`) w demkach pro | **[niepewne]**, nie używaj, dopóki A2 nie sprawdzi na prawdziwej demce |
| Celność, spray, ustawienie celownika | oś czasu nie ma strzałów ani kierunku patrzenia |
| Ruch dokładniejszy niż 1 s, peeki | pozycje są raz na sekundę |
| Komunikacja, dźwięk | nie ma ich w demce |
| Ustawienia CT na Dust2, Inferno i Nuke | Dust2 i Inferno nie mają skalibrowanych stref, Nuke nie ma podziału na A i B |

## 4. Jak to pokazać

Każdy wniosek ma trzy części: **U nas**, **U pro**, **Zrób**. Pod nimi drobny opis skali: „12 demek z Mirage” albo „34 demki ze wszystkich map”.

Zasady tekstu:

- udziały zawsze z próbą: „2 z 7 (29%)”, nie samo „29%”,
- pro: „70%”, a gdy jest zakres: „70% (zwykle 60–80%)”,
- żadnych słów: mediana, percentyl, próba, istotność, benchmark,
- mała próba pro: plakietka „Mało demek pro”,
- na górze listy w meczu: „To jeden mecz, więc traktuj to jako wskazówkę. Pewniejszy obraz jest w statystykach mapy.”

| Miara | U nas X, u pro Y | Zrób Z |
|---|---|---|
| `full-buy` | Na pełnym zakupie po stronie {T/CT} wygraliście 1 z 8 rund. Pro wygrywają 50%. | Rozegrajcie na sucho 2 ustalone taktyki z pełnym utility i omówcie przegrane rundy. |
| `openings` | Pierwszy pojedynek po stronie {T/CT} wygraliście 2 z 11 razy. Pro 50%. | Flash przed peekiem i kolega gotowy pomścić. |
| `advantage` | Po pierwszym zabójstwie wygraliście 2 z 6 rund. Pro 72%. | Po zdobyciu przewagi zwolnijcie i grajcie parami, bez pojedynczych peeków. |
| `comeback` | Po stracie pierwszego gracza wygraliście 0 z 9 rund. Pro 28%. | Ustalcie, kto po stracie gracza decyduje: szybkie wejście czy przegrupowanie. |
| `after-plant` | Po naszym plancie wygraliście 2 z 7 rund. Pro 70%. | Ustalcie pozycje po plancie na A i B i rozegrajcie sytuacje 3v3. |
| `retake` | Odbiliście 0 z 9 bombsite'ów. Pro 30%. | Ćwiczcie retake 3v3: wspólne wejście i utility przed peekiem. |
| `traded` | Pomściliście 4 z 35 śmierci. Pro 25%. | Wchodźcie parami: druga osoba z celownikiem tam, skąd padnie strzał. |
| `alone` | W 19 z 35 śmierci nikogo nie było obok. U pro 35%. | Nie zajmujcie pozycji, do której nikt nie zdąży dojść. |
| `unused-nades` | W 9 z 14 śmierci zostały co najmniej 2 granaty. U pro 35%. | Rzućcie utility przed pierwszym kontaktem, ustalcie kolejność. |
| `entry-time` | Na bombsite wchodzicie zwykle w 48. sekundzie (w rundach z plantem). Pro w 70. (zwykle 55–85). | Bez zadania. Dopisz: „Inaczej, niekoniecznie gorzej.” |
| `entry-smokes` | Przy wejściu rzucacie zwykle 1 smoke. Pro 3 (zwykle 2–3). | Dobierzcie brakujące smoke'i w bibliotece granatów. (link do biblioteki z tą mapą) |
| `ct-setup` | Zaczynacie najczęściej 2 na A, 1 na środku, 2 na B. Pro: 2–1–2 w 45% rund. | Bez zadania. |

**Liczby w tabeli są przykładami układu tekstu, nie wartościami pro.** Nie wpisuj ich do kodu ani do interfejsu.

Teksty składa backend (jak dziś), w `ProInsightTexts`. Liczby lecą też osobno w polu `comparison`, żeby A3 mógł narysować pasek bez rozbierania zdania.

**Gdzie:** wszyscy widzą porównania w zakładce Przegląd. Pełna lista z ocenami trenera jest w Raporcie trenera. Statystyki mapy mają te same karty dla wielu meczów.

## 5. Ile demek pro trzeba i co widać, gdy ich brakuje

| Demek na mapie (min. 3 różne serie) | Status | Co działa |
|---|---|---|
| 0–4 | Brak | porównanie ze wszystkimi mapami razem, jeśli tam jest ≥ 5 demek |
| 5–9 | Mało | jw.; wartości tej mapy tylko, gdy nie ma innych |
| 10–14 | Wystarczy | porównanie z tą mapą |
| ≥ 15 | Dobrze | jw., dokładniej |

**Cel: 15 demek na mapę**, tak jak dzisiejsze `RecommendedDemosPerMap`. Siedem map × 15 = 105, czyli wystarczy też na model (100). **Zacznij od map, które gracie**: 10 demek z 3 map daje więcej niż po 4 z każdej. Najlepiej różne drużyny.

O ile może się mylić wartość pro (95%, najgorszy przypadek, 0,98/√n) **[szacunek]**:

| Miara (prób na demkę i stronę, założone) | 5 demek | 10 | 15 |
|---|---|---|---|
| Pistolówki (2) | ±31 pkt | ±22 | ±18 |
| Pełny zakup, po plancie (12) | ±13 | ±9 | ±7 |
| Pierwsze pojedynki (24) | ±9 | ±6 | ±5 |
| Śmierci: pomszczone, samotne (80) | ±5 | ±3 | ±3 |

Rundy z jednej demki są do siebie podobne, więc prawdziwa niepewność jest większa. Wzór na `z` i tak bierze N pod uwagę, więc przy małej liczbie demek ocen będzie po prostu mniej.

**Co widzi manager (panel Demki pro):** jeden wiersz na mapę, najpierw mapy z brakami: „Mirage — 7 z 15 demek. Mało. Wgraj jeszcze 3, żeby porównywać z tą mapą.” Przy zbyt małej liczbie serii: „Te demki są z 2 serii. Dodaj inne drużyny.” Przy starych demkach w trakcie uzupełniania: „Przeliczam 4 z 12 demek.”

**Co widzą gracze i trener (mecz, statystyki mapy):**

| Sytuacja | Tekst |
|---|---|
| Brak wartości pro | „Nie mamy jeszcze z czym porównać tego meczu: za mało demek pro.” Managerowi dodatkowo link „Wgraj demki pro”. |
| Porównanie ze wszystkimi mapami | „Porównanie ze wszystkimi mapami, bo z {mapa} mamy {n} demek.” |
| Jest pro, nic nie odstaje | „W tym meczu nic wyraźnie nie odstaje od pro.” |
| Nasza próba za mała | miara trafia do zwiniętej listy „Za mało rund, żeby ocenić” |
| Nie rozpoznano naszej drużyny | bez zmian (`team-unknown`) |

## 6. Podział prac

### A2 — backend

**Baza (jedna migracja, tylko dodaje):**

- `TrainingDemos.TeamStatsJson` (text, null) i `TrainingDemos.TeamStatsVersion` (int, null),
- tabela `ProTeamBenchmarks`: `Id`, `MapName?`, `Side`, `Measure` (varchar 32), `Variant` (varchar 16, puste gdy brak), `Demos`, `Series`, `Observations`, `Numerator`, `Samples`, `Value`, `Low?`, `High?`, `SmallSample`. Zawartość podmienia się w całości, tak jak w `ProBenchmarks`, więc unikalny indeks nie jest potrzebny.

`TeamStatsJson` = sumy na drużynę (1 lub 2), stronę, miarę i wariant. Dla miar liczbowych: lista wartości z rund. Bez graczy i nazw drużyn. Nie ma `dotnet-ef`: migrację wygeneruj sposobem z pamięci projektu.

**Nowe pliki:**

| Plik | Co robi |
|---|---|
| `Features/ProBenchmarks/Shared/Team/TeamMeasure.cs` | lista miar: kod, strony, rodzaj, kierunek, minimalna próba, czy oceniana w jednym meczu |
| `…/Team/TeamStatCalculator.cs` + pliki częściowe `.Rounds`, `.Combat`, `.Utility`, `.Positions` | zdarzenia miar z osi czasu |
| `…/Team/SiteEntry.cs` | czas wejścia z rozdziału 3 |
| `…/Team/TeamStatsJson.cs` | zapis, odczyt, stała `Version = 1` |
| `…/Team/TeamBenchmarkAggregator.cs` | wartości i poziomy próby |
| `…/Team/TeamBenchmarkStore.cs` | podmiana wierszy tabeli, wybór poziomu dla mapy |
| `…/Team/ProVerdict.cs` | wzór na `z` i progi (jedyne miejsce) |
| `…/Team/ProCoverage.cs` | status mapy i liczba brakujących demek |
| `Features/ProBenchmarks/GetProCoverage/*` | zapytanie do `GET /api/admin/pro-demos/coverage` (Manager) |
| `Features/MatchAnalysis/Shared/ProInsightTexts.cs` | teksty z rozdziału 4 |
| `backend/src/HarnasHub.Core/Entities/ProTeamBenchmark.cs` + konfiguracja EF | tabela |
| `backend/src/HarnasHub.Infrastructure/BackgroundServices/TeamStatsBackfillService.cs` | uzupełnia stare demki |

**Zmieniane pliki:**

| Plik | Zmiana |
|---|---|
| `Features/RoundModel/TrainRoundModel/{TrainingMatchLoader,TrainRoundModelHandler}.cs`, `RoundModelTraining.cs`, `ModelEvaluator.cs`, `ModelEvaluator.Gate.cs`, `ModelEvaluation.cs` | rozdział 1 |
| `Features/RoundModel/Shared/{TrainingDataSummary,RoundModelErrors,ActiveRoundModel}.cs`, `ActivateModelVersion/*`, `GetModelReadiness/*`, `GetTrainingDemos/*`, `GetModelVersions/*` | liczenie tylko pro, nowy błąd, pole `learnedFromOwnMatches` w wersji |
| `Features/RoundModel/AnalyzeTrainingDemo/AnalyzeTrainingDemoHandler.cs`, `DeleteTrainingDemo/*` | policz `TeamStatsJson`; przelicz obie tabele w tej samej transakcji pod `IProBenchmarkLock` |
| `Infrastructure/BackgroundServices/ProBenchmarkRecalculationService.cs` | przelicza też nową tabelę |
| `Features/MatchAnalysis/Shared/MatchInsightRules*.cs`, `Analysis/MapInsightRules.cs`, `Analysis/MapAnalyticsAggregator.cs` | wnioski z rozdziału 2; wejście to surowa oś czasu, nasza drużyna i wartości pro |
| `Features/MatchAnalysis/Shared/MatchTimelineDtos.cs`, `Summary/{MatchSummaryBuilder,MatchSummaryDtos,InsightPracticeCatalog}.cs` | pole `comparison`, lista `comparisons`, `proStatus` |
| `GetMatchInsights`, `GetMatchSummary`, `GetMapAnalytics`, `RateInsight`, `Common/Notifications/TeamNotifications.cs` | wczytują wartości pro i przekazują dalej. **Wszystkie muszą dostać te same**, inaczej ocena wniosku zwróci `InsightNotFound` |
| `Api/Endpoints/Admin/ProDemoEndpoints.cs` | `coverage` |
| `frontend/src/services/{matchAnalysisApi,matchSummaryApi,modelApi,proDemosApi}.ts`, `constants/index.ts` | tylko typy i adresy |
| `docs/ARCHITECTURE-AI-COACH.md` | zdanie o kierunku modelu w rozdziale 1, „Podsumowanie meczu z reguł”, „Model szansy na rundę” |

**Kontrakt dla A3** (nowe pola są opcjonalne, `proComparisons` jeszcze zostaje):

```ts
export type ProVerdict = 'Better' | 'Worse' | 'NoClearDifference' | 'Different' | 'TooFewRounds' | 'NoReference'

export interface ProTeamComparison {
  code: string            // e.g. "full-buy-t"
  title: string
  side: 'T' | 'CT'
  unit: 'Share' | 'Seconds' | 'Count' | 'Setup'
  verdict: ProVerdict
  ourText: string         // "2 z 7 (29%)"
  proText: string | null  // "70% (zwykle 60–80%)"
  action: string | null
  ourValue: number | null
  proValue: number | null
  proLow: number | null
  proHigh: number | null
  proDemos: number
  allMaps: boolean
  smallSample: boolean
  rounds: number[]
}

// MatchInsight:  comparison?: ProTeamComparison
// MatchSummary, MapAnalytics:  comparisons?: ProTeamComparison[]
//                              proStatus?: { status: 'None' | 'AllMaps' | 'Map'; mapDemos: number; demosNeeded: number }
// GET /api/admin/pro-demos/coverage:
//   { goal: number; pendingDemos: number; maps: { map: string; demos: number; series: number;
//     status: 'None' | 'Few' | 'Enough' | 'Good'; demosNeeded: number; seriesNeeded: number }[] }
```

`rounds` = rundy stojące za wnioskiem: przegrane przy „Worse”, wygrane przy „Better”, przy śmierciach te, w których do nich doszło.

**Uzupełnianie starych demek.** `TeamStatsBackfillService` wzoruje się na `PlayerMetricBackfillService`: po starcie bierze demki z `TeamStatsVersion` pustym lub starszym, czyta zapisane zanonimizowane osie **po jednej**, z pominięciem `TimelineMemoryCache`, zapisuje, a tabelę przelicza raz na końcu. Nie trzeba wgrywać demek ponownie. Boty mają identyfikator 0: nie wliczaj ich do drużyny.

**Pamięć (0,5–1 GB).** Nic nie trzyma więcej niż jednej osi pro naraz. Strona meczu czyta tylko gotowe wiersze `ProTeamBenchmarks`, nigdy osi pro. Obliczenia przy wgrywaniu idą w istniejącym zadaniu na torze `ProDemo`.

**Testy (napisz, nie uruchamiaj):** `TeamStatCalculator` (zmiana stron po połowie, bot, brak plantu, stary parser), `SiteEntry`, `ProVerdict` (tabela z rozdziału 2), `TeamBenchmarkAggregator` (granice 4/5, 9/10 demek i 2/3 serii), wybór poziomu, trening (nasze mecze nie zmieniają wag ani podziału; duplikat wypada; `Warning` nie blokuje; stara wersja nie daje się włączyć). Popraw istniejące testy z katalogów `RoundModel`, `ProBenchmarks`, `MatchAnalysis`.

**Gotowe, gdy:**

- [ ] `dotnet build HarnasHub.slnx` i `npm run build` przechodzą bez nowych ostrzeżeń.
- [ ] Do `RoundModelTraining.Run` nasze mecze trafiają tylko parametrem do sprawdzenia; test pokazuje te same wagi z nimi i bez nich.
- [ ] `grep` po `PoorTradeRate`, `GoodTradeRate`, `PoorClutchRate`, `GoodClutchRate`, `PoorEntryRate` nic nie znajduje, a w regułach nie ma procentowych progów poza `ProVerdict`.
- [ ] Bez demek pro żaden wniosek nie ma tonu dobrze/źle, a `proStatus.status` = `None`.
- [ ] Wszystkie pięć miejsc wołających reguły dostaje te same wartości pro.
- [ ] Dodanie i usunięcie demki przelicza obie tabele w jednej transakcji.
- [ ] Migracja tylko dodaje. Żaden wiersz nie jest usuwany poza podmianą wyliczonych wartości.
- [x] Jeśli lokalnie są demki pro: sprawdzone `entry-time` i `AssistedFlash`, wynik dopisany tutaj. Jeśli nie ma: napisane wprost, że niesprawdzone.
  **Wynik (A2, 2026-12-31): na demkach pro niesprawdzone, lokalnie ich nie ma.** Sprawdzone na 9 lokalnych demkach z matchmakingu (7 Mirage, 1 Anubis, 1 Nuke):
  - `entry-time`: wyznaczony w 113 z 132 rund z plantem; wejście zwykle 7–10 s przed plantem (mediana na demkę), skrajnie do 93 s.
  - `AssistedFlash`: zdarzenia są zapisane (0–6 zabójstw na demkę). Dla demek HLTV dalej **[niepewne]**, miary go nie używają.
  - Uwaga: flashe, HE i molotovy przy wejściu oraz `nade-damage` na T mają tu medianę 0 (średnio 0,26 flasha, 0,29 HE, 0,50 ognia na wejście), więc porównanie median mówi mało. Sprawdzić na demkach pro; jeśli tam też wyjdzie 0, liczyć średnią.

A2 jest duże. Zrób w dwóch commitach: najpierw rozdział 1, potem 2 i 3. Gdy drugiego nie da się skończyć, pierwszy działa sam.

### A3 — ekrany

Zaczyna dopiero, gdy A2 jest na `develop`. Backend zmienia tylko o usunięcie starego porównania i o `GET /api/pro-status?map=` (dla każdego z drużyny): wnioski meczu nie niosą `proStatus`, a gracz nie ma dostępu do podsumowania, więc bez tego nie dowiedziałby się, że brakuje demek pro.

| Plik (`frontend/src/features/`) | Zmiana |
|---|---|
| `match-analysis/components/ProInsightCard.tsx` (nowy) | „U nas / U pro / Zrób”, plakietka, przyciski rund |
| `match-analysis/components/ProStatusNote.tsx` (nowy) | teksty braków z rozdziału 5 |
| `match-analysis/components/{MatchSummaryPanel,SummaryInsightCard,MatchInsightsPanel,PracticeList}.tsx` | nowe karty; sekcje: źle, dobrze, inaczej niż pro (zwinięte), za mało rund (zwinięte) |
| `match-analysis/components/MapStatsTab.tsx` | te same karty z `comparisons` |
| `match-analysis/components/ProComparisonList.tsx` | **usuń**, razem z typem `ProComparison` i polem `proComparisons` w API. `ProComparisonBuilder` usuń tylko, jeśli nic innego go nie używa |
| `match-analysis/labels.ts` | nazwy stron i statusów |
| `match-analysis/components/KeyMomentsReviewForm.tsx` | ostrzeżenie według wyniku sprawdzenia na naszych meczach |
| `proDemos/components/ProCoverage.tsx` (nowy), `ProDemosTab.tsx` | wiersze map z rozdziału 5 nad listą demek |
| `roundModel/components/{ModelTab,ReadinessCard,TrainingPanel,DemoCounts,VersionList}.tsx` | „Uczy się tylko na demkach pro. Na naszych meczach jest sprawdzany.”; stan `Warning` żółty; plakietka starych wersji |

Wygląd: na telefonie „U nas” i „U pro” jedno pod drugim, na komputerze obok siebie. Kolor nigdy nie jest jedynym znakiem oceny, zawsze jest też słowo („Gorzej niż pro”, „Lepiej niż pro”). Użyj istniejących komponentów.

**Gotowe, gdy:**

- [ ] `npm run build` i `npm run lint` przechodzą.
- [ ] Każdy wniosek z oceną pokazuje X z próbą, Y i skalę („12 demek z Mirage” albo „wszystkie mapy”), a „Worse” ma też Z.
- [ ] Każda sytuacja z tabeli braków w rozdziale 5 ma swój tekst. Nie ma pustych kart.
- [ ] Link „Wgraj demki pro” widzi tylko manager.
- [ ] W tekstach nie ma słów: mediana, percentyl, benchmark, próba.
- [ ] Stara odpowiedź API bez nowych pól nie psuje strony.
- [ ] Nigdzie nie jest napisane, że model uczy się na naszych meczach.
- [ ] Testy poprawione i napisane: `MatchSummaryPanel`, `MatchInsightsPanel`, `ModelTab`, `ReadinessCard`, `KeyMomentsPanel`, `ProDemosTab`, `ProInsightCard`, `ProCoverage`.

### Poza zakresem

Automatyczne pobieranie demek, kalibracja stref na Dust2 i Inferno, zmiana metryk graczy 1–20, usuwanie starych ocen i wersji modelu.
