# Przegląd interfejsu (sesja U1)

Stan z gałęzi `develop` (210ba15). Aplikacja uruchomiona lokalnie na osobnej bazie testowej; ekrany i okna
oglądane jako Manager, Trener, Gracz, Gość i osoba niezalogowana przy szerokościach 360, 768 i 1440 px.
Po poprawkach obejrzano ponownie tylko wybrane zmienione ekrany. Testów nie uruchamiano.

Status: **[x]** naprawione, **[P]** propozycja (wymaga decyzji, nowej funkcji albo większej przebudowy).

## Całość aplikacji

- [x] Przełączniki segmentowe przy 360 px: tekst wychodził poza podświetlenie i nachodził na sąsiedni.
- [x] Ta sama liczba miała trzy nazwy: „rating”, „Ocena HarnasHub”, „Średni rating” — teraz „ocena (HarnasHub)”.
- [x] Liczby bez odmiany: „1 meczów”.
- [x] Listy wyboru i pola daty bez podpisu (termin zadania, data wpisu frekwencji, mapa i rodzaj granatu).
- [x] Dolne menu: licznik przy „Więcej” zasłaniał kropki.
- [P] W tabelach i zakładkach „Gracz / Gracze”, w rolach „Zawodnik” — wybrać jedno słowo.

## Dzisiaj

- [x] Karta „Forma”: „70 %” łamało się na dwie linie.
- [x] Lista zadań: termin ściskał tytuł — stoi teraz pod tytułem.

## Kalendarz i dostępność

- [x] Agenda: „Czwartek, 31 Grudnia” — wielkie litery w środku daty.
- [x] Agenda: typ i miejsce wydarzenia stały poza jego kartą.
- [x] Agenda pokazywała tylko bieżący miesiąc: 31.12 nie było widać stycznia. Teraz 30 dni do przodu.
- [x] Widok tygodnia przy 360 px: łamane daty, ucięta dostępność („3/5 …”).
- [x] „Mój tydzień”: przyciski „Wszystkie / Robocze / Weekend” bez słowa, co robią.
- [x] Siatka drużyny: ostatni wiersz miał ucięte pola od dołu.
- [x] „Notatki w tym tygodniu” powtarzały tę samą notatkę dla każdego dnia.
- [x] Przycisk „Dziś” niższy niż strzałki obok.
- [x] Lista obecności w wydarzeniu: dopisek „z dnia” niezrozumiały.
- [P] Widok tygodnia przy 360 px: w kaflach mieści się tylko godzina (nazwa po dotknięciu).

## Zadania

- [x] Przycisk „Zaliczone” brzmiał jak status, a jest akcją („Zalicz”).
- [x] „Czeka na weryfikację” i „Czeka na trenera” to to samo — „Czeka na zatwierdzenie”.
- [x] Zaliczone zadanie przy 360 px: samotne „⋯” w osobnym wierszu.
- [x] Moje zadania przy 360 px: ucięty tytuł i ściśnięty link do materiału.

## Mecze i mecz

- [x] 360 px: nazwy rywali ucięte.
- [x] Menu i okno mówiły „Edytuj wynik”, a dodaje się „mecz”.
- [x] Tabela graczy przy 1440 px wystawała o kilka pikseli.
- [x] Raport trenera bez demek pro: puste sekcje „Co poszło źle / dobrze”.
- [x] „Trendy graczy”: to samo zdanie o braku danych przy każdym graczu, z błędną odmianą.
- [x] Lista zabójstw pokazywała nazwy plików broni (`m4a1_silencer`, `galilar`).
- [x] Nagrania przy 360 px: opis ściśnięty przez plakietkę „Zniknie za 30 dni”.
- [x] Strona „Nagrania” bez powrotu do meczów.
- [x] „Kto to jest?” było także przy osobach już rozpoznanych („Zmień osobę”).
- [P] Pasek rund przy 360 px ma przyciski szerokości 17 px (te same rundy są na liście w zakładce „Rundy”).
- [P] Mały „×” do wykluczania gracza z analizy.

## Rywale

- [x] Kafel rywala przy 360 px: bilans raz obok nazwy, raz pod nią; długa nazwa ucięta.
- [x] „Nadchodzące mecze” w profilu wyglądały jak zwykły tekst, choć są linkami.
- [x] Lista demek: „wgrana · wgrano 31.12”.
- [x] Asystent veto: liczby typu „+62”, „-100” bez wyjaśnienia.
- [x] „0 notatek” — niepotrzebny szum.

## Rozwój

- [x] Pasek postępu celu wyglądał jak niestylowany element przeglądarki.
- [x] Historia meczów bez nagłówka; daty łamały się na 3 linie.
- [x] Filtr zaawansowanych „Wszystkie” — nie było wiadomo, czego dotyczy.
- [x] Wykres formy z jednym meczem nic nie mówił — teraz krótka podpowiedź.
- [P] Historia meczów od najstarszego — rozważyć od najnowszego.

## Playbook

- [x] Materiały przy 360 px: tytuł łamał się w środku słowa.
- [x] Kafle granatów nierównej wysokości — dziury w siatce.
- [x] Statystyki map: „clutchy” obok „Clutche”, „0/0 rund (—) · 0 meczów”, pojedynki w dwóch kolumnach bez odstępu.
- [x] „Z demek pro”: „Zmień” i „Generuj” różnej wysokości.
- [x] Podgląd taktyki bez graczy: pusty nagłówek „Kto co robi”.

## Skład, panel, ustawienia

- [x] „+ role” po angielsku.
- [x] Karty składu alfabetycznie — trener wypadał między zawodnikami. Teraz: skład, ławka, trener.
- [x] Panel: „Nadaj: Manager” dawało pełne uprawnienia jednym kliknięciem — teraz pyta o potwierdzenie.
- [x] Kolor pinezki: sam „×” 16 px zamiast przycisku „Bez koloru”.
- [P] Manager i trener widzą skład dwa razy (tablica i karty) — można połączyć.
- [P] Nick: „Użyj nazwy z Discorda” i „Usuń nick” dają prawie to samo — można zostawić jeden.

## W porządku

Logowanie i błąd logowania, ekran Gościa, menu „Więcej”, Serwery i linki, Frekwencja, strony „nie znaleziono”,
stany ładowania i błędów z „Spróbuj ponownie”, okna dodawania wydarzenia, urlopów, veto i planu meczu.
