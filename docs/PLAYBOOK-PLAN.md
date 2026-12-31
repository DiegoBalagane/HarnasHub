# Playbook: przegląd i plan zmian

Data: 2026-12-31. Sesja P1 (tylko dokument). Wdrożenie: sesja P2, zakres w rozdziale 6.

Podstawa: kod na `develop` (`1aec9fa`). Aplikacji nie uruchamiałem i nie widziałem danych drużyny. „Puste” znaczy tu „w aplikacji nie ma na to miejsca”, a nie „nikt tego nie wpisał”. Liczby kliknięć policzyłem z kodu, nie zmierzyłem.

## 1. Wnioski

1. **Gracz nie znajdzie w 30 sekund „co mam robić na tej mapie”.** Odpowiedź jest rozłożona na trzy zakładki i dwie strony. Żaden ekran nie zbiera jej razem.
2. **Dane w większości już są**: pozycje z notatkami, role w taktykach, granaty z „Umiem / Ćwiczę”. Brakuje ekranu, który pokaże je razem.
3. **Naprawdę brakuje zasad gry drużyny**: ekonomia, anty-eco, retake, domyślne ustawienie, komunikacja. Dziś można je wpisać tylko w notatkę planu jednego meczu albo jako link w Materiałach.
4. **Osiem zakładek to za dużo.** Gracz potrzebuje pięciu. Pozycje i Pula map to części jednego ekranu mapy, a Tablice należą do Taktyk.

## 2. Test 30 sekund

Gracz wchodzi z telefonu i chce wiedzieć, co gra na Mirage.

| Krok | Co widzi | Problem |
|---|---|---|
| 1. Playbook | Siatka map | Mapa nie jest zapamiętana. Każde wejście z menu zaczyna od wyboru. |
| 2. Mirage | Pozycje CT, pinezki całej drużyny | Własna pinezka nie jest wyróżniona. Podpowiedź „Najedź na pinezkę” nie działa na telefonie. |
| 3. Strona T | Pozycje T | Drugi raz trzeba szukać siebie. Notatki są pod radarem, w kolejności bez „Ty” na początku. |
| 4. Taktyki | Lista wszystkich taktyk | Widok „Moja rola” jest schowany za przełącznikiem i nie jest domyślny. |
| 5. Moja rola | Wszystkie taktyki, T i CT razem, alfabetycznie | Nie widać, co jest na pistolówkę, a co na full. Nie da się wybrać strony. |
| 6. Granaty | Cała biblioteka mapy | Nie wiadomo, które granaty są potrzebne w moich taktykach. |

Wynik: minimum 6 dotknięć i trzy ekrany, a gracz i tak sam składa odpowiedź. **Test niezdany.**

Cel po P2: z menu do odpowiedzi najwyżej 2 dotknięcia, a ze „Ściągi na mecz” jedno.

## 3. Czego drużyna potrzebuje i co ma

✅ jest · 🟡 jest częściowo · ❌ nie ma

| Potrzeba | Stan | Gdzie jest dziś i czego brakuje |
|---|---|---|
| Pozycje startowe T/CT | 🟡 | Pinezka i notatka na gracza i stronę. Jest jedno ustawienie na stronę, bez wariantów (np. 2-1-2 i 3-1-1). |
| Nazwa pozycji („Kotwica B”) | 🟡 | Pole `Label` jest w bazie i na pinezce, ale **żaden formularz go nie ustawia** (`AddPositionControl.tsx` wysyła zawsze `null`). |
| Domyślne granie (default) | ❌ | Można zrobić taktykę o nazwie „Default”, ale nie da się jej odróżnić ani odfiltrować. |
| Wejścia na strefy | ✅ | Taktyki z momentami, rzutami i odtwarzaniem. |
| Pistolówki, eco, force, full, anty-eco | 🟡 | Ekonomia jest cechą taktyki i filtrem. Nie ma widoku „na co mamy taktykę, a na co nie”. |
| Zasady kupna (kiedy force, ile zostawić, kto dropi) | ❌ | Brak miejsca. |
| Retake | 🟡 | „Odbijanie” to tylko faza momentu, więc retake'ów nie da się znaleźć na liście. Brak zasad ogólnych. |
| Obrona po podłożeniu bomby | 🟡 | Tak samo: tylko faza momentu. |
| Callouty | 🟡 | Teksty na radarze w Pozycjach. Nie widać ich w Taktykach ani Granatach. Nie ma startowego zestawu. |
| Protokoły (kto prowadzi, co mówimy, timeouty) | ❌ | Najbliżej jest kategoria „Komunikacja” w Materiałach, ale to same linki. |
| Granaty | ✅ | Radar, film, „Umiem / Ćwiczę”. Brak listy „do nauczenia” dla gracza. |
| Przygotowanie pod rywala | ✅ | Raport rywala, veto, plan meczu, „Ściąga na mecz”. Zostaje w „Rywalach” i Kalendarzu; brakuje tylko linku do mapy. |
| Plan treningu | ✅ | Agenda w wydarzeniu. Link do granatu otwiera całą bibliotekę zamiast tego granatu. |
| Nasze słabe strony na mapie | ✅ | Statystyki map, wnioski z demek. |
| Czy drużyna to przeczytała | ✅ | Potwierdzenia przy taktyce i planie meczu. |

## 4. Zakładki: co zostaje, co się łączy

| Dziś | Ocena | Decyzja |
|---|---|---|
| Pozycje | Potrzebne, ale to tylko część odpowiedzi | Wchodzi do nowej zakładki **Mapa** |
| Pula map | Lista map ze statusem i bilansem, czyli to samo co siatka wyboru mapy, tylko z danymi. Po wybraniu mapy zostaje jedna karta na pustym ekranie | Zastępuje siatkę wyboru w zakładce **Mapa** |
| Taktyki | Rdzeń | Zostaje |
| Tablice taktyczne | Dubluje taktyki, gdy ktoś rysuje na nich ustawienie. Ma sens jako szybki szkic i zapis momentu z odtwarzacza | Trzeci widok w **Taktykach** |
| Granaty | Rdzeń | Zostaje |
| Z demek | Narzędzie sztabu, gracz go nie widzi. Nazwa nie mówi, że chodzi o demki pro | Zostaje dla sztabu, na końcu, jako **Z demek pro** |
| Statystyki map | Przydatne sztabowi po meczu, graczowi mniej | Zostaje, dalej w kolejności |
| Materiały | Lista linków bez filtra i mapy. **Nie da się poprawić ani usunąć wpisu** (nie ma tego także w API) | Zostaje na końcu, poprawki w propozycji Z8 |

Kolejność docelowa: **Mapa · Taktyki · Granaty · Statystyki map · Materiały** i dla sztabu **Z demek pro**.

Pozostałe dublowania:

- Skuteczność taktyk jest na karcie taktyki, w edytorze i w Statystykach map. Nie szkodzi, zostaje.
- Ten sam zakup ma różne nazwy: „Force buy / Full buy” (taktyki), „Force / Pełny zakup” (analiza), „Force / Full buy” (z demek). Trzeba ujednolicić (Z6).

## 5. Lista zmian

Nakład: S do kilku godzin, M 1–2 dni, L więcej (praca człowieka).

| # | Waga | Zmiana | Migracja | Nakład | Zakres |
|---|---|---|---|---|---|
| Z1 | wysoka | Zakładka „Mapa” z sekcją „Twoje zadania” | nie | M | **P2** |
| Z2 | wysoka | Mniej zakładek, stare linki działają | nie | S | **P2** |
| Z3 | wysoka | Zapamiętana mapa i linki ze „Ściągi na mecz” | nie | S | **P2** |
| Z4 | wysoka | Zasady drużyny: ekonomia, anty-eco, retake itd. | **tak**, nowa tabela | M | **P2** |
| Z5 | średnia | Nazwa pozycji i wyróżniona własna pinezka | nie | S | **P2** |
| Z6 | niska | Jedne nazwy zakupów, link do granatu z agendy | nie | S | **P2** |
| Z7 | średnia | Rodzaj taktyki: default, wejście, retake, po podłożeniu | **tak**, nowa kolumna | M | propozycja |
| Z8 | średnia | Materiały: edycja, usuwanie, filtr, mapa | **tak** dla mapy, reszta nie | S | propozycja |
| Z9 | średnia | Braki na mapie dla sztabu | nie | S | propozycja |
| Z10 | średnia | Granaty „do nauczenia” dla gracza, z terminem lub zadaniem | nie | M | propozycja |
| Z11 | niska | Callouty na radarze taktyk i granatów, startowy zestaw nazw | nie | M | propozycja |
| Z12 | niska | Kilka ustawień na stronę (warianty pozycji) | **tak** | L | propozycja |
| Z13 | niska | Plan pod rywala na konkretnej mapie | **tak** | L | propozycja |

### Propozycje (poza P2)

**Z7. Rodzaj taktyki.** Pusta kolumna `Tactic.Kind` (Default, Execute, Retake, PostPlant, Other) i filtr. Istniejące taktyki zostają bez rodzaju. Gotowe, gdy retake'i mapy widać po jednym kliknięciu. Pliki: `Core/Entities/Tactic.cs`, nowy enum, `Features/Tactics/{CreateTactic,UpdateTactic,GetTactics,ImportTacticFromDemo,Shared}`, `TacticList.tsx`, `AddTacticForm.tsx`, `TacticDetailsForm.tsx`, `SaveTacticForm.tsx`. Najlepszy kandydat na następną sesję po P2.

**Z8. Materiały.** `PATCH` i `DELETE /api/materials/{id}`, filtr po kategorii, opcjonalna mapa. Gotowe, gdy błędny link da się poprawić w aplikacji. Pliki: `Features/TrainingMaterials/`, `Endpoints/TrainingMaterials/`, `features/materials/`.

**Z9. Braki na mapie.** Karta dla sztabu w zakładce Mapa: „CT: 4 z 5 pozycji, brak taktyki na eco, 3 graczy bez roli w taktykach”. Gotowe, gdy każdy brak prowadzi do miejsca, w którym się go uzupełnia. Pliki: `features/playbook-map/`.

**Z10. Granaty do nauczenia.** Trener widzi, kto nie umie granatu ze swojej taktyki, i jednym kliknięciem robi z tego zadanie. Pliki: `features/nades/`, `features/tasks/components/AssignTaskForm.tsx`.

**Z11. Callouty wszędzie.** Teksty z radaru pozycji jako warstwa do włączenia w `TacticRadar.tsx`, `EditorRadar.tsx` i `NadeMapView.tsx`. Startowe nazwy wymagają ręcznego przygotowania współrzędnych; strefy z `MapZoneData.cs` są przybliżone i jest ich mało, więc nie wystarczą.

**Z12. Warianty ustawień.** Zmienia klucz pozycji (dziś jedna na gracza, mapę i stronę). Zanim się to zrobi, warto sprawdzić, czy nie wystarczą taktyki typu Default z Z7.

**Z13. Plan pod rywala na mapie.** Dziś plan meczu to jedna notatka na wydarzenie. Przy BO3 przydałaby się notatka na mapę. Po P2 sprawdzić, czy „Ściąga” z linkami do map nie wystarcza.

## 6. Zakres P2

Zmiany **Z1–Z6**. Jedna migracja, tylko nowa tabela. Istniejących danych nic nie zmienia ani nie usuwa.

Jeśli zabraknie miejsca w sesji, kolejność pracy to Z2, Z1, Z3, Z5, Z6, Z4. Z4 jest niezależne i można je wtedy w całości przenieść; nie zostawiać go w połowie.

### Z1. Zakładka „Mapa”

Nowa domyślna zakładka, `tab=overview`.

**Bez wybranej mapy:** karty z Puli map (`MapPoolOverview`) zamiast `MapGrid`. Nazwa i zdjęcie na karcie to przycisk wyboru mapy, nie link w linku. „Taktyki (N)” i „Status” działają jak dziś. Filtr typu meczu zostaje, pod kartami zdanie „Wybierz mapę, aby zobaczyć swoje zadania.”.

**Z wybraną mapą**, od góry:

1. Pasek: status w puli, bilans, notatka trenera do mapy. Jedna linia, na telefonie dwie. Dla sztabu przycisk „Status” (istniejący `MapPoolEntryForm`).
2. Przełącznik strony CT / T, wspólny dla całego ekranu, w adresie jako `side`. Bez parametru: CT.
3. **„Twoje zadania”**:
   - pozycja: nazwa miejsca i notatka,
   - role w taktykach tej strony, pogrupowane po ekonomii w kolejności pistolówka, eco, force, full, anty-eco. Na taktykę jeden wiersz: nazwa, „Grasz: …” i opis zadania. Dotknięcie otwiera taktykę,
   - „Twoje granaty”: granaty z biblioteki podpięte do Twoich rzutów i punktów, bez powtórzeń, z przyciskami „Umiem / Ćwiczę”. Rzuty bez wpisu w bibliotece zostają tylko w taktyce.
4. „Zasady” (Z4).
5. „Pozycje drużyny”: dzisiejszy `MapRadarView`, ze stroną z góry, bez własnego przełącznika.

Szczegółowe momenty zostają w Taktyki → Moja rola; tu ma być skrót.

**Puste stany:**

- Gracz bez pozycji i roli: „Trener nie przypisał Ci jeszcze zadań na tej stronie.” i niżej zasady oraz pozycje drużyny.
- Pusta jest tylko część (np. sama pozycja): ta część znika, bez osobnego komunikatu.
- Sztab bez własnych zadań: sekcja „Twoje zadania” jest ukryta.

**Backend:** do `MyTacticTaskDto` dochodzą `Economy` i `NadeEntryId`. Dziś jest tylko tytuł granatu, a tytuły mogą się powtarzać. Bez migracji.

**Pliki:**

- nowe: `frontend/src/features/playbook-map/components/{MapOverviewTab,MyMapTasks,MyMapNades}.tsx`, `frontend/src/features/playbook-map/myMapTasks.ts` (czyste grupowanie) i testy,
- `frontend/src/app/routes/PlaybookPage.tsx`,
- `frontend/src/features/map-strategy/components/MapRadarView.tsx` (strona jako prop) i test,
- `frontend/src/features/map-pool/components/{MapPoolOverview,MapPoolCard}.tsx`,
- `frontend/src/services/tacticsApi.ts`,
- `backend/src/HarnasHub.Application/Features/Tactics/GetMyTacticTasks/*`, `Features/Tactics/Shared/` (DTO), `backend/tests/HarnasHub.Tests/Application/Features/Tactics/MyTacticTasksTests.cs`.

**Gotowe, gdy:**

- gracz z pozycją i rolą widzi obie na jednym ekranie po wybraniu mapy, a na 375 px pierwsze zadanie jest widoczne bez przewijania (sprawdza T1),
- zmiana strony zmienia naraz zadania, granaty, zasady i pozycje,
- zadanie przypisane do roli (nie do osoby) też się pokazuje,
- ten sam granat w dwóch taktykach jest na liście raz.

### Z2. Mniej zakładek

- Lista zakładek: `overview` Mapa, `tactics` Taktyki, `nades` Granaty, `stats` Statystyki map, `materials` Materiały, `best` Z demek pro (sztab).
- **Tablice:** `tab=boards` nadal jest poprawnym adresem, ale podświetla zakładkę Taktyki. Przełącznik w Taktykach ma trzy pozycje: Wszystkie, Moja rola, Tablice. „Tablice” ustawia `tab=boards`, pozostałe `tab=tactics`. Dzięki temu parametr `board` i przyciski w nagłówku działają bez zmian.
- Otwarta taktyka nadal zajmuje cały ekran i nie pokazuje przełącznika.
- Dla gracza bez parametru `mine` zostaje „Wszystkie”, bo jego skrót jest teraz w zakładce Mapa.

Stare adresy:

| Adres | Prowadzi do |
|---|---|
| `tab=positions` (także z `map`), `/map-strategy` | Mapa, z mapą z adresu |
| `tab=pool`, `/maps` | Mapa bez wybranej mapy: cała pula |
| `tab=pool&map=X` | Mapa X |
| `tab=boards`, `board=…`, `/analysis-boards` | Taktyki → Tablice |
| `tab=best` u gracza, nieznane `tab` | Mapa |

**Pliki:** `PlaybookPage.tsx`, `PlaybookPage.test.tsx`, `PlaybookActions.tsx`, `AppRouter.tsx`, `features/tactics/components/TacticsTab.tsx` i test, tekst w `TacticList.tsx` („zapisz ją z zakładki „Z demek””), tekst o pinezce w ustawieniach („widać ją w Playbook → Pozycje” → „Playbook → Mapa”).

**Gotowe, gdy:** gracz widzi 5 zakładek, sztab 6, a każdy adres z tabeli otwiera to, co obiecuje.

### Z3. Zapamiętana mapa i linki

- Ostatnio wybrana mapa zapisuje się w `localStorage`. Klucz dodać do `STORAGE_KEYS`.
- Wejście na `/playbook` bez parametrów używa zapamiętanej mapy. Adres z parametrem `map`, `tab`, `tactic` lub `board` ma pierwszeństwo i sam niczego nie podstawia. Wybór „Wszystkie mapy” czyści pamięć.
- `/maps` i `tab=pool` zawsze pokazują całą pulę.
- „Ściąga na mecz”: karta „Twoje zadania na mapach” z przyciskiem na mapę. Mapy z veto (`Pick` i `Decider`, w kolejności); gdy veto nie ma, mapy taktyk z planu; gdy i ich nie ma, karta się nie pokazuje. Link: `/playbook?tab=overview&map=X`.
- Linki do taktyk z planu meczu i z podpowiedzi mają `map`, aby nagłówek nie pokazywał „Mapa: wszystkie”.

**Pliki:** `PlaybookPage.tsx`, `constants/index.ts`, `features/match-sheet/MatchSheet.tsx` (i nowy test), `features/game-plan/components/GamePlanSection.tsx`.

**Gotowe, gdy:** drugie wejście w Playbook od razu pokazuje ostatnią mapę, a ze „Ściągi” do zadań na mapie jest jedno dotknięcie.

### Z4. Zasady drużyny (migracja)

Krótkie teksty, które trener pisze raz, a każdy widzi na mapie.

**Tematy** (`PlaybookRuleTopic`), z podpowiedzią w pustym polu:

| Temat | Etykieta | Strona | Podpowiedź |
|---|---|---|---|
| `DefaultCt` | Domyślna obrona | CT | Kto gdzie, kiedy rotujemy, kto zostaje. |
| `DefaultT` | Domyślny atak | T | Jak zaczynamy, co zajmujemy, kiedy wchodzimy. |
| `Economy` | Kupno | obie | Kiedy force, ile zostawiamy, kto dropi. |
| `AntiEco` | Anty-eco | obie | Jak gramy na słabo uzbrojonych, na co uważać. |
| `Retake` | Odbijanie strefy | CT | Na kogo czekamy, kto rzuca, kiedy odpuszczamy. |
| `PostPlant` | Po podłożeniu | T | Gdzie stoimy, kto trzyma granaty. |
| `Comms` | Komunikacja | obie | Kto prowadzi, co mówimy, kiedy timeout. |

**Dane:** nowa tabela `PlaybookRules`: `Id`, `MapName` (puste = wszystkie mapy), `Topic`, `Text` (do 1000 znaków), `UpdatedByUserId`, `UpdatedAtUtc`. Enumy jako tekst, jak w `MapPoolEntryConfiguration`. Dwa indeksy unikalne z filtrem: `(MapName, Topic)` gdy mapa jest podana i `(Topic)` gdy pusta.

**Zasada pokazywania:** wpis dla mapy zastępuje wpis ogólny tego samego tematu. Przy wpisie ogólnym jest dopisek „wszystkie mapy”.

**API:** `GET /api/playbook-rules?mapName=X` dla członków drużyny zwraca wpisy ogólne i wpisy tej mapy, każdy ze swoim `mapName`; wybór właściwego robi frontend. `PUT /api/playbook-rules` (`mapName` lub `null`, `topic`, `text`) dla trenera i managera; pusty tekst usuwa wpis. Zmiana wysyła temat na żywo `playbook-rules`.

**Ekran:** w zakładce Mapa lista tematów dla wybranej strony. Gracz widzi tylko wypełnione; gdy nie ma żadnego, sekcja znika. Sztab widzi wszystkie, a puste jako „+ Dodaj”. Edycja w oknie: pole tekstu i wybór „Ta mapa / Wszystkie mapy”. Zmiana tego wyboru wczytuje tekst z tamtego miejsca; przy niezapisanych zmianach najpierw pytamy (`confirmAction`). Zwykły tekst z podziałem na linie, bez formatowania.

**Pliki:**

- backend: `Core/Entities/PlaybookRule.cs`, `Core/Enums/PlaybookRuleTopic.cs`, `Infrastructure/Database/Configurations/PlaybookRuleConfiguration.cs`, `ApplicationDbContext.cs`, `IApplicationDbContext.cs`, migracja `AddPlaybookRules`, `Application/Features/PlaybookRules/{GetPlaybookRules,SetPlaybookRule,Shared}/`, `Api/Endpoints/PlaybookRules/`, testy. Wzór: `Features/MapPool`,
- frontend: `services/playbookRulesApi.ts`, `constants/index.ts`, `services/realtime.ts`, `features/playbook-map/components/{MapRules,MapRuleForm}.tsx`, `features/playbook-map/hooks/usePlaybookRules.ts`, `features/playbook-map/ruleLabels.ts`,
- `docs/ARCHITECTURE.md`: jeden akapit.

**Gotowe, gdy:** trener wpisuje „Kupno” raz i widać je na każdej mapie; wpis dla Mirage zastępuje je tylko na Mirage; usunięcie wpisu Mirage przywraca ogólny; gracz nie może zapisać (403); dwa wpisy tego samego tematu i mapy nie mogą powstać.

### Z5. Pozycje: nazwa miejsca i „Ty”

- Edytor pinezki ma dwa pola: „Nazwa miejsca” (do 50 znaków, istniejące `Label`) i „Co robić” (dzisiejsza notatka). Usunięcie notatki nie kasuje nazwy.
- Własna pinezka ma podpis „TY”, tak jak w `TacticRadar.tsx`.
- Lista pod radarem pokazuje graczy z nazwą lub notatką, zalogowany pierwszy. To także zastępuje podpowiedź „Najedź na pinezkę”, której na telefonie nie da się użyć.

**Pliki:** `features/map-strategy/components/{PositionNoteEditor,MapRadar,PlayerPin,MapRadarView}.tsx`, `MapRadarView.test.tsx`.

**Gotowe, gdy:** trener może wpisać „Kotwica B”, a gracz widzi to na pinezce, na liście i w „Twoich zadaniach”.

### Z6. Drobne

- Nazwy zakupów wszędzie jednakowe: Pistolówka, Eco, Semi-eco, Force, Full, Anty-eco. Zmieniają się tylko etykiety, nie wartości. Pliki: `features/tactics/labels.ts`, `features/match-analysis/labels.ts` (skróty w siatce rund bez zmian), `features/best-plays/labels.ts` i testy, które sprawdzają te teksty.
- Punkt agendy z granatem otwiera ten granat: `/playbook?tab=nades&q=<tytuł>`, tak jak w `NadeResult.tsx`. Tytuł brać z punktu agendy; jeśli jest zmieniony względem granatu, wyszukać granat po `targetId`. Plik: `features/agenda/components/AgendaSection.tsx`.

**Gotowe, gdy:** ten sam zakup ma tę samą etykietę w Taktykach, „Z demek pro”, tabeli zakupów w Statystykach map i na stronie meczu (zdania wniosków układa backend, to zakres A2), a link z agendy pokazuje właściwy granat.

### Czego P2 nie robi

- Nie zmienia edytora taktyk, generatora „Z demek pro” ani obliczeń w Statystykach map.
- Nie rusza ekranów analizy meczu poza nazwami zakupów. Sesja A3 może zmieniać te same etykiety, więc przy konflikcie obowiązują nazwy z Z6.
- Nie dodaje gotowych treści zasad. Pisze je trener.

### Dla T1: co sprawdzić w przeglądarce

1. Gracz: menu → Playbook → odpowiedź „gdzie stoję i co gram” na CT i T, telefon i desktop.
2. Wszystkie adresy z tabeli w Z2, także jako gracz.
3. Ściąga na mecz: z veto, bez veto z taktykami w planie, bez obu.
4. Zasady: ogólna, nadpisana dla mapy, usunięta.
5. Trener: przesuwanie pinezek nadal działa po przeniesieniu do zakładki Mapa.

## 7. Uzupełnienia z P2

Wdrożone: Z1–Z6. Miejsca, w których plan nie rozstrzygał:

- **Pinezka bez nazwy i opisu** liczy się jako przypisane zadanie: „Twoja pozycja” mówi, że miejsce pokazuje pinezka „TY” na radarze.
- **Taktyka, w której mam tylko punkty** (bez miejsca „Grasz”), pokazuje nazwę i pierwszy opis.
- **Zapamiętywana jest każda oglądana mapa**, także otwarta z linku. Czyści ją tylko „Wszystkie mapy”.
- **Adres z `board` lub `tactic` bez `tab`** jest uzupełniany o `tab=boards` / `tab=tactics`.
- **Nowa zasada**: Kupno, Anty-eco i Komunikacja zaczynają od „Wszystkie mapy”, pozostałe tematy od „Ta mapa”. Przy istniejącym wpisie wybrane jest miejsce, z którego pochodzi.
- **Edytor pozycji** ma jeden przycisk „Zapisz” dla nazwy i opisu.
- **„Ściąga na mecz”**: karta z mapami stoi pod veto, nad planem. Sam veto z banami liczy się jako brak veto.
- **Linki z „mapą”** dostały plan meczu i „Z demek pro” (to drugie miało już wcześniej). Punkty agendy z taktyką nie znają mapy i zostały bez zmian.
- **Nazwy zakupów**: także metryka „Bilans w rundach full”. Raport rywala („pełny zakup” w zdaniach o tendencjach) nie był na liście i został.

