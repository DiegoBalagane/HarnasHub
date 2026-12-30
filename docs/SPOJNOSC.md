# Spójność ekranów — przegląd z perspektywy ról

Data: 2026-12-30. Przejście po kodzie (`app/routes`, `app/nav`, `features/`) dwa razy: jako Gracz oraz jako Manager, Trener i Gość. Aplikacji nie uruchamiano.

Nie powtarzam rzeczy naprawionych po [UX-AUDYT.md](UX-AUDYT.md).

**Status:** ⬜ do zrobienia · ✅ naprawione · 💡 propozycja do Twojej decyzji

## Waga wysoka

| Nr | Rola | Ekran | Problem | Poprawka | Status |
|---|---|---|---|---|---|
| S1 | Gracz | Rozwój (wszystkie puste stany) | Przycisk „Dodaj demkę” i teksty „Zaimportuj demkę” widzi zawodnik, który nie może dodawać wyników ani demek — ślepy zaułek. | Przycisk tylko dla trenera i managera; zawodnik czyta „Demki dodaje trener lub manager”. | ✅ |

## Waga średnia

| Nr | Rola | Ekran | Problem | Poprawka | Status |
|---|---|---|---|---|---|
| S2 | Wszyscy | Skład, Panel admina, komunikaty | Jedna rola ma trzy nazwy: „Zarządca”, „Manager”, „menedżer”. | Wszędzie „Manager”. | ✅ |
| S3 | Gość | Czekanie na dostęp | Brak następnego kroku: nie wiadomo, co zrobić i jak sprawdzić, czy rola już nadana. | Wskazówka „napisz do managera na Discordzie” i przycisk „Sprawdź ponownie”. | ✅ |
| S4 | Manager | Dzisiaj | Nic nie mówi, że nowe konta czekają na rolę. | Wiersz „Konta czekają na rolę: N” na karcie uwagi, z linkiem do Panelu admina. | ✅ |
| S5 | Trener, Manager | Kalendarz, Tablice, Materiały, Taktyki, Obecności | Puste stany bez następnego kroku; kadra czyta „dodaje je trener lub manager”, czyli o sobie. Filtry taktyk mówią „brak spełniających filtry”, gdy nie ma żadnej. | Osobny tekst dla kadry z konkretnym przyciskiem do kliknięcia; wyjaśnienie, czym jest tablica. | ✅ |
| S6 | Wszyscy | Playbook → Taktyki | „Moje zadania” w taktykach to coś innego niż „Zadania” w menu. | W taktykach „Moja rola”. | ✅ |
| S7 | Wszyscy | Pula map, Rywale, Dzisiaj, Rozwój | „3W · 1P · 0R” i „2W / 1L” — niezrozumiałe skróty, raz P, raz L. | „Wygrane 3 · Przegrane 1” (remisy tylko, gdy były). | ✅ |
| S8 | Wszyscy | Playbook → Statystyki | Żargon: „Win rate”, „Site A”, „bombsite”, „plant”. Pusty stan każe zawodnikowi dołączyć demkę. Sama nazwa „Statystyki” myli się ze statystykami graczy. | Proste polskie nazwy, zakładka „Statystyki map”, tekst zależny od roli z linkiem do Wyników. | ✅ |
| S9 | Wszyscy | Rywal → Mapy i veto, wydarzenie | Dwie podpowiedzi veto o podobnych nazwach bez informacji, czym się różnią. „Pewność: brak danych”. | „Rekomendowane veto (z FACEIT)” i „Asystent veto (z naszych danych)”; sam „brak danych”. | ✅ |
| S10 | Wszyscy | Dzisiaj → najbliższe wydarzenie | „Rywal: X” i „Raport rywala” wyglądają jak dwie różne rzeczy, a prowadzą na tę samą stronę. | „Profil rywala (X)”. | ✅ |
| S11 | Wszyscy | Rozwój → tabele | Skróty (K, D, ADR, KAST%, EntryK…) wyjaśnione tylko po najechaniu myszką; na telefonie wcale. | Rozwijana legenda „Co znaczą kolumny?” pod tabelami. | ✅ |
| S12 | Trener | Dzisiaj | Prośba o połączenie Steam dla statystyk, choć trener nie gra. | Ukryć dla trenera. | ✅ |
| S13 | Trener, Manager | Mecz → statystyki i nierozpoznani gracze | Na liście graczy są Goście i niegrający trener; pokazywane są nazwy z Discorda zamiast nicków. | Bez Gości (przy ręcznych statystykach też bez niegrającego trenera), z nickiem z gry. Pusty stan mówi, gdzie dołączyć demkę. | ✅ |
| S14 | Manager | Panel admina | Zakładki „Model” i „Statystyki” nie mówią, co robią. | „Model rund” i „Przeliczanie statystyk”. | ✅ |
| S15 | Wszyscy | Rywal → raport | „nas na FACEIT: 3” — niezrozumiałe. | „Naszych graczy z kontem FACEIT: 3”. | ✅ |
| S16 | Trener, Manager | Strona meczu | Zakładka „Raport” myli się z „Raportem rywala”. | „Raport trenera”. | ✅ |
| S17 | Gracz | Strona meczu bez demki | „Pojawią się po dołączeniu demki” — nie wiadomo, kto ma ją dołączyć. | Dopisać „Dołącza ją trener lub manager”. | ✅ |

## Waga niska — propozycje

| Nr | Rola | Ekran | Problem | Propozycja | Status |
|---|---|---|---|---|---|
| P1 | Wszyscy | Menu | „Info” nie mówi, co tam jest. | „Zasady i informacje” albo nazwy sekcji. | ✅ |
| P2 | Gracz | Ustawienia | Kolor i znak pinezki bez informacji, gdzie ta pinezka się pojawia. | Dopisać „widać ją w Playbook → Pozycje”. | ✅ |
| P3 | Wszyscy | Playbook → Granaty | „(własne wpisy; trener i manager wszystkie)” jest nieczytelne. | „Możesz zmieniać swoje wpisy.” dla zawodnika, nic dla kadry. | ✅ |
| P4 | Wszyscy | Arkusz meczu | „Nie ma takiego wydarzenia” bez drogi powrotnej. | Link do Kalendarza. | ✅ |
| P5 | Trener | Skład, formularz zadania | Niegrający trener jest wśród kolumn do przeciągania i wśród adresatów zadań. | Zdecydować, czy trener dostaje zadania; jeśli nie, ukryć. | ✅ |
| P6 | Trener | Dzisiaj → cele | Kadra widzi domyślnie „Moje”, co dla trenera jest puste. | Domyślnie „Drużyna” dla trenera. | ✅ |
| P7 | Wszyscy | Cele | Usunięcie celu bez potwierdzenia. | Dodać potwierdzenie. | ✅ |
| P8 | Wszyscy | Rozwój | „Rating HH” nic nie mówi. | „Ocena HarnasHub”. | ✅ |
| P9 | Trener | Edytor veto | „Decider” to żargon. | „Mapa decydująca”. | ✅ |
| P10 | Manager | Panel admina → model i przeliczanie | „Stare cechy”, „bucket”. | Przepisać prostym językiem. | ✅ |
| P11 | Trener, Manager | Rywal → raport | Gdy nie ma nadchodzącego meczu, nie ma przycisku planu i nie wiadomo dlaczego. | Dopisać „Dodaj mecz z tym rywalem w Kalendarzu, żeby utworzyć plan”. | ✅ |
| P12 | Wszyscy | Skuteczność taktyk | Przypis „pozycje z pierwszych 25 s, granaty z 40 s” jest techniczny. | „Porównujemy początek rundy.” | ✅ |
| P13 | Wszyscy | Playbook | Nazwa „Tablice” nie mówi, że chodzi o rysowanie na radarze. | „Tablice taktyczne” (jeśli zmieści się na telefonie). | ✅ |

Rozstrzygnięcia przy naprawie:

- P1: „Serwery i linki” (na tej stronie są adresy serwerów, linki i konfiguracje, zasad tam nie ma).
- P5: trener spoza głównej piątki nie jest adresatem zadań; w Składzie ma osobny blok pod kolumnami z opcją przeniesienia do głównego składu. Backend nadal przyjmie zadanie dla trenera.
- P6: karta celów jest w Rozwoju (nie na Dzisiaj). Kadra ma w niej widok „Drużyna”; niegrający trener zaczyna od niego.
- P13: „Tablice taktyczne” — zakładki na telefonie przewijają się w bok, więc się mieszczą.
