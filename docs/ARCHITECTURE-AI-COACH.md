# AI trener — projekt

> Status: projekt zaakceptowany 2026-12-22. Zaimplementowane jest liczenie 20 metryk (czyste funkcje w `Features/MatchAnalysis/Shared/Metrics/`), potrzebne im dane parsera (wersja 5), zapis wyników per mecz i gracz (tabela `PlayerMatchMetrics`), trendy graczy i podsumowanie meczu z reguł. Nie ma jeszcze: roli przy meczu, sprawdzenia promienia wsparcia, raportu z wnioskami per gracz. Oceny trenera są zbierane na razie przy wnioskach drużynowych z meczu (sekcja 6) i ustawiają kolejność wniosków w podsumowaniu meczu (sekcja „Podsumowanie meczu z reguł”).
> Oznaczenie **[niepewne]** = nie da się tego potwierdzić w repo ani w dokumentacji. **[szacunek]** = wartość startowa do kalibracji.

## 1. Cel i decyzja

Po meczu z przeanalizowaną demką każdy nasz zawodnik dostaje:

- **Do poprawy** — najwyżej 3 wnioski,
- **Do zachowania** — najwyżej 3 wnioski,
- **Trend** — zmiana względem wcześniejszych meczów.

**Decyzja (2026-12-25): żadnego zewnętrznego AI**, płatnego ani darmowego. Metryki i wnioski liczy nasz kod, na regułach. System „uczy się” przez oceny trenera, które korygują progi i wagi. Kierunek to własny model trenowany tylko na demkach pro, a na naszych meczach sprawdzany; logika, panel admina i „Kluczowe momenty” są gotowe (sekcje „Model szansy na rundę” i „Kluczowe momenty”), ale modelu na prawdziwych danych jeszcze nie ma.

## 2. Inwentaryzacja danych

### Co już zbieramy

Mecze parsujemy zestawem `DemoParseOptions.MatchAnalysis` ([IDemoParser.cs](../backend/src/HarnasHub.Application/Abstractions/IDemoParser.cs)). Wynik trafia jako gzip JSON do storage, a w bazie jest wiersz `MatchDemoAnalysis`.

| Dane | Zawartość |
|---|---|
| Rundy | składy stron, zwycięzca, powód końca, podłożenie i rozbrojenie bomby |
| Zabójstwa | czas, broń, zabójca, ofiara, asysta, pozycje, headshot, przez smoke, przez ścianę, otwarcie |
| Ekonomia | wartość ekwipunku, pieniądze, wydatki, pancerz, hełm, defuser, główna broń |
| Granaty | typ, rzucający, miejsce rzutu i lądowania, czas detonacji; od wersji parsera 7 ustawienie rzutu (pozycja stóp, pitch, yaw, prędkość, ziemia, kucnięcie) |
| Trafienia HE i ogniem | runda, sekunda, rzucający, ofiara, obrażenia do pozostałego HP, rodzaj, czy swój; bez botów i samookaleczeń (od wersji 7) |
| Oślepienia | kto, kogo, jak długo, czy swojego |
| **Pozycje** | **tak, także w naszych meczach**: próbka co sekundę dla żywych graczy, z HP i aktywną bronią (od wersji parsera 4) |
| Statystyki meczu | K/D/A, ADR, HS%, KAST, rating, obrażenia granatami, multikille, miejsca śmierci |

Gotowe analizatory do użycia: trade'y, clutche, otwarcia, flashe, zgodność z biblioteką granatów oraz agregacja wielu meczów w `AdvancedStatsAggregator`.

### Czego brakuje

| Brak | Skutek |
|---|---|
| Obrażenia per runda i strona | jest tylko suma z meczu, więc nie policzymy ADR osobno dla T i CT |
| Granaty w ekwipunku | nie wiemy, z czym gracz zginął |
| Strzały | brak celności |
| Kierunek patrzenia, celownik, czas reakcji | brak oceny aima; użyteczność tych danych z demki **[niepewne]** |
| Ruch dokładniejszy niż co 1 s | brak oceny peeków i zatrzymania przed strzałem |

### Problemy do rozwiązania

1. **Plik `.dem` jest usuwany po analizie.** Nowe dane z parsera obejmą tylko nowe mecze albo demki wgrane ponownie. Dotyczy to też pozycji w meczach sprzed wersji 4.
2. **KAST był zaniżony (naprawione w wersji 6 parsera).** Zasady liczenia K/D/A, entry i KAST są w jednym miejscu, [DemoCombatTotals.cs](../backend/src/HarnasHub.Application/Common/Demos/DemoCombatTotals.cs). Mecze zapisane wcześniej przelicza się na żądanie (patrz [ARCHITECTURE.md](ARCHITECTURE.md), „Przeliczanie statystyk”).
3. **Strefy działają na 5 mapach** (Mirage, Ancient, Anubis, Cache, Nuke). Dust2 i Inferno czekają na sprawdzenie kalibracji na prawdziwej demce.
4. **Strefy nie uwzględniają wysokości**, więc na Nuke poziomy mogą się mylić.
5. **Rola nie ma historii.** `User.TeamRole` trzyma tylko stan bieżący, a role dodatkowe nie wskazują mapy ani strony.

## 3. Metryki

✅ = dane już są, 🔧 = trzeba rozszerzyć parser. Każdą metrykę liczymy osobno dla T i CT. Minimum dotyczy **każdej grupy osobno**: jeśli pokazujemy wynik „CT na Mirage jako Support”, to ta grupa musi sama osiągnąć próg. Wszystkie minima, promienie i okna czasowe to **[szacunek]**, poza oknem trade'u 5 s i progiem oślepienia 0,5 s, które są już w kodzie.

| # | Metryka | Definicja | Dane | Minimum |
|---|---|---|---|---|
| 1 | Skuteczność otwarć | wygrane / wszystkie pierwsze pojedynki gracza | zabójstwa ✅ | 30 pojedynków |
| 2 | Udział w otwarciach | rundy z pierwszym pojedynkiem gracza / rundy | zabójstwa, rundy ✅ | 100 rund |
| 3 | Pomszczone śmierci | śmierci pomszczone w 5 s / śmierci z ręki rywala | zabójstwa ✅ | 40 śmierci |
| 4 | Wykorzystane okazje do pomszczenia | pomszczenia / śmierci kolegi, przy których gracz był w promieniu wsparcia | zabójstwa, pozycje ✅ | 30 okazji |
| 5 | Śmierć w izolacji | śmierci bez żywego kolegi w promieniu wsparcia / śmierci | zabójstwa, pozycje ✅ | 40 śmierci |
| 6 | KAST | rundy z zabójstwem, asystą, przeżyciem lub pomszczeniem / rundy | zabójstwa, rundy ✅ | 100 rund |
| 7 | Wczesna śmierć | śmierci w pierwszych 30 s / rundy | zabójstwa, rundy ✅ | 100 rund |
| 8 | Śmierć po zdobyciu przewagi | śmierci w 10 s po uzyskaniu przewagi liczebnej / takie sytuacje, w których gracz żył | zabójstwa, rundy ✅ | 30 sytuacji |
| 9 | Clutche | wygrane / próby, osobno dla 1v1, 1v2 i 1v3+ | zabójstwa, rundy ✅ | 20 prób |
| 10 | Gra po plancie (T) | wygrane rundy, w których gracz żył w chwili podłożenia / takie rundy | bomba, zabójstwa ✅ | 25 rund |
| 11 | Retake (CT) | wygrane rundy, w których gracz żył w chwili podłożenia przez rywala / takie rundy | bomba, zabójstwa ✅ | 25 rund |
| 12 | Powtarzalne miejsce śmierci | udział najczęstszej strefy w śmierciach | zabójstwa, strefy ✅ (5 map) | 30 śmierci na mapie i stronie |
| 13 | Oślepieni rywale na flash | oślepienia rywali ≥ 0,5 s / rzucone flashe | oślepienia, granaty ✅ | 40 flashy |
| 14 | Flash zamieniony na zabójstwo | flashe, po których oślepiony rywal ginie w 3 s z ręki naszej drużyny / flashe | oślepienia, zabójstwa ✅ | 40 flashy |
| 15 | Oślepianie swoich | oślepieni koledzy ≥ 0,5 s / rzucone flashe | oślepienia, granaty ✅ | 40 flashy |
| 16 | Zgodność z biblioteką granatów | rzuty zgodne z biblioteką drużyny / rzuty | granaty, biblioteka ✅ | 30 rzutów na mapie |
| 17 | Bilans na pełnym zakupie | (zabójstwa − śmierci) / rundy z pełnym zakupem drużyny | ekonomia, zabójstwa ✅ | 60 rund |
| 18 | Bilans z AWP | (zabójstwa − śmierci) / rundy z AWP jako główną bronią | ekonomia, zabójstwa ✅ | 40 rund |
| 19 | ADR per strona | obrażenia zadane rywalom / rundy | obrażenia 🔧 | 100 rund |
| 20 | Niewykorzystane granaty | średnia wartość granatów w ekwipunku w chwili śmierci | ekwipunek 🔧 | 40 śmierci |

Uwagi do definicji:

- **Promień wsparcia** (metryki 4 i 5) liczymy w jednostkach świata gry, więc działa też bez kalibracji radaru. Wartość ustalamy w etapie 1 na podstawie prawdziwych sytuacji. Trzeba uwzględnić wysokość, a ścian nie widzimy.
- **Oślepienia (metryka 14)** nie mają ID granatu. Trzeba je połączyć z rzutem po graczu, rundzie i czasie detonacji.
- **Metryki 10 i 11** opisują udział gracza w wyniku drużyny, nie jego samodzielną skuteczność.

### Podział na rolę

Rola zmienia wagę metryki, nie jej definicję. Wagi startowe **[szacunek]**:

| Rola | Najważniejsze metryki |
|---|---|
| Entry fragger | 1, 2, 3, 7 |
| Support | 4, 13, 14, 15, 16, 20 |
| AWPer | 1, 7, 18 |
| Lurker | 7, 9, 10; metryka 5 z niską wagą, bo gra osobno jest częścią roli |
| Rifler | 3, 4, 6, 17, 19 |
| IGL | 6, 8, 16; wyniku prowadzenia gry nie mierzymy |
| Bambik lub brak roli | wagi równe |

Rolę zapisujemy przy meczu. Domyślnie bierzemy ją z profilu, a trener może ją poprawić, także osobno dla T i CT.

## 4. Od metryki do wniosku

1. **Punkt odniesienia:** wcześniejsze mecze tego samego gracza. Gdy jest ich za mało, średnia drużyny na tej samej stronie. Zewnętrzne wartości odniesienia można policzyć lokalnie z własnego zbioru demek (sekcja „Wartości odniesienia z demek” niżej); te same wartości z demek wgranych w panelu admina podsumowanie meczu pokazuje obok naszych (sekcja niżej). Punktem odniesienia raportu gracza pozostają jego wcześniejsze mecze.
2. **Mała próba:** wynik przyciągamy do punktu odniesienia: `(trafienia + k × odniesienie) / (próby + k)`, na start `k = 20` **[szacunek]**.
3. **Punktacja:** `wielkość odchylenia × pewność próby × waga roli`. Kierunek zależy od metryki, np. niższe oślepianie swoich jest lepsze.
4. **Wybór:** najwyżej 3 najsłabsze i 3 najmocniejsze. Z podobnych metryk, np. 3 i 5, zostaje jedna.
5. **Tekst:** szablon po polsku z liczbami, próbą, numerami rund i jednym ćwiczeniem.

Jeden mecz nie wystarcza do oceny nawyku. Przy 30 próbach niepewność wyniku procentowego to ok. ±18 p.p., przy 100 ok. ±10 p.p. (przedział 95%, najgorszy przypadek). Dlatego raport rozdziela:

- **W tym meczu** — fakty z numerami rund, bez słów „zawsze” czy „nawyk”,
- **Nawyk** — wniosek dopiero po osiągnięciu minimum,
- **Za mało danych** — widoczna informacja, ile prób brakuje.

Przykład (liczby zmyślone):

> **Do poprawy: śmierci bez wsparcia na CT.** W ostatnich 10 meczach 24 z 41 śmierci nastąpiło bez kolegi w pobliżu. W tym meczu: rundy 4, 9 i 17. Ćwiczcie ustawienie w parach.

### Trend

- Porównujemy ostatnie 10 meczów z poprzednimi 10, w tej samej grupie (strona, a przy wystarczającej próbie także mapa lub rola).
- Oba okna muszą osiągnąć minimum metryki.
- „Lepiej” lub „gorzej” piszemy tylko wtedy, gdy przedział 95% różnicy nie obejmuje zera. W innym wypadku: „bez wyraźnej zmiany”.
- Przy 20 metrykach część zmian będzie przypadkowa, więc trend oznaczamy jako potwierdzony dopiero, gdy utrzyma się w kolejnym raporcie.

### Wartości odniesienia z demek

Liczą je dwie drogi z tym samym kodem agregacji (`Features/ProBenchmarks/Shared/`): zakładka „Demki pro” w panelu admina (niżej) i lokalne narzędzie `backend/tools/HarnasHub.Benchmarks`, które liczy metryki obu drużyn z folderu demek tym samym parserem i kalkulatorem co dla naszych meczów. Narzędzie nie łączy się z siecią ani z bazą.

```powershell
dotnet run --project backend/tools/HarnasHub.Benchmarks -c Release -- <folder demek> <folder wyników> --min-players 5
```

- **Wejście:** pliki `.dem`, także w podfolderach. Spakowane (`.zst`, `.gz`, `.zip`, `.rar`) są tylko raportowane. Oba foldery muszą leżeć poza repozytorium git.
- **Agregacja:** jedna obserwacja to jeden gracz. Jego liczniki z demek tej samej mapy sumujemy per strona i metryka. Osobne grupy „wszystkie mapy” sumują gracza ze wszystkich map (bez metryk 12 i 16, których wariantem jest mapa). Boty nie są liczone. Wynik to mediana i kwartyle 25/75 po graczach, liczba graczy i próbek.
- **Dwa poziomy próby** (tylko wartości pro; minima naszych graczy z sekcji 3 bez zmian): **pełna** — co najmniej `--min-players` (domyślnie 5 **[szacunek]**) graczy osiąga minimum metryki z sekcji 3 i tylko oni się liczą; **mała** (gdy pełnej brak) — co najmniej tylu graczy ma po 5 prób i razem co najmniej 40 (`ProSampleRules`, **[szacunek]**), a wiersz ma `smallSample`. Wyjątek: metryka 12 (powtarzana strefa śmierci) nie ma małej próby, bo licznik to maksimum po strefach i przy kilku śmierciach udział jest zawsze zawyżony; bez pełnej próby nie ma mediany, a `minimumSample` to jej pełny próg. Inaczej grupa ma status `brak danych`. `playersSeen` liczy tylko graczy z zebranymi danymi (0 = demki nie mają danych dla metryki), `minimumSample` to próg faktycznie użyty. Przy małej próbie zakres 25–75 zawiera dużo przypadku.
- **Flashe:** sprawdzone demki HLTV nie zawierają zdarzenia `player_blind`, więc metryki 13–15 zostają puste.
- **Wyniki:** `benchmarks.json` (bez nicków i SteamID; `map: null` = wszystkie mapy), `report.json` (użyte i pominięte pliki z powodem).
- **Pośrednie:** `timelines/<sha256>.v<wersja parsera>.json.gz` — cała oś czasu z pozycjami graczy co sekundę. Kolejne uruchomienie jej używa zamiast parsować ponownie. Pozycje są tylko zbierane, nie mają jeszcze agregatu. Ten folder zawiera nicki i SteamID graczy z demek.
- **Ograniczenia:** metryka 16 (biblioteka granatów) nie ma biblioteki dla obcych drużyn, więc zawsze ma `brak danych`. Próg jest per gracz, mapa i strona, więc np. pełna próba KAST (100 rund) wymaga zwykle kilku demek tego samego gracza na jednej mapie.

## 5. Porównanie podejść

| | Same reguły (dziś) | Własny model (planowany) |
|---|---|---|
| Jakość | powtarzalne liczby, sztywny język | nieznana; przy małej próbie ryzyko przeuczenia |
| Potrzebne dane | obecne | nasze mecze i demki pro |
| Praca | średnia | duża |
| Dane na zewnątrz | brak | brak, bo liczymy u siebie |

## 6. Jak system się uczy

**Oceny trenera.** Przy każdym wniosku: trafny / nietrafny / nieistotny, ważność 1–3 i opcjonalny powód. Zapisujemy też wersję reguł i wartości, na których wniosek powstał.

**Stan wdrożenia.** Raportów per gracz jeszcze nie ma, więc Coach i Manager oceniają wnioski drużynowe z `MatchInsightRules` (zakładki „Przegląd” i „Raport” meczu) i dopisują własne („Przegląd”). Tabela `MatchInsightRatings` trzyma jedną ocenę na wniosek i oceniającego, z wersją reguł (`MatchInsightRules.Version` — podnosimy przy każdej zmianie progu lub tekstu) i migawką wniosku. Usunięcie meczu albo konta oceniającego kasuje oceny.

**Eksport** (`GET /api/insight-ratings/export`) zawiera mecze od najstarszego (`match-001`…), dane rund czytane przez reguły, oceny i dopisane wnioski (`formatVersion` 3). Stare oceny wniosków `ai-…` zostają w bazie i w eksporcie mają kod `ai-finding`, bo ich kod zależy od SteamID. Bez nicków, SteamID, nazwy rywala, dat i ID. Nicki w komentarzach są maskowane automatycznie, ale tylko znane aplikacji — przed udostępnieniem plik trzeba przejrzeć.

**Korekta.** Progi i teksty reguł zmieniamy po zebraniu ocen ręcznie, jako nową wersję reguł, i porównujemy ją z poprzednią na zestawie testowym. Sama kolejność wniosków w podsumowaniu meczu dostosowuje się automatycznie:

```
A = liczba ocen „trafny” dla kodu wniosku
B = liczba ocen „nietrafny” i „nieistotny” dla tego kodu
waga = 1 + (A − B) / (A + B + 10)      zawsze w przedziale (0, 2); bez ocen 1
siła = r / (r + 3)                     r = liczba rund potwierdzających wniosek
wynik = siła × waga                    zaokrąglony do 6 miejsc
```

Lista jest ułożona według wyniku malejąco, potem liczby prób malejąco, potem kodu. Stałe 10 i 3 to **[szacunek]** (`InsightWeightRules`).

| Wniosek | r | Oceny | Waga | Wynik |
|---|---|---|---|---|
| `post-plant` | 5 | 2 trafne, 6 negatywnych | 0,778 | 0,486 |
| `buy-force` | 4 | brak | 1,000 | 0,571 |
| `pistols` | 2 | 8 trafnych, 2 negatywne | 1,300 | 0,520 |

Bez ocen kolejność to `post-plant`, `buy-force`, `pistols`; z ocenami `buy-force`, `pistols`, `post-plant`. Pojedyncza ocena przestawia tylko wnioski o prawie równej sile.

**Które oceny się liczą:** z całej bazy (jeden zespół), od wszystkich oceniających i ze wszystkich wersji reguł, bo kluczem jest kod wniosku. Zmiana **znaczenia** reguły wymaga więc nowego kodu. Pomijamy oceny z oglądanego meczu (lista nie przeskakuje pod ręką, a mecz nie wpływa sam na siebie), stare wnioski `ai-…` i własne uwagi. Wagi liczymy przy odczycie, więc podsumowanie starego meczu może z czasem zmienić kolejność. Ważność 1–3 nie wpływa na wagę.

**Zestaw testowy.** Na start 20 ocenionych meczów (ok. 100 raportów graczy). 30% najnowszych odkładamy i nie używamy do strojenia. Podział idzie całymi meczami, żeby ten sam mecz nie trafił do obu części.

**Kryteria jakości:**

| Kryterium | Cel |
|---|---|
| Liczby zgodne z danymi demki | 100% |
| Wnioski o nawyku poniżej minimum próby | 0 |
| Wnioski ocenione jako trafne | ≥ 80% **[szacunek]** |
| Zgodność z trzema priorytetami trenera | ≥ 70% **[szacunek]** |

Priorytety trener zapisuje **przed** obejrzeniem raportu, żeby raport ich nie podpowiadał.

**Kiedy własny ML ma sens [szacunek]:**

- **Kolejność wniosków:** od ok. 500 ocen z co najmniej 50 meczów, w tym po co najmniej 100 pozytywnych i negatywnych. Model musi pobić reguły o co najmniej 5 p.p. trafności na nowszych meczach. Przy tak małej próbie wynik podajemy z przedziałem niepewności.
- **Ocena samej gry:** raczej tysiące meczów, także spoza drużyny. Poza zakresem projektu.

## 7. RODO i prywatność

- **Nic nie wysyłamy do zewnętrznego AI.** Wszystko liczy nasz serwer; dane leżą u dostawców hostingu i storage, opisanych w [DEPLOYMENT.md](DEPLOYMENT.md).
- **Dostęp:** gracz widzi swój raport, trener i Manager widzą wszystkie. Raportów nie wysyłamy na kanał Discorda.
- **Zakres:** metryki i trendy liczymy tylko dla naszych zawodników.
- **Informacja i wyłączenie:** gracz wie, co liczymy i po co, i może wyłączyć swój raport.
- **Usuwanie:** usunięcie meczu lub konta kasuje powiązane metryki, raporty i oceny. Okres przechowywania ustalamy przed etapem 1.
- **Raport to pomoc dla trenera**, nie automatyczna decyzja o składzie.
- **Niepełnoletni:** wiek graczy nie jest znany. Sprawdzamy to przed startem, bo wpływa na zgody.
- **[niepewne]** Podstawa prawna i to, czy drużynę obejmuje wyjątek dla użytku osobistego, wymagają oceny prawnika.

## Podsumowanie meczu z reguł

`GET /api/results/{id}/insights/summary` (Coach/Manager), bez udziału modelu. `MatchSummaryBuilder` bierze wszystkie wnioski `MatchInsightRules.BuildAll` (bez limitu 6 z „Przeglądu” i Discorda) i zwraca:

- zdanie ogólne (wygrane rundy, osobno na T i CT),
- „Do przećwiczenia” — najwyżej 3 ćwiczenia z `InsightPracticeCatalog`, po jednym na temat, od najwyżej ocenionego problemu (przegrane eco i semi-eco nie mają ćwiczenia),
- „Co poszło źle” i „Co poszło dobrze” — po najwyżej 5 wniosków, z numerami rund i liczbą ocen z innych meczów (ranking: sekcja 6). Przy równej ocenie miary zachowania (pomszczanie, śmierci w samotności, granaty w kieszeni) stoją przed wygranymi rundami,
- `comparisons` (każda miara obok pro, także bez werdyktu) i `proStatus` (z czym porównujemy).

Wnioski neutralne zostają tylko w „Przeglądzie”. Status `TeamUnknown`, gdy nie rozpoznano naszej drużyny. UI: `MatchSummaryPanel` w zakładce „Raport”, nad trendami graczy.

### Miary drużynowe i porównanie z pro

Pełny opis: [PRO-ANALYSIS.md](PRO-ANALYSIS.md). Od wersji 4 reguł „dobrze” i „źle” wynikają wyłącznie z porównania z demkami pro; bez nich zostają same fakty.

- **Miary** (`TeamMeasures`, liczy je `TeamStatCalculator`): te same dla nas i dla pro. Jedna obserwacja pro to jedna drużyna na jednej stronie w jednej demce. Kod wniosku to kod miary i strona (np. `full-buy-t`).
- **Zapis:** `TrainingDemos.TeamStatsJson` (tylko „drużyna 1 i 2”, bez graczy), wartości w `ProTeamBenchmarks`, przeliczane w jednej transakcji z dodaniem i usunięciem demki. Starsze demki uzupełnia przy starcie `TeamStatsBackfillService`.
- **Poziomy wartości pro:** mapa (pełna, od 10 demek), wszystkie mapy (pełna), wszystkie mapy (mała, od 5), mapa (mała); zawsze co najmniej 3 serie i 30 przypadków. Ustawienie CT ma tylko wartości per mapa.
- **Ocena** (`ProVerdictRules`): lepiej lub gorzej, gdy różnica jest mało prawdopodobna przypadkiem (mecz `|z| ≥ 1,645` i 10 pkt, mapa 1,96 i 5 pkt). Miary neutralne (czasy, granaty, ustawienia) mogą być najwyżej „inaczej”.
- **W meczu** miary rzadkie (pistolówki, force, eco, clutche) są pokazywane jako fakty z obu stron razem, bez oceny.
- **Braki:** `GET /api/admin/pro-demos/coverage` — demki i serie na mapę oraz ile ich brakuje (cel 15).

## Trendy graczy

- **Endpoint:** `GET /api/results/{id}/insights/trends` (Coach/Manager), liczony z `PlayerMatchMetrics`: ostatnie 10 meczów gracza (z tym włącznie) wobec 10 wcześniejszych, po sumie stron i wariantów osobno, tylko metryki będące udziałem i mające minimum próby w obu oknach. „Lepiej/gorzej” gdy przedział 95% różnicy nie obejmuje zera. Udział w otwarciach i metryki „na rundę / na flash” nie mają trendu.
- **Nazwy graczy:** z osi czasu meczu; gdy nie da się jej wczytać, ze składu albo FACEIT.
- **UI:** sekcja „Trendy graczy” (`PlayerTrendsPanel`) w zakładce „Raport” meczu, pod podsumowaniem. Bez zapisanych metryk sekcji nie ma.

## Model szansy na rundę

**Stan:** gotowe są logika (`Features/RoundModel/`), dwie tabele, endpointy `/api/admin/model` i zakładka „Model” w panelu admina; demki wgrywa się w zakładce „Demki pro” (niżej). Włączony model zasila sekcję „Kluczowe momenty” na stronie meczu (niżej), ale jakości na prawdziwych danych nie znamy, bo nie wgrano jeszcze demek pro. Na osiach czasu naszych meczów z lokalnej bazy (3 pliki, 2 różne mecze, 2026-12-25) użytecznych było 59 z 62 rund.

**Co liczy:** szansę, że strona T wygra rundę z danej sytuacji. Etykietą jest wynik rundy z demki. Model nie mówi, które zagranie było błędem.

**Próbki** (`RoundStateExtractor`): początek rundy, każda śmierć i podłożenie bomby. Zdarzeń po końcu rundy nie czytamy, a HP bierzemy z ostatniej wcześniejszej próbki pozycji. Wyjątek: sprzęt pochodzi z końca zakupów, czyli do ok. 20 s rundy. Pomijamy rundy bez zwycięzcy, poddane, nie 5v5 po `RoundParticipants.Filter`, bez ekonomii wszystkich dziesięciu graczy i bez próbek pozycji (starsze osie czasu trzeba wgrać ponownie).

**Cechy** (`RoundFeatures`, wersja 1): żywi T i CT, sprzęt żywych, hełmy, zestawy do rozbrajania, HP, czas rundy, bomba i czas od podłożenia, mapa i kilka iloczynów. Bez nicków, SteamID, drużyny, daty, wyniku meczu, identyfikatorów i numeru rundy. Model z inną wersją cech jest odrzucany. Mapa dostaje własną wagę od 5 meczów w części treningowej.

**Rozstrzygnięte sytuacje** (brak żywych CT albo brak żywych T bez bomby) liczą reguły, nie model.

**Trening** (`RoundModelTraining`): regresja logistyczna z karą L2, metodą Newtona, bez losowości. Każda runda waży 1. Uczy się i jest testowany **tylko na demkach pro**. Nasze mecze nie wpływają na podział, karę, wagi ani tabelę; mecz, który jest i u nas, i w demkach pro, wypada z danych pro. Karę wybiera 5-krotna walidacja całymi seriami, tylko na treningu. Na sztucznym zbiorze 140 meczów po 24 rundy całość trwa ok. 1 s (lokalny komputer, bez czytania demek).

**Podział** (`DataSplit`): do testu trafiają najnowsze z nowych serii, aż test ma ok. 30% wszystkich meczów (liczonych razem z dawnymi, więc dokładanie po jednej serii też go powiększa). Seria nigdy nie jest w obu częściach, a mecz, który raz trafił do testu, zostaje w nim także po usunięciu i ponownym wgraniu (o ile ma ten sam klucz meczu).

**Warunek włączenia** (`ModelEvaluator`); każdy punkt ma wynik i powód po polsku:

| Kryterium | Próg |
|---|---|
| Dane pro | ≥ 100 meczów i ≥ 2000 rund |
| Mecze w teście | ≥ 30 |
| Lepszy od tabeli częstości | przedział 95% różnicy log loss poniżej zera, losowanie całymi seriami (≥ 5 serii) |
| Lepszy od stałej szansy | jak wyżej; bez tego model bez żadnej wiedzy potrafi pokonać tabelę samą ostrożnością |
| Kalibracja | średni błąd ≤ 5 p.p. **[szacunek]** |
| Nasze mecze | od 10 (wszystkie czytelne): gorszy wynik niż tabela to tylko ostrzeżenie (`Warning`), nie blokuje |
| Włączona wersja | nie gorszy od niej na tym samym teście; nie dotyczy, gdy włączona uczyła się na naszych meczach |

Wersji, która uczyła się także na naszych meczach (`OwnMatchCount > 0`), nie da się włączyć; włączona działa dalej, aż włączysz nową.

### Panel admina (tylko Manager)

| Endpoint pod `/api/admin/model` | Działanie |
|---|---|
| `GET /demos` | liczniki demek na mapę i czy danych starcza na trening |
| `GET /readiness` | etap na drodze od demek do kluczowych momentów, braki, niespełnione warunki z poradą i następny krok |
| `POST /train`, `POST /train/cancel` | trening jako zadanie, jeden naraz; anulowanie |
| `GET /versions` | wersje z wynikami i identyfikatorem trwającego treningu |
| `POST /versions/{id}/activate`, `POST /versions/deactivate` | włączenie (tylko wersja, która przeszła i ma dzisiejsze cechy) i wyłączenie |

Demkami zarządza się pod `/api/admin/pro-demos`:

| Endpoint | Działanie |
|---|---|
| `GET /` | demki z bazy oraz zadania w kolejce, w toku, nieudane, duplikaty i dodane z ostrzeżeniem (ucięta demka) z ostatnich 7 dni |
| `POST /` | analiza wgranego pliku (`objectKey`, data meczu, źródło, `fileName`) jako zadanie |
| `PUT /{id}`, `DELETE /{id}` | poprawka daty i źródła; usunięcie wpisu i pliku z przeliczeniem wartości (wersje modelu zostają) |
| `DELETE /failed/{jobId}` | usunięcie zakończonego wpisu z listy (tylko analizy demek pro) |
| `GET /benchmarks` | wartości i liczba demek |
| `GET /coverage` | demki i serie na mapę, braki, demki czekające na przeliczenie |

- **Wartości odniesienia:** przed anonimizacją liczone są metryki dziesięciu graczy; w bazie zostaje tylko skrót gracza (HMAC-SHA256 z tajnym kluczem), bez nicków i SteamID. Demka na mapie spoza puli zasila sam model. Klucz powstaje tylko, gdy w magazynie go na pewno nie ma i żadna demka nie ma jeszcze metryk; inaczej analiza kończy się błędem. Demki wgrane przed tą funkcją nie mają metryk — usuń je i wgraj ponownie.
- **Porównanie w podsumowaniu meczu** (`ProComparisonBuilder`): tylko udziały procentowe (`MetricTrend.IsComparable`, bez 12 i 16), nasi gracze zsumowani per strona, wartość pro kolejno: mapa meczu (pełna próba), wszystkie mapy (pełna), wszystkie mapy (mała), mapa meczu (mała); „wszystkie mapy” i „mała próba” są podpisane. Wiersz wymaga wartości pro (co najmniej z małej próby) i naszej próby ≥ min(minimum metryki, 40) — 40 to **[szacunek]**. Bez ocen „dobrze/źle”: jeden mecz to za mało.
- **Demka:** wgrywana jak inne (presign `/api/results/analyze-demo/presign`), parsowana z pozycjami (`DemoParseOptions.MatchAnalysis`). Nicki i SteamID są zamieniane na numery przed zapisem pod `training/demos/`, a `.dem` kasowany zawsze. Zostaje nazwa pliku (`FileName`), pokazywana na liście w panelu; demki wgrane wcześniej jej nie mają.
- **Duplikaty:** `ContentHash` (SHA-256 pliku) i `GameSignature` (mapa, zwycięzcy rund, sekundy i bronie zabójstw; bez SteamID), oba unikalne w bazie. `SeriesKey` to skrót dziesięciu SteamID. Nasze mecze i demki pro liczą te klucze tą samą funkcją (`RoundModelKeys`).
- **Trening** (`TrainRoundModelHandler`, limit 15 min): wymaga 100 meczów i 2000 rund użytecznych (tylko z demek pro; ta sama liczba jest w panelu), czyta osie czasu po kolei z pominięciem `TimelineMemoryCache`, pomija nieczytelne demki pro i podaje ich liczbę (nieczytelny nasz mecz tylko trafia do logu). Podział dziedziczy po **najnowszej** wersji (nie włączonej); uszkodzony przerywa trening. Wersja jest zapisywana także, gdy nie spełnia warunków.
- **Włączona wersja:** najwyżej jedna (filtrowany indeks unikalny). Kod czytający model bierze ją przez `ActiveRoundModel.LoadAsync`; `null` oznacza funkcję wyłączoną.
- **Wgrywanie w przeglądarce:** tylko `.dem` do 600 MB (archiwów nie rozpakowujemy); po 2 pliki naraz, najwyżej 8 niezakończonych; odmowę przez limit serwera kolejka ponawia sama. Kartę trzeba zostawić otwartą.
- **Licencje:** warunki użycia demek admin sprawdza sam; aplikacja niczego nie pobiera.

### Czego brakuje, żeby model działał

Karta „Co dalej” w zakładce „Model” (`GET /api/admin/model/readiness`, `Features/RoundModel/GetModelReadiness`) pokazuje etap: `StorageMissing`, `CollectingData`, `ReadyToTrain`, `Training`, `GateFailed`, `ReadyToActivate`, `Active` albo `ActiveIncompatible`. Kroki: demki → trening → warunki → włączenie → kluczowe momenty (widoczne dla zawodników dopiero po udostępnieniu przez trenera). Osie starsze niż wersja 7 działają dalej, tylko bez trafień i ustawienia rzutu; `.dem` jest kasowany, więc nie da się ich uzupełnić bez ponownego wgrania.

## Kluczowe momenty

Sekcja na stronie meczu: trener i Manager widzą ją w „Raporcie”, drużyna w „Przeglądzie”. Liczy ją włączona wersja modelu z zapisanej osi czasu przy każdym odczycie (`Features/MatchAnalysis/Shared/KeyMoments`), bez nowych tabel.

**Co pokazuje** (`KeyMomentsBuilder`, czysty), zawsze z perspektywy naszej drużyny, także po zmianie stron:
- najwyżej 3 największe spadki szansy i 2 największe wzrosty, najwyżej jeden moment na rundę (spadki mają pierwszeństwo); momentem jest zabójstwo albo podłożenie bomby,
- rundy przegrane, w których mieliśmy co najmniej 75% szans,
- liczbę śmierci bez pomszczenia (`TradeAnalyzer.FindAvenger`, 5 s) i sumę straconej przez nie szansy.

Teksty są z szablonów i mówią o zmianie szansy, nie o winie gracza. Nie zawierają nicków.

| Endpoint | Kto | Działanie |
|---|---|---|
| `GET /api/results/{id}/key-moments` | drużyna | trener/Manager: momenty i stan akceptacji; pozostali: tylko to, co udostępniono |
| `PUT …/key-moments/approval` | Coach/Manager | udostępnia zaznaczone momenty; wymaga odcisku z odczytu |
| `DELETE …/key-moments/approval` | Coach/Manager | cofa |

- **Akceptacja** to plik `matches/{id}/key-moments.json`: kto, kiedy, wybrane momenty i odcisk. Odcisk obejmuje zapisaną demkę, wykluczonych graczy, naszą drużynę, wersję modelu i policzoną treść. Niezgodny: zapis dostaje 409, a zawodnik nie dostaje nic. Nieczytelny plik = brak akceptacji. Usunięcie meczu kasuje plik.
- **Przed akceptacją** zawodnik dostaje zawsze tę samą pustą odpowiedź (`Hidden`), także gdy nie ma modelu, demki, magazynu albo drużyny nie rozpoznano. Rozstrzyga to serwer.
- **Odznaczone momenty** znikają też z podsumowań: ich rundy z listy „do wygrania”, a ich śmierci z sumy.
- **Trener** widzi wyjaśnienie, gdy drużyny nie rozpoznano, oś czasu nie ma pozycji albo żadna runda nie nadaje się do oceny, oraz ostrzeżenie, gdy model sprawdzono na mniej niż 10 naszych meczach (odpowiedź niesie też `ownMatchesWarning`). Bez włączonego modelu, demki lub magazynu sekcji nie ma.
- **Panel admina** pyta o potwierdzenie przed włączeniem, zmianą i wyłączeniem wersji, bo akceptacje dla innej wersji przestają obowiązywać. Ponowne włączenie tej samej wersji je przywraca.
- **Na żywo:** udostępnienie i cofnięcie wysyłają temat `match-analysis:{id}`.

## 8. Etapy i kryteria akceptacji

Migracje bazy wymagają osobnej zgody przed każdym etapem, który ich potrzebuje.

### Etap 0 — Dane

Zakres: poprawka KAST, obrażenia per runda i granaty przy śmierci w parserze (nowa wersja parsera), rola zapisana przy meczu.

- [x] KAST uwzględnia pomszczone śmierci i ma test takiej rundy.
- [x] Wiadomo, co robimy ze starymi wartościami KAST: przeliczamy je z zapisanych osi czasu na żądanie menedżera.
- [ ] Suma obrażeń z rund równa się sumie z meczu.
- [ ] Wyniki zgadzają się z ręcznym sprawdzeniem 3 demek.
- [ ] Starsze osie czasu nadal się wczytują, a brak danych nie jest pokazywany jako zero.
- [ ] Zmiana roli w profilu nie zmienia roli w starych meczach.

### Etap 1 — Metryki

Zakres: 20 metryk jako czyste funkcje, zapis wyników per mecz i gracz, minima próby.

- [ ] Każda metryka ma testy: zwykły przypadek, brak danych, zmiana stron.
- [ ] Zapisujemy licznik i mianownik, nie sam procent, żeby dało się łączyć mecze.
- [ ] Metryki zależne od stref nie działają na Dust2 i Inferno, dopóki kalibracja nie jest potwierdzona.
- [ ] Promień wsparcia sprawdzony na co najmniej 30 sytuacjach w odtwarzaczu 2D.
- [ ] Ponowne podpięcie demki nadpisuje wyniki, nie dubluje ich.

### Etap 2 — Raport i oceny

Zakres: wnioski, trend, widok gracza i trenera, oceny trenera.

- [ ] Najwyżej 3 wnioski w każdej części, każdy z próbą; fakty z meczu mają numery rund.
- [ ] Poniżej minimum widać „za mało danych”, nie wniosek.
- [ ] Gracz nie może otworzyć raportu innego gracza (test uprawnień).
- [ ] Gracz może wyłączyć swój raport, a usunięcie meczu kasuje raport i oceny.
- [ ] Trener ocenił 20 meczów.

### Etap 3 — Strojenie

Zakres: korekta progów i wag na podstawie ocen.

- [ ] Spełnione wszystkie kryteria jakości z sekcji 6 na odłożonych 30% meczów.
- [ ] Nowa wersja reguł nie jest gorsza od poprzedniej na tym samym zestawie.
- [ ] Raport pokazuje, którą wersją reguł powstał.

### Etap 4 — Własny ML (opcjonalny)

Zakres: mały model układający kolejność wniosków, liczony na naszym serwerze.

- [ ] Osiągnięty próg danych z sekcji 6.
- [ ] Wynik lepszy od reguł o co najmniej 5 p.p. na nowszych meczach.
- [ ] Reguły działają dalej jako wersja awaryjna.

## 9. Założenia do potwierdzenia

| Temat | Przyjęte założenie |
|---|---|
| Liczba meczów z demką | nieznana; decyduje, kiedy pojawią się pierwsze wnioski o nawykach |
| Stare pliki `.dem` | brak |
| Przechowywanie demek po analizie | **potwierdzone 2026-12-22:** nie, plik `.dem` jest usuwany jak dotąd; metryki 🔧 obejmą tylko mecze przeanalizowane po etapie 0 |
| Role | z profilu, zapisywane przy meczu, z możliwością poprawy |
| Kto ocenia wnioski | trener |
| Wiek graczy | nieznany, do sprawdzenia przed startem |
