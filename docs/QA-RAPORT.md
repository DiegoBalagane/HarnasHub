# HarnasHub: raport QA

Data raportu: 2026-12-26. Perspektywy: senior tester, trener i zawodnik drużyny CS2.

**Jak czytać stany.** Testy wykonano na commicie `0f185b1`. Potem część znalezisk poprawiono w `11cac08` (wypchnięty na `origin/develop`). Kolumna „stan” opisuje kod po `11cac08`:

| stan | znaczenie |
|---|---|
| **otwarte** | nie poprawiono |
| **częściowo** | poprawiona część problemu |
| **naprawione** | poprawka potwierdzona w sposób podany obok („aplikacja” = przeklikane na kopii bazy) |
| **zmienione, niesprawdzone** | zmiana jest w kodzie, ale w działającej aplikacji nikt jej nie widział |

Przy pisaniu raportu nie uruchamiałem aplikacji ani testów. Kod czytałem tylko po to, żeby potwierdzić przyczyny i numery linii.

**Dowody.** W folderze dowodów jest jeden plik: `indep-D1-anon.txt` (liczby z niezależnego parsera). **Nie ma zrzutów ekranu** ani skryptów i logów wymienianych w notatkach z testów, więc tych obserwacji nie da się dziś obejrzeć ponownie. Plik wyników, plan i dowody leżą lokalnie, poza repo.

Testowe demko (dalej D1): Anubis, 23 rundy, 10:13 z naszej strony, 253 MB. Gracze są oznaczeni jako `Gracz 1..10`.

---

## 1. Werdykt i top 5

### Werdykt

Główna ścieżka (demko → mecz → odtwarzacz → raport rywala) działa i lokalnie jest szybka: analiza z wysyłką zajmuje około 9 s. Wynik, przebieg rund i K/D/A naszych graczy zgadzają się z niezależnym parserem i FACEIT, a ADR i HS% z FACEIT. KAST jest jednak zaniżony, a razem z nim nasz rating, więc tym dwóm kolumnom nie można dziś ufać. Aplikacja potrafi też bez słowa przyjąć ucięte demko, zapisać mecz bez analizy rund i nie zaimportować statystyk przy dołączaniu demki. Po `11cac08` usunięto sporo drobnych problemów z obsługą i tekstami, ale wszystkie cztery błędy o wysokiej wadze nadal są w kodzie.

### 5 najważniejszych rzeczy do poprawy

1. **KAST i rating (S-04).** KAST nie uznaje pomszczonej śmierci i gubi rundy sprzed pierwszego zdarzenia gracza. U naszych graczy brakuje do 13 punktów procentowych.
2. **Cichy brak osi czasu (U-01b).** Gdy zapis do magazynu plików się nie uda, mecz zapisuje się „z sukcesem”, ale bez rund, odtwarzacza i wniosków.
3. **Ucięte demko (U-09).** Pierwsze 20 MB D1 przyjęto jako mecz z jedną rundą, wynik 1:0, bez ostrzeżenia.
4. **Dołączanie demki (U-14).** Do ręcznie wpisanego wyniku dołącza się oś czasu, ale nie statystyki graczy. Niezgodny wynik i mapa zostają.
5. **Gubienie pracy przy wgrywaniu (U-06, U-07).** Odświeżenie strony kasuje wynik analizy bez ostrzeżenia, a restart serwera zostawia plik tymczasowy do 320 MB.

### Liczby

Policzone z wpisów szczegółowych, 63 przypadki z planu:

| wynik | liczba |
|---|---|
| OK | 32 |
| BŁĄD | 13 |
| UX | 17 |
| informacja (M-12) | 1 |
| niesprawdzone w całości | 0 |

Do tego dodatkowy błąd spoza planu: **U-01b**. Stan liczb to `0f185b1`.

**Wpisy częściowe** (coś w nich zostało niesprawdzone): S-01, S-06, S-08, R-05, R-07, R-11, U-06, U-07, U-12, M-02, M-11 (tylko kod i testy), T-01, T-02, T-04, E-02, E-04, E-05, E-06, E-07, E-08, E-10.

M-05 ma dwa wpisy (OK dla trenera, UX dla zawodnika). Liczę go jako UX. Testy automatyczne przeszły: na `0f185b1` 1742 (.NET) i 414 (frontend), przed commitem `11cac08` odpowiednio 1745 i 421.

### Pełna lista przypadków

| obszar | OK | BŁĄD | UX / informacja |
|---|---|---|---|
| Dodawanie (U) | U-02, U-03, U-04, U-10, U-11, U-12 | U-06, U-07, U-08, U-09, U-13, U-14 (+ U-01b) | U-01, U-05 |
| Demki rywala i taktyki (O) | O-01, O-03, O-04 | O-02 | |
| Oglądanie (R) | R-01, R-02, R-05, R-07, R-08, R-09, R-10 | R-06 | R-03, R-04, R-11 |
| Dane (S) | S-01, S-03, S-06, S-07 | S-02, S-04, S-08 | S-05 |
| Teksty (T) | T-03 | | T-01, T-02, T-04 |
| Analiza (M) | M-01, M-02, M-06, M-07, M-10, M-11 | M-08 | M-03, M-04, M-05, M-09; M-12 (informacja) |
| Pozostałe (E) | E-01, E-03, E-05, E-08, E-10 | E-06 | E-02, E-04, E-07, E-09 |

---

## 2. Błędy

Błędów krytycznych nie znaleziono. Waga: wysoki = błędne dane albo ślepy zaułek, średni = da się obejść, niski = kosmetyka.

Skróty ścieżek: `APP` = `backend/src/HarnasHub.Application`, `INF` = `backend/src/HarnasHub.Infrastructure`, `API` = `backend/src/HarnasHub.Api`, `FE` = `frontend/src`.

| ID | waga | o co chodzi | stan |
|---|---|---|---|
| S-04 | wysoki | zaniżony KAST i rating | otwarte |
| U-01b | wysoki | niewidoczny błąd zapisu osi czasu | otwarte |
| U-09 | wysoki / niski | ucięte demko; słabe sprawdzanie pliku | otwarte |
| U-14 | wysoki | brak statystyk po dołączeniu demki | otwarte |
| U-06 | średni | odświeżenie gubi analizę | otwarte |
| U-07 | średni | zerwany serwer: komunikaty i pliki | częściowo |
| U-08 | średni | duplikat meczu bez ostrzeżenia | otwarte |
| O-02 | średni | pliki pomijane po cichu | otwarte |
| M-08 | średni | licznik treningu liczy duplikaty | otwarte |
| S-02 | niski | śmierć po końcu rundy, teamkille | otwarte |
| S-08 | niski | dwa „entry” w jednej rundzie | otwarte |
| R-06 | niski | spoiler w feedzie zabójstw | częściowo |
| E-06 | niski | brak przyczyny błędu zadania | zmienione, niesprawdzone |
| U-13 | niski | wynik 0:999 przechodzi | częściowo |

### S-04: zaniżony KAST (wysoki, otwarte)

- **Kroki:** wgrać D1, porównać KAST z własnym liczeniem i FACEIT.
- **Oczekiwane:** runda liczy się, gdy gracz miał zabójstwo lub asystę, przeżył albo został pomszczony w 5 s.
- **Faktyczne:** pomszczenia nie są liczone. Gracz, który w rundzie nie miał jeszcze żadnego zdarzenia, nie dostaje tej rundy.

| gracz (nasi) | aplikacja | poprawnie |
|---|---|---|
| Gracz 7 | 65,2 | 73,9 |
| Gracz 8 | 56,5 | 69,6 |
| Gracz 9 | 60,9 | 60,9 |
| Gracz 6 | 56,5 | 56,5 |
| Gracz 10 | 52,2 | 56,5 |

U przeciwnika Gracz 2 ma w aplikacji 82,6% zamiast 91,3% (FACEIT pokazuje 91,3%). Rating idzie za KAST: Gracz 7 ma 0,82 zamiast 0,88.

- **Dowód:** `indep-D1-anon.txt` (kolumna „KAST trade / notrade”), odczyt FACEIT.
- **Przyczyna (potwierdzona w kodzie):** `INF/Demos/Collectors/StatsCollector.cs:135-153` liczy tylko „zabił, asystował lub nie zginął”. Liczniki graczy powstają dopiero przy pierwszym zdarzeniu (`StatsCollector.cs:163-172`).
- **Poprawka:** liczyć pomszczenia tak jak `TradeAnalyzer` i tworzyć liczniki dla wszystkich uczestników rundy.
- **Uwaga:** poprawka w parserze nie zmieni statystyk już zapisanych w bazie (patrz decyzje).

### U-01b: niewidoczny błąd zapisu osi czasu (wysoki, otwarte)

- **Kroki:** „Dodaj wynik” z D1, gdy magazyn plików odrzuca zapis.
- **Oczekiwane:** informacja, że rund i odtwarzacza nie będzie, oraz możliwość ponowienia.
- **Faktyczne:** analiza kończy się sukcesem, mecz się zapisuje bez analizy demka, na ekranie nie ma ostrzeżenia.
- **Dowód:** log backendu „Nie udało się zapisać tymczasowej osi czasu meczu”, log SeaweedFS „No writable volumes and no free volumes left”, brak wiersza w `MatchDemoAnalyses`.
- **Przyczyna (potwierdzona w kodzie):** `APP/Features/Results/AnalyzeDemo/AnalyzeDemoHandler.cs:125-143` łapie wyjątek i zwraca `null`, a odpowiedź nie ma pola z ostrzeżeniem. Z kodu (nietestowane): drugi krok, przypięcie osi czasu przy zapisie meczu (`APP/Features/Results/AddResult/AddResultHandler.cs:79`), przy błędzie też nic nie mówi.
- **Poprawka:** zwracać informację o braku osi czasu (jak `FaceitNote`) i pokazać ją w formularzu oraz po zapisie.

### U-09: ucięte demko i sprawdzanie pliku (wysoki dla uciętego, reszta niski, otwarte)

- **Kroki:** wybrać lub upuścić pliki testowe w „Dodaj wynik”.

| plik | faktyczne |
|---|---|
| pierwsze 20 MB D1 | **przyjęte jako mecz 1:0 z jedną rundą, bez ostrzeżenia** |
| pusty `.dem` | „Wystąpił błąd zapytania.” |
| `.txt`, `.zip` | wysłane na serwer, dopiero potem błąd odczytu |
| losowe bajty `.dem` | czytelny błąd odczytu (dobrze) |

- **Oczekiwane:** konkretny komunikat po polsku, zły typ pliku nie jest wysyłany, niepełne demko jest oznaczone.
- **Dowód:** odpowiedzi serwera z testu (czas 0,2–1,0 s).
- **Przyczyna (potwierdzona w kodzie):** `AnalyzeDemoHandler.cs:53` odrzuca tylko demko bez rund lub graczy, nie sprawdza końca meczu. Upuszczony plik idzie dalej bez sprawdzenia (`FE/features/results/components/DemoAnalysisSection.tsx:64-69`). Endpoint zwraca błąd zwykłym tekstem (`API/Endpoints/MatchResults/MatchResultsEndpoints.cs:70-89`).
- **Poprawka:** ostrzegać, gdy demko nie ma końca meczu; sprawdzać rozszerzenie i pusty plik w przeglądarce; zwracać `ProblemDetails`. Po `11cac08` ogólny komunikat brzmi inaczej, ale pusty plik nadal nie ma własnego (z kodu).

### U-14: dołączenie demki do wpisanego wyniku (wysoki, otwarte)

- **Kroki:** wpisać wynik ręcznie (0:999, bez mapy), potem „Dołącz demkę” z D1.
- **Oczekiwane:** statystyki graczy z demka i pytanie o niezgodny wynik oraz mapę.
- **Faktyczne:** powstaje oś czasu (10:13, 23 rundy), ale wynik zostaje 0:999, mapa pusta, statystyk graczy jest 0, bez ostrzeżenia. „Podmień demkę” na meczu z demkiem nie zdublowało wierszy.
- **Dowód:** wiersze w bazie z testu.
- **Przyczyna (potwierdzona w kodzie):** `APP/Features/MatchAnalysis/Shared/MatchTimelineAttacher.cs:20-49` zapisuje oś czasu, pozycje śmierci i metryki, ale nie tworzy statystyk ani nie porównuje wyniku.
- **Z kodu, niesprawdzone w aplikacji:** ta sama funkcja przy „Podmień demkę” nie przelicza istniejących K/D/A i KAST. Ponowne wgranie demka nie naprawi więc starych statystyk.
- **Poprawka:** importować statystyki przy dołączaniu i pytać o nadpisanie wyniku i mapy.

### U-06: odświeżenie gubi analizę (średni, otwarte)

- **Kroki:** wgrać D1 i odświeżyć stronę w trakcie wysyłki lub analizy.
- **Oczekiwane:** ostrzeżenie albo powrót do zadania.
- **Faktyczne:** brak ostrzeżenia, okno „Dodaj wynik” jest puste, choć zadanie na serwerze kończy się sukcesem. Trzeba wgrać 250 MB od nowa. Samego zamknięcia karty nie wykonano.
- **Dowód:** `defaultPrevented=false`, tabela `BackgroundJobs`.
- **Przyczyna (potwierdzona w kodzie):** zadania są tylko w pamięci (`FE/features/jobs/stores/useJobStore.ts`), a `beforeunload` ma tylko wgrywanie demek pro (`useProUploadStore.ts:131`).
- **Poprawka:** ostrzeżenie przy wyjściu i podjęcie ostatniego zadania z serwera po odświeżeniu.

Zamknięcie samego okna (bez odświeżania) **nie** gubi postępu: po otwarciu wraca.

### U-07: zatrzymany serwer (średni, częściowo)

- **Kroki:** wyłączyć backend w trakcie wysyłki, osobno w trakcie analizy.
- **Oczekiwane:** zrozumiały błąd i ponowienie.
- **Faktyczne:** „Failed to fetch” po ok. 7 s albo „Wystąpił błąd zapytania.” po ok. 8 s, bez ponowienia. W `%TEMP%` zostaje `harnashub-demo-*.dem` (253 MB).
- **Po `11cac08`:** polskie komunikaty (`FE/services/apiClient.ts`), sprawdzone testem, **w aplikacji nie**.
- **Nadal otwarte:** brak ponowienia i sprzątania plików tymczasowych (w kodzie nie ma żadnego sprzątania przy starcie).
- **Niesprawdzone:** „wiszące” łącze. `xhrFetch.ts` nie ma limitu czasu.

### U-08: duplikat meczu (średni, otwarte)

- **Kroki:** zapisać D1 drugi raz jako nowy wynik.
- **Oczekiwane:** ostrzeżenie.
- **Faktyczne:** powstają dwa identyczne mecze z osobnymi statystykami i osiami czasu.
- **Poprawka:** ostrzegać po odcisku gry (`GameSignature`), który istnieje już dla demek treningowych. Zapis wyniku (`AddResultHandler.cs`) go nie używa.

### O-02: pliki pomijane po cichu (średni, otwarte)

- **Kroki:** w panelu demek rywala upuścić `.txt`, `.DEM`, albo plik w trakcie wysyłki.
- **Oczekiwane:** komunikat.
- **Faktyczne:** cisza, bez wiersza i żądania.
- **Przyczyna (potwierdzona w kodzie):** `FE/features/opponentReport/components/DemoUploadPanel.tsx:41-46`.
- **Poprawka:** komunikat o pominiętych plikach i porównanie rozszerzenia bez wielkości liter.

### M-08: licznik treningu (średni, otwarte)

- **Kroki:** dodać D1 kilka razy (3 razy jako nasz mecz, 1 raz jako pro), otworzyć panel modelu.
- **Oczekiwane:** ten sam mecz liczy się raz.
- **Faktyczne:** „Mecze: 7 z 100”, w tym D1 cztery razy.
- **Przyczyna (potwierdzona w kodzie):** `APP/Features/RoundModel/Shared/TrainingDataSummary.cs:35-45` sumuje wiersze. Sam trening usuwa powtórki (`RoundModelTraining.cs:46`), więc próg da się „odblokować” duplikatami (to drugie wynika z kodu).
- **Poprawka:** licznik po `GameSignature`.

### S-02: śmierci po rundzie i teamkille (niski, otwarte)

- **Faktyczne:** Gracz 2 ma w aplikacji 15 śmierci, w grze i na FACEIT 14 (samobójstwo po końcu rundy). Teamkill liczyłby się jako zabójstwo; to wynika z kodu, w D1 nie ma takiego zdarzenia.
- **Oczekiwane:** zgodność z tabelą gry.
- **Kod:** `INF/Demos/Collectors/StatsCollector.Combat.cs:30-68`.
- **Poprawka:** nie liczyć śmierci od „świata” po końcu rundy ani teamkilli jako zabójstw.
- Różnica w asystach (FACEIT nie liczy asyst z flasha) to inna definicja, nie błąd.

### S-08: podwójne entry (niski, otwarte)

- **Faktyczne:** 23 entry K i 24 entry D przy 23 rundach. W R16 samobójstwo było pierwszą śmiercią, więc runda dostała drugie entry D.
- **Oczekiwane:** jedna para na rundę albo jasna definicja samobójstwa.
- **Kod:** `StatsCollector.Combat.cs:36-39`.
- Pozostałe dane S-08 (trade, clutch, oślepienia, plant/defuse, typy zakupów) były zgodne. Stref na mapie nie sprawdzono.

### R-06: feed zabójstw (niski, częściowo)

- **Faktyczne:** przyszłe zabójstwa widać wyszarzone, z nickami, od początku rundy. Śmierć od własnego mołotowa była opisana jako „świat → gracz”. Liczba zabójstw w 22 porównanych rundach była zgodna.
- **Oczekiwane:** bez spoilera.
- **Po `11cac08`:** opis „śmierć bez zabójcy” (zmienione, niesprawdzone). Spoiler nadal jest (`FE/features/match-analysis/components/ReplayKillFeed.tsx:34`).
- **Poprawka:** ukryć przyszłe zabójstwa albo dać przełącznik.

### E-06: za długi tytuł zadania (niski, zmienione, niesprawdzone)

- **Faktyczne:** tytuł z 403 znakami dawał „Nie udało się przydzielić zadania.” bez przyczyny.
- **Po `11cac08`:** komunikat serwera i limit 150 znaków w polu. Sprawdzone tylko typy, lint i build; testu formularza nie ma.

### U-13: walidacja wyniku (niski, częściowo)

- **Faktyczne:** wyszarzony „Zapisz wynik” bez wyjaśnienia; 0:999 zapisuje się bez błędu.
- **Po `11cac08`:** lista brakujących pól pod przyciskiem (naprawione: testy i aplikacja).
- **Nadal otwarte:** brak górnej granicy wyniku (`APP/Features/Results/AddResult/AddResultCommandValidator.cs:29-32`).

---

## 3. Problemy UX

### Perspektywa trenera

Ogólnie (opinia testera): od demka do wniosków prowadzi kilka kliknięć, a raport rywala daje konkrety. Brakuje w nich rzeczy, o których trener mówiłby na treningu.

| ID | waga | problem | stan |
|---|---|---|---|
| M-04 | średni | wśród wniosków brak pomszczania, clutchy i wejść | otwarte |
| M-03 | średni | wnioski bez zawodnika i przyczyny; małe próby bez zaznaczenia | otwarte |
| M-05 | średni | uwagi trenera nie widzą zawodnicy (`MatchInsightsPanel.tsx:19-20, 65`) | otwarte |
| U-01 (droga) | średni | po zapisie nic nie prowadziło do meczu | naprawione (aplikacja) |
| U-01 (data) | średni | mecz bez FACEIT dostawał datę zapisu | częściowo, patrz niżej |
| U-01 (drużyna) | średni | nie było widać, który nick to „Ty” | zmienione, niesprawdzone („Tu grasz Ty”) |
| U-01 (etap) | średni | „Zapisywanie wyników 95%”, choć nic nie zapisano | zmienione; test backendu, w aplikacji niesprawdzone |
| U-05 | niski | nie dało się przerwać | częściowo: przerwanie wysyłki naprawione (aplikacja), porzucenie analizy niesprawdzone, serwer liczy dalej |
| U-04 (uwaga) | niski | losowa kolejka: rodzaj „Sparing”, domyślne powiązanie rywala z FACEIT | częściowo: powiązanie domyślnie odznaczone (testy, w aplikacji niesprawdzone), rodzaj bez zmian |
| S-05 | średni | rating mocno różny od FACEIT i inna kolejność graczy | częściowo: kolumna „Rating HH” z podpowiedzią (w aplikacji niesprawdzone), liczenie bez zmian |
| M-09 | niski | „za mało danych” wyglądało na błąd | częściowo: nowy tekst (testy, w aplikacji niesprawdzone); strona meczu nadal nie mówi, czemu nie ma porównania |
| M-06 (uwaga) | — | w „Demki pro” „Wyślij” wyszarzone bez wyjaśnienia, gdy brak źródła | otwarte |
| O-01 (uwaga) | niski | sama nazwa rywala: „Dodaj” nic nie robi i nie mówi dlaczego | otwarte |
| R-09 (uwaga) | niski | taktyka z importu pasuje do własnej rundy tylko w 73% (próg 60%) | otwarte, przyczyna niesprawdzona |
| U-12 (uwaga) | — | „W kolejce” nie mówi, na co czeka | otwarte |

**Data meczu (U-01).** `11cac08` podpowiada datę modyfikacji pliku (`AddResultForm.tsx:40`). Dla D1 byłoby to 25.12 (pobranie), a mecz był 20.12. Aplikacja pokazała przy teście przejście i datę z pliku, ale to **nie jest data meczu**. Właściwa data przychodzi tylko z FACEIT.

### Perspektywa zawodnika

Ogólnie (opinia testera): widzi mecz, rundy, powtórkę i statystyki bez zbędnych przycisków, na telefonie jest wygodnie.

| ID | waga | problem | stan |
|---|---|---|---|
| R-04 | średni | prędkość wracała do 1x, adres zostawał na rundzie 1 | naprawione (test i aplikacja) |
| R-04 (reszta) | — | brak automatycznego przejścia do następnej rundy | otwarte |
| R-06 | niski | spoiler w feedzie | otwarte (sekcja 2) |
| M-05 | średni | nie widzi uwag trenera | otwarte |
| (teksty) | — | ta sama osoba ma inny nick w tabeli graczy i w analizie | otwarte |
| R-07 (uwaga) | niski | na ostatniej klatce rundy nie ma żadnego gracza | otwarte |
| R-10 (uwaga) | niski | nicki na spawnie nachodzą na siebie | otwarte |
| R-03 | niski | spacja nie naciskała przycisku w fokusie | naprawione (test `RoundReplay.test.tsx`) |
| R-03, E-07 | niski | po zamknięciu odtwarzacza fokus uciekał | naprawione (aplikacja) |
| R-11 | niski | brak pliku osi czasu: 13 s ładowania, komunikat dwa razy | częściowo: bez ponowień i raz (test, w aplikacji niesprawdzone); serwer nadal zwraca 400 zamiast 404 |

### Obie role

| ID | waga | problem | stan |
|---|---|---|---|
| E-02 | niski | godzina z przeskoku czasu (28.03.2027 02:30) zapisana po cichu jako 03:30 | zmienione, niesprawdzone: wybierak pokazuje godzinę, która się zapisze; osobnego ostrzeżenia brak |
| E-04 | — | błędna odmiana w statystykach | teksty zmienione (testy, build); filtry i sortowanie niesprawdzone |
| E-09 | — | błąd live-update w konsoli przy każdym wczytaniu | zmienione, niesprawdzone |

---

## 4. Teksty CS

| gdzie | było (`0f185b1`) | propozycja | dlaczego | stan |
|---|---|---|---|---|
| `apiClient.ts`, błąd bez treści | „Wystąpił błąd zapytania.” | „Nie udało się wykonać tej operacji. Spróbuj ponownie.” | nic nie mówi | naprawione (testy) |
| wysyłka bez sieci | „Failed to fetch” | „Brak połączenia z serwerem…” | angielski | naprawione (testy) |
| `AssignTaskForm.tsx` | „Nie udało się przydzielić zadania.” | komunikat serwera | brak przyczyny | zmienione, niesprawdzone |
| `JobProgress.cs`, 95% | „Zapisywanie wyników” | „Kończenie analizy” | nic nie jest zapisane | zmienione (testy backendu), niesprawdzone |
| statystyki | „z 1 meczów” | „z 1 meczu” | odmiana | zmienione (testy, build) |
| pulpit | „Twój rating, ostatnie 1” | „…z ostatniego meczu” | odmiana | zmienione (testy, build) |
| demki rywala | „23 rund” | „23 rundy” | odmiana | zmienione (testy, build) |
| wartości pro | „z 1 demek” | „z 1 demki” | odmiana | zmienione (testy, build) |
| „Demki pro” | „za mało danych (0 z 5 graczy)” | „za mało rund na gracza…” | wygląda na błąd | zmienione (testy), niesprawdzone |
| feed zabójstw | „świat → gracz” | „śmierć bez zabójcy” | niezrozumiałe | zmienione, niesprawdzone |
| menu i nagłówki | „Mecze” / „Wyniki” / „Dodaj wynik” | „Mecze”, „Dodaj mecz” | trzy nazwy tego samego | naprawione (aplikacja: nagłówek, przycisk); zostało „Wróć do wyników” (`MatchDetailPage.tsx:43`) |
| rywale | „Rywale” / „Przeciwnicy” | „rywal” wszędzie | dwie nazwy | częściowo: „przeciwnik” nadal w formularzach, opisach, veto, statystykach |
| tabela graczy i analiza | nick z konta / nick z demka | wszędzie nick z drużyny | jedna osoba wygląda na dwie | otwarte |
| panel integracji | „Nie działa” | „Nieskonfigurowane” | sugerowało awarię | naprawione (test i aplikacja) |
| wnioski o zakupach | „0/4 wygranych na semi-eco” | „Semi-eco: 0 z 4 wygranych” | czytelniej | zmienione (testy backendu), niesprawdzone |
| panel integracji (`DiscordChannelsCard.tsx:29`) | „Terminarz meczów: … i wyniki.” | przenieść „wyniki” do „Ogłoszeń” | wyniki idą na „Ogłoszenia” (`TeamNotifications.cs:34`) | otwarte |

Żargon („entry”, „retake”, „force”) uznano za zrozumiały dla drużyny. Pełnego przeglądu wszystkich komunikatów błędów (`*Errors.cs`) nie zrobiono. Powiadomienia Discord w logu były po polsku i czytelne (prawdziwych kanałów nie testowano).

---

## 5. Analiza AI

### Dlaczego nie ma oceny zewnętrznego modelu ani kosztu na mecz

Decyzją z 2026-12-25 płatne i zewnętrzne AI są wykluczone, także na próbę. Integrację z zewnętrznym dostawcą usunięto z kodu w `bccda23`. Aplikacja używa reguł i własnego modelu na własnym serwerze, więc **koszt zewnętrznego AI na mecz to 0 zł**. W czasie testu przeglądarka łączyła się tylko z API aplikacji i magazynem plików, a na zewnątrz tylko z logowaniem Discord (M-01). Kosztu samego serwera nie mierzono.

### Wnioski z D1

| wniosek | liczby | prawdziwy? | konkretny? | do zastosowania? |
|---|---|---|---|---|
| pełne zakupy | 6/13 | tak | numery rund | słabo: nie mówi, co było źle |
| otwarcia na T | 1/11 | tak (R16 to samobójstwo) | tak | tak, to temat na trening, ale bez wskazania gracza |
| otwarcia na T Mid | 75% przegranych (3 z 4) | liczby rund spójne, strefa niesprawdzona | tak | mała próba |
| retake | 0/5 | tak | tak | tak, da się ćwiczyć |
| semi-eco | 0/4 | tak | średnio | słabo: mała próba, przegrana jest tu częsta |
| po plancie | 3/4 wygrane | tak | tak | pochwała |
| anti-eco | 3/3 | tak | tak | pochwała |
| force | 2/3 | tak | tak | pochwała |
| pistolówki | 2/2 | tak | tak | pochwała |

Ocena „do zastosowania” to opinia testera. Ćwiczenia są dopiero w zakładce „Raport”, nie przy wnioskach w panelu rund. Notatki z testów mówią o „7 wnioskach”, a wymieniają więcej pozycji (patrz tabela); nie da się tego dziś rozstrzygnąć.

**Język CS:** zrozumiały. Po `11cac08` tytuły zakupów brzmią lepiej („Semi-eco: 0 z 4 wygranych”). Opis przy force nadal brzmi niezgrabnie: „Rundy, w których kupiliście force buyu” (`MatchInsightRules.Economy.cs:40-41, 104`).

### Czego reguły nie zauważyły, a widać w danych

1. Pomszczanie: 10 z 88 zgonów (11%), rywale 23%.
2. Clutche: 1/14.
3. Wejścia jednego z zawodników: 3/9.

### Reguły: słabe punkty

- Małe próby trafiają do „Do poprawy” bez informacji o pewności.
- Jedno przegrane anti-eco daje wniosek negatywny (`MatchInsightRules.Economy.cs:80-87`; z kodu, w D1 nie wystąpiło).
- Wniosek o otwarciach nie mówi, kto je przegrywa.

### Gotowość własnego modelu

| wymaganie | próg | stan w teście |
|---|---|---|
| różne mecze | co najmniej 100 | 1 prawdziwy (licznik pokazywał 7, patrz M-08) |
| rundy | co najmniej 2000 | 23 unikalne |
| mecze w części testowej (do włączenia) | co najmniej 30 | 0 |
| demka na mapę | 15 **zalecane** (7 map = 105) | 1 |

Model nie jest gotowy i **jego jakości nie da się ocenić**: treningu nie uruchomiono. Kod podziału danych, progu włączenia i anonimizacji wygląda poprawnie (M-11: przegląd kodu i testy). Bez włączonego modelu sekcji „Kluczowe momenty” nie widzi ani trener, ani zawodnik (M-10).

Koszt dojścia do progu: sama analiza ok. 10–20 min dla 105 demek (szacunek z 11 s na demko, 2 równolegle). Głównym kosztem jest ręczne pobieranie i rozpakowywanie demek; czasu pobierania i wysyłki przez internet nie zmierzono.

### Propozycje

1. Dodać reguły o pomszczaniu, clutchach i wejściach.
2. Oznaczać małą próbę (np. „za mało rund na ocenę” poniżej ustalonego progu).
3. Przy wnioskach pokazywać zawodnika i ćwiczenie.
4. Pokazać zawodnikom wybrane uwagi trenera.
5. Naprawić licznik treningu, zanim zacznie się zbierać demka.

---

## 6. Czasy i kliknięcia

Wszystko lokalnie (localhost) i na `0f185b1`. Czasów przez internet nie mierzono.

| czynność | czas | kliknięcia |
|---|---|---|
| „Dodaj wynik” z D1, całość (wysyłka + analiza + 95%) | 10,2 / 9,0 / 8,8 s, mediana 9,0 | — |
| w tym wysyłka | ok. 2,4 s | — |
| ręczne wgranie przez użytkownika (1 próba) | wybór pliku 4,4 s, wysyłka ok. 2 s, analiza 11,2 s | 5 do zapisu + wybór pliku w oknie systemu; 6. do otwarcia meczu |
| rywal z demka do raportu | ok. 16 s | 4 |
| import taktyki | ok. 7,6 s | 6 |
| dołączenie demki do meczu | ok. 16,8 s (z kolejką) | — |
| demko pro | ok. 11 s | ok. 3 na paczkę |
| pierwsza klatka powtórki | 55 / 17 / 23 ms | 1 |
| płynność powtórki (1x/2x/4x) | średnia klatka 5,6 ms, najgorsza do 28 ms, 0 klatek powyżej 50 ms | — |

Po `11cac08` mecz otwiera się sam po zapisie, więc powinno wystarczyć 5 kliknięć. Nie zmierzono tego ponownie.

---

## 7. Niesprawdzone

### Poprawki z `11cac08` niesprawdzone w działającej aplikacji

Warto je przeklikać przed kolejnymi PR-ami:

- komunikaty braku sieci i błędu ogólnego (U-07),
- opis „śmierć bez zabójcy” (R-06),
- błąd i limit tytułu zadania (E-06),
- „Tu grasz Ty” i etap „Kończenie analizy” (U-01),
- „Porzuć analizę” (U-05),
- kolumna „Rating HH” (S-05),
- powiązanie FACEIT przy matchmakingu (U-04),
- brak pliku osi czasu (R-11),
- teksty „Demki pro” (M-09),
- wybierak godziny (E-02),
- błąd live-update w konsoli (E-09),
- odmiany i tytuły wniosków (sekcja 4).

### Poza zasięgiem testów

| co | dlaczego |
|---|---|
| zerwane, „wiszące” łącze (U-07) | narzędzia nie symulują trybu offline |
| dogrywka (R-05) | D1 jej nie ma |
| Nuke, Dust2, Inferno i decoye w odtwarzaczu (R-07) | brak demek; z kodu decoyów nie ma, a Dust2 i Inferno nie mają pozycji |
| boty z SteamID 0 (S-02) | brak w D1 |
| strefy mapy (S-08, M-02) | brak niezależnego źródła |
| gracz ze składu po obu stronach (S-06) | tylko jedno konto ze SteamID jest w demku |
| stara analiza bez osi czasu (R-11) | nie dało się wskazać takiej w bazie |
| wydarzenie przez północ (E-02) | brak czasu |
| filtry i sortowanie (E-04) | brak czasu |
| ręczne granaty, materiały, pula map, veto (E-05) | brak czasu |
| długie listy 50+ (E-06) | brak danych i czasu |
| pełne przejście Tab i przeciąganie (E-07) | brak czasu |
| wygasła sesja (E-10) | wymagała ponownego logowania |
| wszystkie komunikaty błędów (T-02) | pełnego przeglądu nie zrobiono |
| build produkcyjny (E-09) | testowano tryb deweloperski |
| trening i jakość modelu | za mało danych |
| prawdziwy telefon, PWA, wolne łącze, produkcyjny magazyn, prawdziwy Discord, dwie osoby naraz | poza zakresem lokalnych testów |
| `/security-review` | ta diagnoza nie była audytem bezpieczeństwa |

### Sprawy poboczne w środowisku lokalnym

Nie sprawdzałem ich ponownie przy pisaniu raportu.

- **Porty 5433 (baza) i 9000 (magazyn plików) są otwarte na wszystkich interfejsach**, więc mogą być dostępne z sieci lokalnej. `docker-compose.yml` ma już `127.0.0.1`, ale działające kontenery powstały wcześniej. Źródło: obserwacja z fazy planu, powtórzona w kontrolach końcowych testów. `docker compose up -d` je odtworzy (dane są na wolumenach).
- **SeaweedFS ma zajęte 10/10 wolumenów**, więc nowy bucket nie może zapisywać. Źródło: log „No writable volumes and no free volumes left” z testu U-01b.
- Po testach zostały: baza `harnashub_qa`, bucket w oryginalnym magazynie i zatrzymany kontener `harnashub-s3-qa`.

---

## 8. Proponowana kolejność poprawek

Tylko rzeczy otwarte i częściowe. Każdy PR z testami.

| PR | zakres | ID | gotowe, gdy |
|---|---|---|---|
| 1 | KAST, entry, śmierci po rundzie, teamkille | S-04, S-08, S-02, S-05 | na D1 KAST zgadza się z `indep-D1-anon.txt`, entry K = D = liczba rund (lub opisany wyjątek), Gracz 2 ma 14 śmierci |
| 2 | widoczny błąd osi czasu | U-01b | przy niedziałającym magazynie widać ostrzeżenie przed i po zapisie |
| 3 | sprawdzanie plików demek | U-09, O-02 | ucięte demko daje ostrzeżenie; pusty, `.txt` i `.zip` nie są wysyłane; `.DEM` działa; pominięty plik ma komunikat |
| 4 | dołączanie i podmiana demki | U-14 | po dołączeniu jest 5 wierszy statystyk; niezgodny wynik lub mapa są zgłoszone; podmiana przelicza statystyki |
| 5 | nietracenie pracy | U-06, U-07, U-05 | odświeżenie ostrzega lub wraca do zadania; błąd ma „Spróbuj ponownie”; po restarcie nie ma `harnashub-demo-*` |
| 6 | duplikaty | U-08, M-08 | drugi zapis D1 ostrzega; licznik treningu liczy D1 raz |
| 7 | odtwarzacz | R-06, R-07, R-10, R-11, R-04 (auto-przejście) | brak przyszłych zabójstw w feedzie; ostatnia klatka pokazuje graczy; brak pliku daje 404 i jasny komunikat |
| 8 | wnioski | M-03, M-04, M-05 | są wnioski o pomszczaniu, clutchach i wejściach; mała próba oznaczona; zawodnik widzi wskazane uwagi trenera |
| 9 | teksty i drobiazgi | sekcja 4, U-01 (data), U-13, O-01, M-06, M-09, U-12 | jedno słowo „rywal”; data bez FACEIT jest świadomie wybrana; 0:999 odrzucone; wyszarzone przyciski mówią dlaczego |

PR 2 jest mały i może iść przed PR 1.

### Decyzje dla Ciebie

1. **Stare statystyki po naprawie KAST:** przeliczyć zapisane mecze czy zostawić? Plików demek aplikacja nie przechowuje; czy da się przeliczyć z zapisanych osi czasu, nie sprawdzono.
2. **Ucięte demko:** odrzucać czy przyjmować z ostrzeżeniem?
3. **Demko niezgodne z wpisanym wynikiem:** nadpisywać po potwierdzeniu, czy tylko ostrzegać?
4. **Duplikat meczu:** ostrzegać czy blokować?
5. **Reguły:** jakie nowe wnioski i od ilu rund próba jest wystarczająca?
6. **Uwagi trenera:** czy zawodnicy mają je widzieć, wszystkie czy wybrane?
7. **Nick:** drużynowy czy z demka?
8. **Feed zabójstw:** ukrywać przyszłe zabójstwa zawsze czy dać przełącznik?
9. **Wyniki na Discordzie:** zostają na „Ogłoszeniach” (popraw opis) czy mają iść na „Terminarz meczów” (popraw kod)?
10. **Data meczu bez FACEIT:** data pliku jako podpowiedź czy wymagany wybór?
11. **Własny model:** czy zbierasz ręcznie ponad 100 demek, czy odkładasz model?
12. **Środowisko:** czy odtworzyć kontenery (porty) i czy usunąć `harnashub_qa`, bucket QA i kontener `harnashub-s3-qa`?
