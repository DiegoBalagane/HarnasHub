# AI trener — projekt

> Status: projekt zaakceptowany 2026-12-22. Zaimplementowane jest liczenie 20 metryk (czyste funkcje w `Features/MatchAnalysis/Shared/Metrics/`) oraz potrzebne im dane parsera (wersja 5) i zapis wyników per mecz i gracz (tabela `PlayerMatchMetrics`). Nie ma jeszcze: poprawki KAST w statystykach meczu, roli przy meczu, sprawdzenia promienia wsparcia, raportu. Dodatkowo działa opcjonalne generowanie wniosków per gracz przez Claude API (sekcja „Wnioski z Claude API”). Oceny trenera są zbierane na razie przy wnioskach drużynowych z meczu (szczegóły w sekcji 6) i ustawiają kolejność wniosków w podsumowaniu meczu (sekcja „Podsumowanie meczu z reguł”).
> Oznaczenie **[niepewne]** = nie da się tego potwierdzić w repo ani w dokumentacji. **[szacunek]** = wartość startowa do kalibracji.

## 1. Cel i decyzja

Po meczu z przeanalizowaną demką każdy nasz zawodnik dostaje:

- **Do poprawy** — najwyżej 3 wnioski,
- **Do zachowania** — najwyżej 3 wnioski,
- **Trend** — zmiana względem wcześniejszych meczów.

**Decyzja: reguły są podstawą, a płatne Claude API jest domyślnie wyłączone** (2026-12-25, `AiInsights:PaidRequestsEnabled = false`). Kierunek to własny model, nie stałe wysyłanie danych do zewnętrznego AI. Metryki liczy nasz kod; bez zewnętrznego modelu aplikacja działa na samych regułach. System „uczy się” przez oceny trenera, które korygują progi i wagi. Nazwa „AI trener” jest robocza: własnego modelu jeszcze nie ma, a jego zakres i dane wymagają osobnego planu (etap 4).

## 2. Inwentaryzacja danych

### Co już zbieramy

Mecze parsujemy zestawem `DemoParseOptions.MatchAnalysis` ([IDemoParser.cs](../backend/src/HarnasHub.Application/Abstractions/IDemoParser.cs)). Wynik trafia jako gzip JSON do storage, a w bazie jest wiersz `MatchDemoAnalysis`.

| Dane | Zawartość |
|---|---|
| Rundy | składy stron, zwycięzca, powód końca, podłożenie i rozbrojenie bomby |
| Zabójstwa | czas, broń, zabójca, ofiara, asysta, pozycje, headshot, przez smoke, przez ścianę, otwarcie |
| Ekonomia | wartość ekwipunku, pieniądze, wydatki, pancerz, hełm, defuser, główna broń |
| Granaty | typ, rzucający, miejsce rzutu i lądowania, czas detonacji |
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
2. **KAST jest zaniżony.** Dokumentacja pola obiecuje rundy z pomszczoną śmiercią, ale `FoldRoundIntoTotals` w [StatsCollector.cs](../backend/src/HarnasHub.Infrastructure/Demos/Collectors/StatsCollector.cs) liczy tylko zabójstwo, asystę i przeżycie.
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

1. **Punkt odniesienia:** wcześniejsze mecze tego samego gracza. Gdy jest ich za mało, średnia drużyny na tej samej stronie. Zewnętrzne wartości odniesienia można policzyć lokalnie z własnego zbioru demek (sekcja „Wartości odniesienia z demek” niżej); czy i jak raport ma ich używać, nie jest jeszcze ustalone.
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

Lokalne narzędzie `backend/tools/HarnasHub.Benchmarks` liczy metryki obu drużyn z folderu demek tym samym parserem i kalkulatorem co dla naszych meczów. Nie łączy się z siecią ani z bazą.

```powershell
dotnet run --project backend/tools/HarnasHub.Benchmarks -c Release -- <folder demek> <folder wyników> --roles <plik ról> --min-players 5
```

- **Wejście:** pliki `.dem`, także w podfolderach. Spakowane (`.zst`, `.gz`, `.zip`, `.rar`) są tylko raportowane. Oba foldery muszą leżeć poza repozytorium git.
- **Role:** demka ich nie zawiera. Po pierwszym uruchomieniu uzupełnij `roles.template.json` (SteamID64 → rola, z nickiem w komentarzu), zapisz pod inną nazwą i podaj w `--roles`. Zamiast nazwy roli można wpisać obiekt z kluczami `default`, `T`, `CT`, `Mirage`, `Mirage:CT` (wygrywa najbardziej szczegółowy). Gracz bez roli liczy się tylko do grupy „wszyscy”.
- **Agregacja:** jedna obserwacja to jeden gracz. Jego liczniki z demek tej samej mapy sumujemy per strona i metryka; do grupy wchodzi, gdy osiąga minimum z sekcji 3. Wynik to mediana i kwartyle 25/75 po graczach, liczba graczy i próbek. Poniżej `--min-players` (domyślnie 5 **[szacunek]**) grupa ma status `brak danych`.
- **Wyniki:** `benchmarks.json` (bez nicków i SteamID; `role: null` = wszyscy), `report.json` (użyte i pominięte pliki z powodem), `roles.template.json`.
- **Pośrednie:** `timelines/<sha256>.v<wersja parsera>.json.gz` — cała oś czasu z pozycjami graczy co sekundę. Kolejne uruchomienie jej używa zamiast parsować ponownie. Pozycje są tylko zbierane, nie mają jeszcze agregatu. Ten folder zawiera nicki i SteamID graczy z demek.
- **Ograniczenia:** metryka 16 (biblioteka granatów) nie ma biblioteki dla obcych drużyn, więc zawsze ma `brak danych`. Próg jest per gracz, mapa i strona, więc np. KAST (100 rund) wymaga zwykle kilku demek tego samego gracza na jednej mapie.

## 5. Porównanie podejść

| | Same reguły (podstawa) | Reguły + Claude API (opcjonalne) | Własny model ML |
|---|---|---|---|
| Jakość | powtarzalne liczby, sztywny język | te same liczby, naturalniejszy język | nieznana; przy małej próbie ryzyko przeuczenia |
| Koszt modelu | 0 USD | ok. 0,01–0,42 USD za mecz | 0 USD opłat, ale trening i utrzymanie |
| Potrzebne dane | obecne | obecne i zestaw testowy | setki do tysięcy ocen |
| Praca | średnia | średnia, plus integracja i kontrola odpowiedzi | największa |
| Dane na zewnątrz | brak | pseudonimizowane metryki | brak, jeśli liczymy u siebie |

**Historia:** pierwotnie API odrzucono (opłaty, model poprawiałby głównie język). Potem dodano je jako opcję włączaną kluczem. Od 2026-12-25 sam klucz nie wystarcza: płatne zapytania są domyślnie wyłączone.

### Koszt API (dla porównania)

Założenie **[szacunek]**: 5 graczy, na każdego 6 tys. tokenów wejścia i 3 tys. wyjścia. Ceny z [oficjalnego cennika](https://platform.claude.com/docs/en/about-claude/pricing), sprawdzone 2026-12-22.

| Model | Wejście / wyjście za 1 mln tokenów | Mecz | 20 meczów |
|---|---|---|---|
| Claude Opus 5.6 (`claude-opus-5-6`) | 4 / 20 USD | ok. 0,42 USD | ok. 8,40 USD |
| Claude Sonnet 5.6 (`claude-sonnet-5-6`) | 2 / 10 USD | ok. 0,21 USD | ok. 4,20 USD |
| Claude Haiku 5.5 (`claude-haiku-5-5`) | 0,10 / 0,50 USD | ok. 0,01 USD | ok. 0,21 USD |

## 6. Jak system się uczy

**Oceny trenera.** Przy każdym wniosku: trafny / nietrafny / nieistotny, ważność 1–3 i opcjonalny powód. Zapisujemy też wersję reguł i wartości, na których wniosek powstał.

**Stan wdrożenia.** Raportów per gracz jeszcze nie ma, więc Coach i Manager oceniają wnioski drużynowe z `MatchInsightRules` (zakładki „Przegląd” i „Raport AI” meczu) i dopisują własne („Przegląd”). Tabela `MatchInsightRatings` trzyma jedną ocenę na wniosek i oceniającego, z wersją reguł (`MatchInsightRules.Version` — podnosimy przy każdej zmianie progu lub tekstu) i migawką wniosku. Usunięcie meczu albo konta oceniającego kasuje oceny.

**Eksport** (`GET /api/insight-ratings/export`) zawiera mecze od najstarszego (`match-001`…), dane rund czytane przez reguły, oceny i dopisane wnioski, a od wersji 2 także `aiInput`: dokładnie te spseudonimizowane dane, które dostaje model, z pseudonimem gracza przy ocenie wniosku AI (gdy da się go odtworzyć). Bez nicków, SteamID, nazwy rywala, dat i ID. Nicki w komentarzach są maskowane automatycznie, ale tylko znane aplikacji — przed udostępnieniem plik trzeba przejrzeć.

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

**Które oceny się liczą:** z całej bazy (jeden zespół), od wszystkich oceniających i ze wszystkich wersji reguł, bo kluczem jest kod wniosku. Zmiana **znaczenia** reguły wymaga więc nowego kodu. Pomijamy oceny z oglądanego meczu (lista nie przeskakuje pod ręką, a mecz nie wpływa sam na siebie), wnioski `ai-…` i własne uwagi. Wagi liczymy przy odczycie, więc podsumowanie starego meczu może z czasem zmienić kolejność. Ważność 1–3 nie wpływa na wagę.

**Zestaw testowy.** Na start 20 ocenionych meczów (ok. 100 raportów graczy). 30% najnowszych odkładamy i nie używamy do strojenia. Podział idzie całymi meczami, żeby ten sam mecz nie trafił do obu części.

### Ewaluacja modeli i promptu

Narzędzie `backend/tools/HarnasHub.InsightEval` używa tego samego promptu, generatora i walidatora co aplikacja. Folder roboczy musi leżeć poza repo, bo zawiera uwagi trenera.

```powershell
dotnet run --project backend/tools/HarnasHub.InsightEval -- init <folder> --export <eksport.json>
dotnet run --project backend/tools/HarnasHub.InsightEval -- estimate <folder>
dotnet run --project backend/tools/HarnasHub.InsightEval -- run <folder> --model claude-sonnet-5-6 --max-usd 2
dotnet run --project backend/tools/HarnasHub.InsightEval -- judge <folder> --max-usd 3
dotnet run --project backend/tools/HarnasHub.InsightEval -- report <folder>
```

- **Podział:** `init` odkłada 30% najnowszych meczów i nie pozwala tego potem zmienić. Polecenia działają na zbiorze `dev`; kontrolny wymaga jawnego `--set holdout` i służy tylko do sprawdzenia wybranej wersji na końcu.
- **Płatne są tylko `run` i `judge`** (wymagają `ANTHROPIC_API_KEY` i `--max-usd`). Przerywają, zanim najgorszy przypadek kolejnego zapytania przekroczy limit. Gotowych odpowiedzi nie generują ponownie.
- **Ocena:** `judge` daje każdemu wnioskowi werdykt i wskazuje uwagi trenera, które on oddaje. Sędzią jest `claude-opus-5-5`, spoza porównywanych modeli. Nie wie, który model napisał wniosek ani że część wniosków ocenił już trener. Opcjonalny arkusz `review` pozwala trenerowi ocenić wnioski ręcznie; jego werdykt ma pierwszeństwo.
- **Kontrola sędziego:** sędzia ocenia też wnioski AI ocenione wcześniej w aplikacji, a raport podaje zgodność trafny / nietrafny. Poniżej ok. 80% **[szacunek]** najpierw poprawiamy prompt sędziego (`JudgePrompt`), a wyników nie używamy do wyboru modelu.
- **Trafne:** ocenione jako `accurate` / wszystkie ocenione, z przedziałem 95%. Nie obejmuje on błędów sędziego.
- **Zmyślone:** osobno wnioski powołujące się na gracza, metrykę lub rundę spoza danych (automat) i oznaczone `fabricated` przez sędziego lub trenera. Liczby z tekstu, których nie widać w przytoczonych danych, są tylko listą do sprawdzenia.
- **Pominięte:** uwagi trenera, których nie oddaje żaden trafny wniosek. Uwagi dotyczą często drużyny, a model pisze o graczach, więc część będzie dla niego nieosiągalna.
- **Koszt na mecz:** z tokenów zwróconych przez API. Konfiguracje porównujemy tylko na meczach, na które odpowiedziały wszystkie.
- **Strojenie:** jedna zmiana naraz, z podbiciem `ClaudeInsightPrompt.Version`, potem `run`, `judge`, `report` na `dev`. Skrót promptu w nazwie konfiguracji odróżnia wersje. Zmiana metryk wymaga nowego eksportu i nowego folderu.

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

- **Domyślnie do dostawcy AI nie wysyłamy nic**, nawet gdy ustawiono `ANTHROPIC_API_KEY`. Dopiero z kluczem i `AiInsights:PaidRequestsEnabled = true`, po kliknięciu trenera, idą dane opisane niżej; przed włączeniem trzeba poinformować graczy. Dane nadal leżą u obecnych dostawców hostingu i storage, opisanych w [DEPLOYMENT.md](DEPLOYMENT.md).
- **Dostęp:** gracz widzi swój raport, trener i Manager widzą wszystkie. Raportów nie wysyłamy na kanał Discorda.
- **Zakres:** raporty o graczach tylko dla naszych zawodników. Rywala AI opisuje wyłącznie jako drużynę, bez danych o pojedynczych graczach.
- **Podsumowanie rywala — do Claude API trafia tylko:** mapa, strona, liczniki i mianowniki z pewnością: cele i tempo rund T, cele na pistolówkach, powtarzalne granaty (typ i obszar), ustawienia i stacki CT, obszary fragów AWP, wczesne fragi, retake i save oraz wygrane według zakupu i zakup po przegranej pistolówce. **Nigdy:** nazwa rywala, nicki, SteamID, notatki, nazwy plików, daty i identyfikatory meczów (pilnuje tego test `AiOpponentPrivacyTests`).
- **Informacja i wyłączenie:** gracz wie, co liczymy i po co, i może wyłączyć swój raport.
- **Usuwanie:** usunięcie meczu lub konta kasuje powiązane metryki, raporty i oceny. Okres przechowywania ustalamy przed etapem 1.
- **Raport to pomoc dla trenera**, nie automatyczna decyzja o składzie.
- **Niepełnoletni:** wiek graczy nie jest znany. Sprawdzamy to przed startem, bo wpływa na zgody.
- **[niepewne]** Podstawa prawna i to, czy drużynę obejmuje wyjątek dla użytku osobistego, wymagają oceny prawnika.

### Co trafia do Claude API

- **Wysyłamy tylko:** losowe oznaczenie gracza (inne w każdym zapytaniu), mapę, policzone metryki (licznik, mianownik, minimum) i fakty o rundach: numer, strona, wynik, typ zakupu, zabójstwa, asysty, otwarcie, śmierć (sekunda, strefa, pomszczenie), podłożenie bomby. Roli nie wysyłamy.
- **Nigdy:** nicki, SteamID, Discord, nazwa rywala, data, ID meczu, komentarze trenera, plik demki. Jedyny wyjątek: ręcznie uruchamiane `judge` z narzędzia ewaluacji (decyzja z 2026-12-23) wysyła treść wniosków i uwagi dopisane przez trenera (`missed`) z zamaskowanymi nickami; komentarzy przy ocenach nie wysyła. Przed `init` przejrzyj eksport, bo maskowanie zna tylko nicki z aplikacji. Skrót (hash) SteamID też nie wystarcza, bo można go odtworzyć ze znanej listy identyfikatorów.
- Powiązanie oznaczenia z graczem zostaje na naszym serwerze. To nadal dane osobowe: w pięcioosobowym składzie sama rola może wskazać gracza.
- Stan na 2026-12-22: Anthropic [usuwa dane API standardowo do 30 dni](https://privacy.claude.com/en/articles/7996866-how-long-do-you-store-my-organization-s-data), z wyjątkami, a bezpośrednie API [nie oferuje przetwarzania tylko w UE](https://platform.claude.com/docs/en/manage-claude/data-residency).

## Podsumowanie meczu z reguł

`GET /api/results/{id}/insights/summary` (Coach/Manager), bez udziału modelu i bez klucza API. `MatchSummaryBuilder` bierze wszystkie wnioski `MatchInsightRules.BuildAll` (bez limitu 6 z „Przeglądu” i Discorda) i zwraca:

- zdanie ogólne (wygrane rundy, osobno na T i CT),
- „Do przećwiczenia” — najwyżej 3 ćwiczenia z `InsightPracticeCatalog`, po jednym na temat, od najwyżej ocenionego problemu (przegrane eco i semi-eco nie mają ćwiczenia),
- „Co poszło źle” i „Co poszło dobrze” — po najwyżej 5 wniosków, z numerami rund i liczbą ocen z innych meczów (ranking: sekcja 6).

Wnioski neutralne zostają tylko w „Przeglądzie”. Status `TeamUnknown`, gdy nie rozpoznano naszej drużyny. UI: `MatchSummaryPanel` w zakładce „Raport AI”, nad sekcją o graczach.

## Wnioski z Claude API

- **Przepływ:** `POST /api/results/{id}/insights/ai` (Coach/Manager) zleca job; `AiMatchInputBuilder` buduje dane, `ClaudeInsightGenerator` wysyła je z wymuszonym schematem JSON, `AiFindingValidator` sprawdza dowody. `GET` tylko czyta.
- **Odpowiedź:** gracz, typ (`improve` / `keep`), treść po polsku, metryki i numery rund, pewność. Liczby przy metrykach dokłada serwer.
- **Odrzucane:** nieznany gracz, brak metryki lub rundy, metryka lub runda spoza danych tego gracza, pseudonim w treści, więcej niż 3 na typ. Gdy wszystkie cytowane metryki są poniżej minimum próby, pewność spada do `low`. Walidator nie sprawdza liczb wpisanych w samej treści.
- **Koszt:** przed wysłaniem liczony jest najgorszy przypadek (2 znaki na token wejścia i pełny limit wyjścia); powyżej `AiInsights:MaxCostUsdPerRequest` zapytanie nie idzie. Bez ponowień. To limit na zapytanie, nie miesięczny.
- **Zapis:** `matches/{id}/ai-insights.json` w storage, z odciskiem danych, modelu i wersji promptu. Niezmienione dane nie są generowane drugi raz; po zmianie demki, wykluczeń, modelu lub promptu raport liczy się jako niewygenerowany. Usunięcie meczu go kasuje.
- **Statusy:** `Ready`, `NotGenerated`, `NotConfigured`, `CostLimitExceeded`, `Failed`, `TeamUnknown`. Poza `Ready` obowiązują reguły.
- **UI:** sekcja „Raport AI o graczach” w zakładce „Raport AI” meczu (tylko Coach/Manager), pod podsumowaniem. Na każdego gracza z meczu: „Do poprawy”, „Do zachowania” (albo „za mało danych”) i trend; przy wniosku liczby metryk, pewność, przyciski rund otwierające odtwarzacz 2D i przyciski oceny. Bez gotowego raportu każdy gracz ma sam trend, bo liczy go nasz kod.
- **Bez klucza lub przy wyłączonych płatnych zapytaniach (`NotConfigured`, domyślnie):** UI nie wspomina o Claude ani o AI graczy — sekcja nazywa się „Trendy graczy” i nie ma przycisku ani komunikatu. Zapisany wcześniej raport nie jest zwracany; plik zostaje w storage i wraca po ponownym włączeniu.
- **Oceny:** te same endpointy co przy wnioskach drużynowych, z kodem `ai-…` z pola `key` wniosku. Ocenić można tylko wniosek z aktualnego raportu. W bazie `RulesVersion = 0`, wersja modelu i promptu trafia do tytułu migawki, a eksport podaje kod `ai-finding`, bo kod zależy od SteamID.
- **Trend:** `GET /api/results/{id}/insights/ai/trends`, liczony z `PlayerMatchMetrics`: ostatnie 10 meczów gracza (z tym włącznie) wobec 10 wcześniejszych, po sumie stron i wariantów osobno, tylko metryki będące udziałem i mające minimum próby w obu oknach. „Lepiej/gorzej” gdy przedział 95% różnicy nie obejmuje zera. Udział w otwarciach i metryki „na rundę / na flash” nie mają trendu; potwierdzania w kolejnym raporcie jeszcze nie ma.
- **Brakuje:** historii z wcześniejszych meczów w danych dla modelu, widoku gracza i wyłączenia raportu przez gracza.

## 8. Etapy i kryteria akceptacji

Migracje bazy wymagają osobnej zgody przed każdym etapem, który ich potrzebuje.

### Etap 0 — Dane

Zakres: poprawka KAST, obrażenia per runda i granaty przy śmierci w parserze (nowa wersja parsera), rola zapisana przy meczu.

- [ ] KAST uwzględnia pomszczone śmierci i ma test takiej rundy.
- [ ] Wiadomo, co robimy ze starymi wartościami KAST, żeby poprawka nie udawała postępu w trendzie.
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
