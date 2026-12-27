# Audyt UX — tydzień drużyny oczami kapitana (IGL)

Data przejścia: 2026-12-27. Role: Zawodnik, Trener, Manager (kapitan). Widoki: desktop 1366×768 (część przy ok. 1024 px) i mobile 375×812 (tylko Zawodnik).

## Jak testowałem i czego nie sprawdziłem

- Lokalnie: osobna baza testowa, konta testowe z JWT, jedna prawdziwa demka (Anubis, 23 rundy).
- Przez interfejs: logowanie testowe, dodanie treningu, odhaczenie zadania, przeglądanie ekranów, otwarcie formularzy (zadanie, veto, plan meczu), odtwarzacz 2D.
- Przez API (nie klikałem): pozostałe wydarzenia, dostępność, zadania, granaty, taktyka, notatka o rywalu, analiza demki i zapis wyniku. Kliknięć przy tych akcjach nie mierzyłem.
- **Niesprawdzone:** wgrywanie demki przez interfejs (253 MB, przeglądarka testowa przyjmuje pliki do 10 MB), integracja FACEIT, logowanie Discord i Steam, panel admina, mobile dla Trenera i Managera, konto Gościa.

## 1. Dziennik przejścia

### Dostępność i trening

| Co robiłem | Kliknięcia | Gdzie się zgubiłem / czego brakuje |
|---|---|---|
| Zawodnik: „gram dziś / jutro” na „Dzisiaj” | 1 | Bardzo dobre. |
| Zawodnik: cały tydzień (Kalendarz → Dostępność → „Cały tydzień dostępny”) | 3 | Dobre, jest też „Jak w zeszłym tygodniu”. |
| Kapitan: dodanie treningu na jutro 20:00 | 8 + tytuł | Nie ma powtarzania. Cotygodniowe treningi trzeba wpisywać po jednym. |
| Kapitan: kto dziś gra | 0 | Karta mówi „5 z 6”, pasek tygodnia pod nią „4/5”. Nie wiadomo, która liczba jest właściwa. |

### Przygotowanie pod rywala i veto

| Co robiłem | Kliknięcia | Gdzie się zgubiłem / czego brakuje |
|---|---|---|
| „Dzisiaj” → „Raport rywala” | 1 | Świetne. Wnioski „jak grają” z naszego meczu są konkretne. |
| Wydarzenie → „Sugestia asystenta” → asystent veto | 3 | Link prowadzi do zakładki „Profil”, gdzie asystenta nie ma. Trzeba zgadnąć, że jest w „Mapy i veto”. |
| Trener: zapis veto | ok. 4 na krok (liczone z formularza, dodałem jeden krok) | Brak szablonu BO1/BO3, każdy krok buduje się od zera. |
| Trener: plan meczu | 3 do otwarcia edytora | Lista taktyk i tablic działa. Nie ma w niej granatów ani materiałów. |

### Nauka granata i taktyki

| Co robiłem | Kliknięcia | Gdzie się zgubiłem / czego brakuje |
|---|---|---|
| Playbook → Granaty → film | 3 | Domyślnie otwierają się „Pozycje” z napisem „Wybierz mapę, aby ustawić pozycje”, choć zawodnik nie może ich ustawiać. Na telefonie filtry zajmują cały pierwszy ekran. |
| Playbook → Taktyki → mapa → taktyka | 4 | Opisy punktów są pod radarem, poza ekranem. Nie widać, który punkt jest mój. |
| „Umiem już ten smoke?” | — | Nie da się tego nigdzie zaznaczyć. |

### Analiza po meczu

| Co robiłem | Kliknięcia | Gdzie się zgubiłem / czego brakuje |
|---|---|---|
| Ostatni mecz → wnioski, rundy, odtwarzacz | 1–4 | Mocna strona apki: wnioski po polsku, ekonomia rund, odtwarzacz 2D. |
| Telefon: „Więcej” → „Mecze” → mecz | 3 | W porządku. W odtwarzaczu etykiety graczy nakładają się na siebie. |
| Trener: zakładka „Raport” → „Do przećwiczenia” | 2 | Ćwiczenia są, ale nie da się z nich od razu zrobić zadania. |

### Zadania i rozwój

| Co robiłem | Kliknięcia | Gdzie się zgubiłem / czego brakuje |
|---|---|---|
| Zawodnik: odhaczenie zadania (telefon) | 2 | Działa dobrze, zadanie przechodzi do „Czeka na trenera”. |
| Trener: co czeka na zatwierdzenie | 2 (Zadania → Drużyna) | „Dzisiaj” o tym nie mówi. Zakładka „Moje” trenera pisze „Trener doda je tutaj”. |
| Trener: przydzielenie zadania | 1 do formularza | Na liście zawodników jest Gość. |
| Zawodnik: „Rozwój” | 1 (desktop), 2 (telefon) | Jest ranking i historia, nie ma celu ani informacji, nad czym mam pracować. |

## 2. Problemy

✅ = wdrożone (gałąź `feat/ux-fixes`). F3 dodaje cykl jako osobne wydarzenia — całej serii nie da się usunąć jednym kliknięciem. F10 pokazuje brakujących tylko w aplikacji (bez wiadomości na Discordzie).

Nakład: S — do kilku godzin, M — 1–2 dni, L — więcej.

| # | Waga | Ekran | Plik | Poprawka | Nakład |
|---|---|---|---|---|---|
| P1 ✅ | wysoka | „Sugestia asystenta” w wydarzeniu otwiera zakładkę bez asystenta veto | `frontend/src/features/veto/components/EventVetoSection.tsx` | Linkować do `/opponents/report?name=…&tab=maps`. | S |
| P2 ✅ | wysoka | Gość „Gosc” na liście obecności wydarzenia i na liście przydziału zadań | `backend/src/HarnasHub.Application/Features/Calendar/GetEventAvailability/`, `frontend/src/features/tasks/components/AssignTaskForm.tsx` | Odfiltrować `AccessLevel.Guest`. | S |
| P3 ✅ | wysoka | „Dzisiaj” przy ok. 1024 px: tytuły zadań skrócone do „Ob e…”, „100%” i „1.11” łamią się na dwie linie | `frontend/src/features/dashboard/components/DashboardSummary.tsx`, `MyTasksCard.tsx`, `ResultCards.tsx` | Układ dwukolumnowy od `xl` albo termin pod tytułem. | S |
| P4 ✅ | średnia | „Skład dziś: 5 z 6” obok paska „4/5” | `frontend/src/features/dashboard/components/SquadCard.tsx`, `WeekStrip.tsx` | Liczyć obie liczby tak samo albo dopisać „+1 ławka”. | S |
| P5 ✅ | średnia | Trener nie widzi na „Dzisiaj” zadań czekających na zatwierdzenie | `frontend/src/features/dashboard/components/DashboardSummary.tsx` | Karta „Do zatwierdzenia (N)” dla sztabu. | S |
| P6 ✅ | średnia | Trener w „Zadaniach” ląduje na pustym „Moje” z tekstem „Trener doda je tutaj” | `frontend/src/features/tasks/components/TaskList.tsx` | Dla sztabu domyślnie „Drużyna”, inny tekst pustego stanu. | S |
| P7 ✅ | średnia | Telefon, „Rozwój”: kolumna „Rating HH” schowana za przewijaniem w bok | `frontend/src/features/stats/components/PlayerLeaderboard.tsx` | Rating jako druga kolumna, przypięta kolumna gracza. | S |
| P8 ✅ | średnia | Veto wpisuje się krok po kroku od zera | `frontend/src/features/veto/components/EventVetoEditor.tsx` | Przyciski „BO1” / „BO3” wstawiające gotową sekwencję. | S |
| P9 ✅ | średnia | Taktyka: opisy punktów poza ekranem pod dużym radarem | `frontend/src/features/tactics/components/TacticsTab.tsx` | Na desktopie radar obok listy, z ograniczoną wysokością. | M |
| P10 ✅ | średnia | Telefon, Granaty: filtry zajmują cały pierwszy ekran | `frontend/src/features/nades/components/NadeFilterBar.tsx` | Zwinąć filtry pod przycisk „Filtry”. | S |
| P11 ✅ | niska | Odtwarzacz 2D na telefonie: nakładające się nicki | `frontend/src/features/match-analysis/components/ReplayCanvas.tsx` | Skracać nicki lub rozsuwać etykiety. | M |
| P12 ✅ | niska | „3 punktów” zamiast „3 punkty” | `frontend/src/features/tactics/components/TacticList.tsx` | Odmiana liczebnika. | S |
| P13 ✅ | niska | Zawodnik czyta „aby ustawić pozycje” | `frontend/src/app/routes/PlaybookPage.tsx` | Tekst zależny od roli. | S |
| P14 ✅ | niska | Wniosek „potem 1/2 przegranych” jest niezrozumiały | `backend/src/HarnasHub.Application/Features/MatchAnalysis/Shared/MatchInsightRules.Economy.cs` | Napisać wprost, które rundy po pistolówce przegraliśmy. | S |
| P15 ✅ | niska | Ranking: K, D, A jako „28.0”, „13.0” | `frontend/src/features/stats/components/PlayerLeaderboard.tsx` | Bez miejsca po przecinku przy jednym meczu lub opisać jako średnie. | S |

## 3. Propozycje nowych funkcji i ulepszeń

Posortowane od najlepszego stosunku wartości do nakładu. Sprawdzone z `ROADMAP.md`.

| # | Propozycja | Jaki problem drużyny rozwiązuje | Co już mamy | Nakład |
|---|---|---|---|---|
| F1 ✅ | „Zrób z tego zadanie” przy punktach „Do przećwiczenia” w raporcie meczu | Wnioski z meczu kończą się na czytaniu | Raport trenera, zadania, numery rund | S |
| F2 ✅ | Karta „Wymaga Twojej uwagi” dla sztabu: zadania do zatwierdzenia, brak odpowiedzi, mecz bez planu i veto | Kapitan musi obchodzić kilka ekranów | „Dzisiaj”, zadania, plan meczu, veto | S |
| F3 ✅ | Treningi cykliczne (np. wt i czw 20:00 przez 8 tygodni) | Ręczne wpisywanie tego samego co tydzień | Kalendarz i formularz wydarzenia | M |
| F4 ✅ | „Umiem / ćwiczę” przy granacie i podgląd dla trenera, kto co umie | IGL nie wie, czy może wołać taktykę z danym smokiem | Biblioteka granatów, filmy, skład | M |
| F5 ✅ | Punkt taktyki przypisany do gracza lub roli i widok „moje zadania w taktykach na mapę” | Zawodnik nie wie, który punkt jest jego | Taktyki z punktami, role w składzie, powiązanie z granatami | M |
| F6 ✅ | „Ściąga na mecz”: jeden ekran na telefon z planem, veto, 3 wnioskami o rywalu i taktykami | Przed meczem informacje są w czterech miejscach | Plan meczu, veto, raport rywala | M |
| F7 ✅ | Przypomnienie na Discordzie o braku odpowiedzi na 24 h przed wydarzeniem, z nickami | Kapitan sam goni ludzi | Webhook, przypomnienia o wydarzeniach, dostępność | S–M |
| F8 ✅ | Cel rozwojowy zawodnika (np. KAST ≥ 70% przez 5 meczów) z paskiem postępu | „Rozwój” pokazuje liczby, ale nie mówi, nad czym pracować | Statystyki per mecz, historia gracza | M |
| F9 ✅ | Agenda treningu: lista punktów (taktyki, granaty, rundy z meczu) w wydarzeniu „Trening”, odhaczana w trakcie | Trening bez planu | Plan meczu (ta sama mechanika), granaty, odtwarzacz | M |
| F10 ✅ | Potwierdzenie „przeczytałem plan / taktykę” z listą, kto jeszcze nie | Trener nie wie, czy drużyna widziała plan | Plan meczu, SignalR, Discord | M |
| F11 ✅ | Komentarz do konkretnej rundy w odtwarzaczu, widoczny dla drużyny, z oznaczeniem gracza | Uwagi po meczu giną na czacie | Odtwarzacz 2D, rundy, zadania | L |
| F12 ✅ | Subskrypcja kalendarza (iCal) w telefonie | Zawodnicy zapominają o terminach bez otwierania apki | Wydarzenia | M (nowy publiczny endpoint z tokenem — wymaga przeglądu bezpieczeństwa) |

F3, F4, F5, F8, F10 i F11 prawdopodobnie wymagają migracji bazy.

## Co działa dobrze (nie ruszać)

- Odpowiedź „gram / nie gram” jednym kliknięciem i „Mój tydzień” na telefonie.
- Wnioski z demek o rywalu, z liczbą rund i poziomem pewności.
- Strona meczu: oś rund, ekonomia, clutche, odtwarzacz 2D.
- Na 375 px „Playbook → Taktyki” nie przewija się w bok (zmierzone tylko tam), dolny pasek jest czytelny.
