# Wdrożenie — HarnasHub

## Model: jeden deploy, jeden URL

Backend (ASP.NET Core) serwuje zbudowany frontend jako pliki statyczne (`wwwroot/`, patrz `Program.cs`) — nie ma osobnego hostingu frontendu. Dla drużyny to jest optymalne: gracz dostaje **jeden link** (np. `https://harnashub.up.railway.app`), otwiera go na telefonie, loguje się i instaluje jako PWA. Zero CORS-owych niespodzianek, jeden certyfikat HTTPS, jedna rzecz do zapamiętania.

Cały ten model jest zbudowany i **przetestowany lokalnie** — `Dockerfile` w root repo buduje frontend (Node) i backend (.NET) w jednym obrazie; kontener uruchomiony lokalnie poprawnie serwował SPA, API i manifest PWA z jednego portu. Logowanie to **Discord OAuth2** (zero haseł) — przetestowane end-to-end na prawdziwym koncie Discord: redirect → zgoda na Discordzie → callback → JWT → dashboard.

## Hosting — rekomendacja: Railway

| Element | Wybór | Dlaczego |
|---|---|---|
| Backend + frontend | Railway (deploy z `Dockerfile`) | Jedna platforma, jeden branch do deployu, automatyczny HTTPS i domena `*.up.railway.app`, prosty custom domain później |
| Baza danych | Railway Postgres (plugin) | Ten sam projekt/dashboard, `DATABASE_URL` wstrzykiwany automatycznie, nie trzeba osobnego konta na Neon/Supabase |
| Pliki (demka, osie czasu meczów) | Bucket S3-compatible (np. Cloudflare R2; lokalnie SeaweedFS z `docker-compose.yml`) — zmienne `S3__*` poniżej, patrz `docs/ARCHITECTURE.md` | Demki 100–300 MB nie mogą trafiać do bazy; klient wgrywa je prosto do bucketa przez presigned URL |

Render jest równoważną alternatywą (też wspiera deploy z Dockerfile + managed Postgres) — wybór między nimi to głównie kwestia darmowego limitu/UI, mechanika ta sama.

## Krok po kroku (Railway)

1. Railway → **New Project** → **Deploy from GitHub repo** → wskaż `HarnasHub`. Railway wykryje `Dockerfile` w root i zbuduje z niego.
2. **Add a plugin → PostgreSQL** w tym samym projekcie. Railway sam ustawi zmienną `DATABASE_URL`.
3. W ustawieniach serwisu backendu dodaj zmienne środowiskowe (Railway zamienia `:` na `__` w nazwach zmiennych .NET). Pełna lista kluczy w jednym pliku: [`.env.example`](../.env.example) — to szablon, nie zapisuj w nim prawdziwych wartości:

   | Zmienna | Wartość |
   |---|---|
   | `ConnectionStrings__Database` | zbuduj z danych Postgresa Railway: `Host=...;Port=...;Database=...;Username=...;Password=...` (Railway pokazuje te dane w zakładce Postgresa) |
   | `Jwt__Secret` | **nowy, losowy sekret min. 32 znaki** — nigdy nie ten z `appsettings.Development.json` |
   | `Jwt__Issuer` | `HarnasHub` |
   | `Jwt__Audience` | `HarnasHub.Client` |
   | `Jwt__ExpiryMinutes` | `43200` (30 dni — tyle samo co lokalnie; krótsza wartość wymusza ponowne logowanie po każdym wygaśnięciu tokenu, co bez odświeżania sesji łatwo pomylić z problemem przy deployu) |
   | `Discord__WebhookUrl` | **fallback** — webhook używany przez każdy kanał, któremu nie ustawiono własnego (Ustawienia kanału → Integracje → Webhooks → New Webhook → Copy URL). Wystarczy ten jeden, jeśli chcecie wszystko na jednym kanale |
   | `Discord__Webhooks__Announcements` | webhook kanału **Ogłoszenia** — nowe wydarzenia (poza meczami), zadania, zwykłe przypomnienia i zapisane wyniki meczów |
   | `Discord__Webhooks__MatchSchedule` | webhook kanału **Terminarz meczów** — tylko nadchodzące mecze (dodanie/zmiana/usunięcie) i przypomnienia o nich |
   | `Discord__Webhooks__DemoReview` | webhook kanału **Analiza demek** — podsumowanie po dołączeniu przeanalizowanej demki do wyniku meczu |
   | `Discord__Webhooks__OpponentScouting` | webhook kanału **Scouting rywali** — odprawa przed meczem |
   | `DiscordOAuth__ClientId` | Client ID aplikacji Discord (Developer Portal → OAuth2) |
   | `DiscordOAuth__ClientSecret` | Client Secret tej samej aplikacji — **traktuj jak hasło** |
   | `DiscordOAuth__RedirectUri` | `https://<twoja-domena-railway>/api/auth/discord/callback` — musi być **dokładnie** taki sam jak Redirect URI dodany w Discord Developer Portal |
   | `DiscordOAuth__FrontendCallbackUrl` | zostaw puste — w tym modelu frontend i backend są na jednym originie |
   | `DiscordOAuth__RequiredGuildId` | ID Waszego serwera Discord (patrz niżej, jak go znaleźć) — **bez tego każdy z Discorda mógłby się zalogować** (poza `Development` puste daje ostrzeżenie w logu przy starcie) |
   | `SteamOpenId__ReturnUrl` | `https://<twoja-domena-railway>/api/steam/link/callback` — włącza „Połącz ze Steam”. Musi to być ten sam adres, z którego gracze otwierają aplikację (ciasteczko sesji należy do tego adresu), `https`, bez parametrów; zły format zatrzymuje start. Puste = łączenie wyłączone (widać w Panelu admina → Integracje). W Steam niczego nie trzeba rejestrować i nie potrzeba klucza API |
   | `SteamOpenId__FrontendUrl` | zostaw puste — frontend i backend są na jednym originie |
   | `Reminders__LookaheadMinutes` | `60` |
   | `Reminders__CheckIntervalSeconds` | `60` |
   | `Reminders__MissingAnswersHoursBefore` | `24` — ile godzin przed wydarzeniem wypisać na Discordzie osoby bez odpowiedzi (`0` = wyłączone) |
   | `Reminders__MatchBriefingHoursBefore` | `24` — ile godzin przed meczem wysłać na Discorda odprawę z raportu rywala (`0` = wyłączone) |
   | `Frontend__BaseUrl` | publiczny adres aplikacji, np. `https://<twoja-domena-railway>` — używany do linku do raportu w odprawie (puste = bez linku) |
   | `S3__Endpoint` | Adres API bucketa S3-compatible (np. Cloudflare R2). Bez konfiguracji `S3__*` `IFileStorage.IsConfigured` = false — funkcje oparte na storage (presigned upload demek, osie czasu meczów, demki rywala, tła tablic analiz) są niedostępne; status widać w Panelu admina → Integracje. Origin tego adresu trafia też do `connect-src` i `img-src` w CSP (CSP jest egzekwowane). Adres do presigned uploadu przyjmuje tylko plik o zgłoszonym rozmiarze (demka do 600 MB, tło tablicy do 10 MB) |
   | `S3__AccessKey` | Klucz dostępu do bucketa — **traktuj jak hasło** |
   | `S3__SecretKey` | Klucz tajny bucketa — **traktuj jak hasło** |
   | `S3__BucketName` | Nazwa bucketa (lokalnie `harnashub`) |
   | `NadeVideos__TeamLimitMb` | `2048` (opcjonalne) — łączny limit miejsca na filmy granatów w MB. Filmy trafiają do tego samego bucketa (`nade-videos/`) i wymagają `S3__*`; nagłówek CSP `media-src` dopuszcza adres z `S3__Endpoint` |
   | `Jobs__DemoConcurrency` | `2` (opcjonalne) — ile demek parsuje się równolegle; parsowanie jest pamięciożerne, nie podnoś bez zapasu RAM. Limit dotyczy wszystkich analiz razem; demki pro analizują się po jednej, więc przy `2` mecz drużyny nie czeka za paczką demek pro. Pomiar jednej analizy demki pro (253 MB, 23 rundy, build Release w kontenerze, jeden komputer): proces ma ok. 215 MB przed analizą i 270–290 MB w szczycie, a czas to 15–17 s. Kontener pokazuje w szczycie ok. 450–465 MB, bo dolicza pamięć podręczną pliku tymczasowego, którą system zwalnia w razie potrzeby (przy limicie 300 MB analiza też się udała). Przy 0,5 GB ustaw `1`, bo zapas jest mały; przy 1 GB `1` to bezpieczny wybór, bo dwóch analiz naraz ani większych demek nie zmierzono |
   | `Jobs__FaceitConcurrency` | `2` (opcjonalne) — równoległe zadania FACEIT |
   | `Jobs__RetentionDays` | `7` (opcjonalne) — po ilu dniach zakończone zadania są usuwane z bazy |
   | `Faceit__ApiKey` | Klucz serwerowy FACEIT Data API v4 ([developers.faceit.com](https://developers.faceit.com) → App Studio → API Keys → Server side) — **traktuj jak hasło**. Bez niego aplikacja działa, ale raport rywala nie pobiera danych z FACEIT |
   | `Faceit__DownloadsApiToken` | (opcjonalne) Token z uprawnieniem Downloads API — przyznaje go FACEIT po wniosku ([fce.gg/downloads-api-application](https://fce.gg/downloads-api-application), odpowiedź do ~30 dni) — **traktuj jak hasło**. Bez niego demki rywala wgrywa się ręcznie; z nim raport rywala ma przycisk „Pobierz automatycznie” (wymaga też `Faceit__ApiKey` i skonfigurowanego S3) |
   | `Faceit__SyncIntervalHours` | `6` (opcjonalne) — co ile godzin odświeżać w tle rywali z meczem w najbliższych dniach |
   | `Faceit__UpcomingEventDays` | `7` (opcjonalne) — ile dni do przodu sprawdzać zaplanowane mecze |
   | `VoiceRecording__BotToken` | (opcjonalne) Token bota nagrywającego rozmowy na Discordzie — **traktuj jak hasło**. Puste = nagrywanie wyłączone, reszta działa bez zmian. Wymaga też `DiscordOAuth__RequiredGuildId` i `S3__*`. Zakładanie bota: „Bot nagrywający rozmowy” niżej |
   | `VoiceRecording__RetentionDays` | `30` (opcjonalne) — po ilu dniach od końca nagranie jest usuwane, chyba że ktoś je zachował |
   | `VoiceRecording__TeamLimitMb` | `5120` (opcjonalne) — łączny limit miejsca na nagrania w MB; po przekroczeniu nowe nagranie nie rusza |
   | `RAILWAY_DEPLOYMENT_DRAINING_SECONDS` | `30` — tylko z botem nagrywającym: daje mu czas na dosłanie nagrania przed wyłączeniem starej wersji |
   | `ASPNETCORE_ENVIRONMENT` | `Production` |

   `Cors__AllowedOrigins` **nie jest potrzebne** w tym modelu — frontend i backend są na tym samym originie (domyślna lista jest pusta; `http://localhost:5173` jest tylko w `appsettings.Development.json`).

   Kontener działa jako użytkownik bez uprawnień roota. Każde środowisko (produkcja, staging, lokalne) musi mieć **osobny bucket**: aplikacja co godzinę kasuje z niego demki i nieużywane tła tablic starsze niż 24 h, a „nieużywane” ocenia po własnej bazie. Pod `training/` leżą osie czasu demek pro i `training/player-key` — tajny klucz łączący graczy między demkami. **Nie usuwaj go**: bez niego nie da się dodać kolejnych demek pro (naprawa: usunąć demki pro w panelu admina i wgrać je ponownie). Nie nakładaj na `training/` reguł cyklu życia kasujących pliki.

   **Zabezpieczenie przed wspólnym bucketem.** Każda baza zapisuje w buckecie znacznik `system/owners/<tożsamość bazy>.json` (tożsamość pochodzi z samego PostgreSQL, więc nie przenosi się z kopią danych). Sprzątanie i usuwanie plików meczów, demek rywala, tła tablic i filmów działa tylko wtedy, gdy znacznik w buckecie jest jeden i należy do tej bazy. W przeciwnym razie aplikacja niczego nie kasuje, pisze ostrzeżenie w logu i pokazuje je menedżerowi w panelu admina. Dzieje się tak, gdy z bucketa korzysta inne środowisko, gdy w nieoznaczonym buckecie są pliki meczów nieznanych tej bazie, gdy baza wygląda na przywróconą z kopii (także po migracji na nowy serwer Postgresa lub nową wersję główną) albo gdy znacznika nie da się odczytać. Po upewnieniu się, że bucket należy tylko do tego środowiska, menedżer przypisuje go przyciskiem w panelu admina; pliki, których ta baza nie zna, skasuje wtedy najbliższe sprzątanie. Zabezpieczenie nie chroni przed środowiskiem działającym na starszej wersji aplikacji, która znaczników nie zna — osobny `S3__BucketName` pozostaje wymagany. Nie usuwaj `system/` regułami cyklu życia.

4. Deploy. Migracje EF Core aplikują się **automatycznie przy starcie** (patrz `Program.cs` — `dbContext.Database.MigrateAsync()`), więc nie trzeba ręcznie odpalać `dotnet ef database update` na produkcji.
5. Railway nada domenę `https://<nazwa>.up.railway.app` — to jest link, który dostają gracze. Custom domena (np. `hub.harnasiesport.pl`) — do dodania później w ustawieniach serwisu, gdy będzie potrzebna.

## Discord OAuth — dokończenie konfiguracji dla produkcji

Aplikację Discord (Client ID/Secret) już masz założoną z testów lokalnych — trzeba tylko:

1. **Discord Developer Portal → Twoja aplikacja → OAuth2 → Redirects** → dodaj **drugi** redirect (obok tego z `localhost`, nie zamiast):
   ```
   https://<twoja-domena-railway>/api/auth/discord/callback
   ```
2. **Znajdź ID swojego serwera Discord** (potrzebne do `DiscordOAuth__RequiredGuildId`): w aplikacji Discord włącz Tryb Dewelopera (Ustawienia użytkownika → Zaawansowane → Tryb dewelopera), potem kliknij prawym na nazwę serwera drużyny na liście serwerów → **Kopiuj identyfikator serwera**.
3. Bez `RequiredGuildId` appka **działa, ale pozwala zalogować się dowolnemu kontu Discord** (jako Gość, bez dostępu do danych) — dla appki wewnętrznej drużyny to ustaw od razu.

## Bot nagrywający rozmowy (opcjonalny)

Bot wchodzi na kanał głosowy po `/startharnas` i zapisuje osobny plik dla każdej osoby. Projekt i zasady: [VOICE-RECORDING.md](VOICE-RECORDING.md). Bez `VoiceRecording__BotToken` nic nie łączy się z Discordem.

1. [Discord Developer Portal](https://discord.com/developers/applications) → **New Application**, np. „HarnasHub Nagrywanie”. To osobna aplikacja, nie ta od logowania.
2. **Bot** → wyłącz **Public Bot**. **Privileged Gateway Intents** zostaw wyłączone.
3. **Bot → Reset Token** → skopiuj i od razu wklej w Railway: serwis aplikacji → **Variables** → `VoiceRecording__BotToken`. Nie wklejaj tokena do czatu, repo ani zrzutów ekranu. Po wycieku kliknij **Reset Token**, stary przestaje działać od razu.
4. **OAuth2 → URL Generator** → zakres `bot`, uprawnienia **View Channels**, **Send Messages**, **Connect** → otwórz adres i dodaj bota na serwer drużyny.
5. Na prywatnym kanale głosowym dodaj rolę bota z tymi samymi trzema uprawnieniami. Bot pisze na czacie kanału, że nagrywa; gdy nie może tego napisać, nie nagrywa.
6. Dodaj `RAILWAY_DEPLOYMENT_DRAINING_SECONDS=30`. **Static Outbound IPs** musi być wyłączone, bo głos idzie po UDP.
7. Panel admina → Integracje → „Nagrywanie rozmów na Discordzie”: powinno być „Włączone”. Gdy nie jest, karta podaje powód. Po pierwszym nagraniu pokazuje też, czy dźwięk jest w porządku.

- **Każde środowisko ma osobnego bota** (albo staging bez tokena). Dwa środowiska z jednym botem wyrzucają się nawzajem z kanału.
- **Pamięć:** bot potrzebuje dodatkowych kilkudziesięciu MB (szacunek, niezmierzone). Zalecane 1 GB; przy 0,5 GB ustaw `Jobs__DemoConcurrency=1`.
- **Pliki** leżą w buckecie pod `voice/`. Nie nakładaj tam reguł cyklu życia: trwające nagranie składa się z wielu małych plików, a zachowane nagrania mają zostać na stałe.
- **Lokalnie na Windows** brakuje biblioteki szyfrującej (obraz Dockera pobiera ją sam). Pobierz `libdave-Windows-X64-boringssl.zip` z [wydania v1.3.0](https://github.com/discord/libdave/releases/tag/v1.3.0) i połóż `libdave.dll` obok `HarnasHub.Api.dll`. Bez niej aplikacja działa, a panel mówi, czego brakuje.

## Przed wdrożeniem „Połącz ze Steam” — sprawdź duplikaty SteamID64

Migracja `AddSteamLinking` zakłada unikalny indeks na `Users.SteamId64`. Jeśli dwa konta mają ten sam numer, migracja **przerywa się bez zmiany danych**, a nowa wersja aplikacji nie wstaje (migracje idą przy starcie). Przed wdrożeniem uruchom na bazie produkcyjnej zapytanie tylko do odczytu:

```sql
SELECT btrim("SteamId64") AS steam_id, count(*), string_agg("DisplayName", ', ')
FROM "Users" WHERE btrim("SteamId64") <> ''
GROUP BY 1 HAVING count(*) > 1;
```

Pusty wynik: można wdrażać. W przeciwnym razie ustal, do kogo należy każdy numer, i w obecnej wersji (Panel admina → Użytkownicy) wyczyść go na pozostałych kontach, a potem powtórz zapytanie. Gdy nowa wersja już się zatrzymała na tym błędzie, wróć na poprzedni deploy, popraw dane i wdróż ponownie.

Po wdrożeniu dotychczasowe wpisy działają dalej jako „niepotwierdzone”; gracze potwierdzają je przyciskiem w Ustawieniach.

## Jak Ty (i gracze) to przetestujecie po wdrożeniu

1. Otwórz link Railway na telefonie (Chrome na Androidzie / Safari na iOS).
2. Kliknij **„Zaloguj się przez Discord"** — logujesz się kontem Discord, nie tworzysz nowego hasła. Musisz być na serwerze Discord drużyny (patrz `RequiredGuildId` wyżej), inaczej dostaniesz błąd logowania.
3. **Instalacja jako PWA**:
   - Android/Chrome: powinno pojawić się „Dodaj do ekranu głównego" (albo ikonka instalacji w pasku adresu) — zaakceptuj, ikonka HarnasHub wyląduje na ekranie głównym.
   - iOS/Safari: Udostępnij → „Dodaj do ekranu początkowego".
4. Otwórz appkę z ikonki — powinna wystartować na pełnym ekranie, bez paska adresu przeglądarki.
5. Ty jako pierwszy zalogowany użytkownik musisz **ręcznie zmienić sobie poziom uprawnień na Manager w bazie danych** (Railway → Postgres → Query, albo `psql`), bo każde nowe konto startuje jako Gość (widzi tylko ekran „Poczekaj na przydzielenie roli"), a uprawnienia może zmieniać tylko Manager (i nie może zmienić własnych):
   ```sql
   UPDATE "Users" SET "AccessLevel" = 'Manager' WHERE "DiscordId" = 'twoje_discord_id';
   ```
   (Discord ID znajdziesz tak samo jak ID serwera w kroku wyżej — prawym klikiem na swój nick zamiast na serwer). Wyloguj się i zaloguj ponownie, żeby dostać token z nową rolą. Od tego momentu zarządzasz rolami reszty drużyny z poziomu UI (`/roster`).
6. Sprawdź **live-update**: otwórz appkę na dwóch urządzeniach (albo telefon + laptop) zalogowaną jako różni gracze, zmień dostępność na jednym — drugie powinno zaktualizować się samo, bez odświeżania.
7. Sprawdź **Discorda**: dodaj wydarzenie albo zadanie — wiadomość powinna przyjść na skonfigurowany kanał w ciągu kilku sekund.
8. Sprawdź **nagłówki bezpieczeństwa i CSP**: w konsoli przeglądarki nie powinno być naruszeń `Content-Security-Policy-Report-Only` (YouTube, avatary Discorda, upload do S3). Sesja żyje w ciasteczku HttpOnly: proxy musi przekazywać oryginalny nagłówek `Host` (Railway i Render to robią), inaczej zapisy i live-update dostaną 401. Aplikacja zakłada proxy platformy przed sobą (ufa `X-Forwarded-For`/`X-Forwarded-Proto`), więc limity zapytań (60/min na IP dla logowania przez Discorda, 30/min na użytkownika dla `POST /api/auth/refresh` i `/api/auth/logout-all`, 600/min na użytkownika globalnie; po przekroczeniu `429`) liczą się po prawdziwym IP klienta — nie wystawiaj kontenera bezpośrednio do internetu bez takiego proxy.

## Przeliczenie statystyk z demek

Po zmianie zasad liczenia statystyk (KAST, entry) stare mecze pokazują stare liczby, dopóki menedżer ich nie przeliczy: Panel admina → Statystyki → „Pokaż, co się zmieni” (podgląd, nic nie zapisuje) → kopia bazy (Railway → serwis Postgres → Backups) → „Zastosuj zmiany”. Wiersze poprawiane ręcznie lub pochodzące z innej demki są pomijane z podanym powodem. Nic nie przelicza się samo.

## Środowisko testowe (staging) — osobne od produkcji

Zanim coś z brancha `develop` wyląduje na `main` (czyli na produkcji, którą widzą gracze), warto przetestować to na osobnym, izolowanym środowisku. Railway ma to wbudowane jako **Environments** w ramach tego samego projektu — nie trzeba zakładać drugiego projektu ani konta.

### Jednorazowa konfiguracja

1. W projekcie Railway (dashboard projektu) → dropdown środowiska obok nazwy projektu → **New Environment** → nazwij `develop`. Nowe środowisko startuje **puste** — serwisy się nie kopiują automatycznie.
2. W pustym środowisku `develop` kliknij **„+ New"** → **GitHub Repository** → wskaż repo `HarnasHub`. Railway zdeployuje domyślny branch (`main`) — od razu potem wejdź w ten serwis → **Settings** → sekcja **Source** → zmień **Branch** na `develop`. Od tej pory każdy push/merge do `develop` odpala deploy tylko tutaj, produkcji nie rusza.
3. Tam samo „+ New" → **Database** → **PostgreSQL** — osobna, pusta baza tylko dla stagingu. **Nigdy nie współdziel bazy z produkcją.**
4. W serwisie backendu → **Settings** → **Networking** → **Generate Domain** — Railway nada osobny publiczny URL (np. `harnashub-develop-xxxx.up.railway.app`), inny niż produkcyjny.
5. W serwisie backendu → zakładka **Variables** → **Raw Editor** (wklejanie wielu zmiennych naraz) — te same klucze co w tabeli produkcyjnej wyżej, ale z dwiema różnicami:
   - `ConnectionStrings__Database` odwołuje się do **stagingowego** Postgresa przez składnię referencji Railway (samo podstawia wartość, nie trzeba kopiować ręcznie):
     ```
     Host=${{<nazwa-serwisu-postgres>.PGHOST}};Port=${{<nazwa-serwisu-postgres>.PGPORT}};Database=${{<nazwa-serwisu-postgres>.PGDATABASE}};Username=${{<nazwa-serwisu-postgres>.PGUSER}};Password=${{<nazwa-serwisu-postgres>.PGPASSWORD}}
     ```
   - `Jwt__Secret` — **inny, osobny sekret niż produkcyjny** (żeby token ze stagingu nie działał na produkcji i odwrotnie), np. `openssl rand -base64 32` lokalnie.
   - `DiscordOAuth__RedirectUri` wskazuje na domenę z kroku 4, nie na produkcyjną.
   - `SteamOpenId__ReturnUrl` tak samo: `https://<domena-stagingu>/api/steam/link/callback`.
   - `VoiceRecording__BotToken` — **inny bot niż na produkcji** albo puste.
   - `ASPNETCORE_ENVIRONMENT` = `Staging` (zamiast `Production`) — czysto informacyjne, ułatwia odróżnienie w logach.
   - Resztę (`DiscordOAuth__ClientId`/`ClientSecret`/`RequiredGuildId`, `Discord__WebhookUrl`) można zostawić takie same jak na produkcji, **ale rozważ osobny kanał/webhook na Discordzie dla powiadomień testowych** — inaczej każdy test zaśmieca prawdziwy kanał drużyny. Osobna aplikacja Discord (inny Client ID/Secret) też jest opcją, jeśli wolisz pełną izolację.
6. **Discord Developer Portal → Twoja aplikacja → OAuth2 → Redirects** → dodaj **trzeci** redirect (obok `localhost` i produkcji):
   ```
   https://<domena-stagingu>/api/auth/discord/callback
   ```
7. Deploy. Migracje aplikują się automatycznie na starcie, tak samo jak na produkcji — nowa baza dostaje pełen, aktualny schemat.
8. Pierwsze logowanie na stagingu ląduje jako Gość (nowa, pusta baza) — trzeba ręcznie nadać sobie Managera w **stagingowym** Postgresie, dokładnie tak samo jak w kroku 5 sekcji „Jak Ty (i gracze) to przetestujecie" wyżej, ale w nowej bazie.

### Workflow docelowy

Feature branch → merge do `develop` → auto-deploy na staging → testujesz sam na domenie stagingu → jak OK, merge `develop` → `main` → auto-deploy na produkcję.

### Koszt

Drugi komplet serwisów (backend + Postgres) działający równolegle liczy się do tego samego miesięcznego limitu Hobby planu Railway — realnie ~2× koszt przy stałym działaniu obu środowisk. Jeśli to problem, serwis stagingu można ręcznie zatrzymywać między sesjami testowymi (Railway → serwis → „Sleep"/pauza), zamiast trzymać go włączonego cały czas.

## Czego świadomie nie ma (i dlaczego)

- **Prawdziwe powiadomienia push** (natywny prompt o zgodę na telefonie) — wymagają VAPID + custom service workera; odłożone do momentu, gdy appka będzie realnie wdrożona i będzie na czym testować prawdziwe zezwolenia przeglądarki na urządzeniu.
- **Trwałe przechowywanie demek** — upload do S3-compatible bucketa działa (presigned URL, `S3__*`), ale plik `.dem` jest usuwany po analizie; w buckecie zostają tylko osie czasu meczów i rywali. `MatchResult.DemoUrl` to nadal zwykły link do zewnętrznie hostowanej demki. Trwałe trzymanie plików do pobrania to osobna decyzja (koszt storage).
