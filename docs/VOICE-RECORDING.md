# Nagrania głosu z Discorda: projekt

Stan na 2026-12-31. Cel: gdy gramy mecz i siedzimy na kanale głosowym, rozmowa nagrywa się sama, a każdy mówiący ma osobną, podpisaną ścieżkę. Dokument jest instrukcją dla sesji **G2** (bot) i **G3** (API i ekrany).

## 1. Decyzja w skrócie

- **Założenie się potwierdza.** Discord wysyła botowi osobny strumień na osobę i podaje, do kogo należy (`user_id` + `ssrc`). `User.DiscordId` już mamy, więc nie potrzeba rozpoznawania głosu.
- **Biblioteka: NetCord** (.NET 10, MIT), w tym samym procesie co aplikacja. Zapisujemy gotowe ramki Opus, bez dekodowania i ponownego kodowania.
- **Nagrywamy tylko osoby, które się zgodziły** (jedno kliknięcie, raz). Reszta nie trafia do pliku.
- **Pliki:** jedna ścieżka Ogg Opus na osobę w R2, usuwana po 30 dniach.
- **Ryzyko:** odbiór głosu działa, ale nikt nie gwarantuje jego stabilności (punkt 2). Funkcja jest dodatkiem: gdy padnie, reszta aplikacji działa bez zmian.
- **Czego jeszcze nie sprawdzono:** odbioru na żywym kanale. Próba na żywo nie odbyła się w G1 (brak ludzi), więc robi ją **G2 na stagingu**, przed oddaniem funkcji (punkt 4).

## 2. Czy bot może odbierać głos

| Pytanie | Odpowiedź | Źródło |
|---|---|---|
| Osobny strumień na osobę? | Tak. Serwer głosowy domyślnie wysyła głos każdego z kanału, a Speaking (opcode 5) wiąże `ssrc` z `user_id` | [Voice Connections](https://docs.discord.com/developers/topics/voice-connections) |
| Czy szyfrowanie E2E (DAVE) blokuje bota? | Nie, ale bot musi je obsługiwać. Od 1.03.2026 Discord wspiera tylko rozmowy E2E, a klient bez DAVE dostaje kod 4017. Bot jest zwykłym uczestnikiem grupy i ma klucze | [Voice Connections](https://docs.discord.com/developers/topics/voice-connections), [kody zamknięcia](https://docs.discord.com/developers/topics/opcodes-and-status-codes) |
| Czy można nie dostawać głosu wybranej osoby? | Tak. Media Sink Wants (opcode 15) wyłącza wysyłanie danego `ssrc` do bota | [Voice Connections](https://docs.discord.com/developers/topics/voice-connections) |
| Czy odbiór jest oficjalnie wspierany? | **Nie w pełni.** Protokół jest opisany, ale discord.js pisze, że stabilności odbioru nie gwarantuje | [README @discordjs/voice](https://cdn.jsdelivr.net/npm/@discordjs/voice@0.19.2/README.md) |
| Czy ktoś robi to na dużą skalę? | Tak, bot Craig (nagrywanie wielościeżkowe, otwarty kod, ISC), także przez DAVE | [CraigChat/craig](https://github.com/CraigChat/craig) |

**Ryzyka**

1. Discord zmienia protokół głosu, a wtedy nagrywanie stoi do czasu aktualizacji biblioteki. Tak było w marcu 2026 (wymóg DAVE).
2. Przy wejściu i wyjściu osoby DAVE wymienia klucze i pojedyncze ramki mogą przepaść.
3. **Regulamin.** Nie udało się odczytać aktualnej Developer Policy (strona blokuje automatyczny odczyt). Wyszukiwarka pokazuje wersję z 8.07.2024: dane tylko w zakresie potrzebnym funkcji i szacunek dla rezygnacji użytkownika. Przepisu wprost o nagrywaniu głosu nie znaleziono. Przed włączeniem na produkcji przeczytaj [Developer Policy](https://support-dev.discord.com/hc/en-us/articles/8563934450327-Discord-Developer-Policy).
4. **Prawo.** Głos to dane osobowe, a w drużynie mogą być osoby niepełnoletnie. Stąd zgoda przed nagraniem, krótki czas trzymania i usuwanie na żądanie. Za niepełnoletnich zgodę potwierdza rodzic (poza aplikacją). To nie jest porada prawna.

## 3. Porównanie bibliotek

Stan wydań i zgłoszeń z GitHuba, NuGeta i npm z 2026-12-31, sposób odbioru sprawdzony w kodzie źródłowym.

| | **NetCord** | Discord.Net | DSharpPlus.Voice | discord.js + @discordjs/voice |
|---|---|---|---|---|
| Wersja | 1.0.0-beta.32 (5.12.2026) | 3.20.2 (8.10.2026) | 5.0.0-nightly | 14.29.0 + 0.19.2 (13.03.2026) |
| Platforma | .NET 10 | .NET, działa z naszym 10 | **.NET 11** (my mamy 10) | osobny proces Node ≥ 22.12 |
| Licencja | MIT | MIT | MIT | Apache-2.0 |
| DAVE | tak, libdave 1.3.0 | tak, od 3.19.0 | tak | tak (`@snazzah/davey`) |
| Co oddaje przy odbiorze | surowe ramki Opus, numer i czas RTP | tylko PCM (zawsze dekoduje) | PCM albo własny odbiornik | ramki Opus; numer i czas RTP dopiero w wersji rozwojowej |
| Poradnik odbioru | tak, z nagrywaniem | przykładowy projekt | tak | tak, z zastrzeżeniem o stabilności |
| Problemy | wersja beta, API może się zmieniać; libdave trzeba dołączyć samemu | w 2026 naprawiano brak dźwięku przy > 1 osobie ([#3269](https://github.com/discord-net/Discord.Net/issues/3269)) i ucięte ramki ([#3262](https://github.com/discord-net/Discord.Net/issues/3262)); otwarta poprawka DAVE ([#3306](https://github.com/discord-net/Discord.Net/pull/3306)) | głos tylko w wydaniach nocnych | poprawka odbioru dopiero w 0.19.2 ([#11449](https://github.com/discordjs/discord.js/pull/11449)); drugi serwis i drugi język |

**Dlaczego NetCord:** jako jedyna z bibliotek .NET działa na .NET 10 i oddaje surowy Opus z czasem RTP. To daje zapis bez utraty jakości, prawie bez CPU, i dokładną synchronizację.

**Plan B:** gdy próba lub produkcja pokaże, że NetCord gubi dźwięk, przechodzimy na osobny serwis Node z `@discordjs/voice`. Format plików, tabele i ekrany zostają, bo bot jest schowany za `IVoiceRecorder`. Discord.Net odpada przez wymuszone dekodowanie.

**Zasady dla zależności:** wersja NetCord przypięta na sztywno (beta); `libdave` z [oficjalnych wydań Discorda](https://github.com/discord/libdave/releases), sprawdzany sumą SHA-256; `libsodium` z NuGeta (potrzebny, gdy serwer nie zaoferuje AES-GCM); biblioteka `opus` niepotrzebna.

## 4. Próba

Kod próby powstał poza repo i został usunięty, najważniejsze fragmenty są w załączniku. G1 sprawdziło tylko sztuczne dane, bez prawdziwego kanału.

**Próba na żywo w G2:** na stagingu, z zapisem do R2. Nagrania nie trafiają na komputer użytkownika. Gdy ludzi nadal nie ma, G2 kończy kod, a wynik próby oznacza jako niesprawdzony. **Na produkcji nagrywanie zostaje wyłączone, dopóki próba się nie uda.** Nieudany odbiór w NetCord oznacza plan B z punktu 3.

### Sprawdzone bez tokena (Windows, .NET 10)

- NetCord, libdave (DAVE v1) i libsodium ładują się; odrzucony token kończy program czytelnym komunikatem.
- Trzy sztuczne ścieżki po 120 s z tymi samymi sygnałami dźwiękowymi, ale różnymi zegarami RTP, opóźnieniami, zamianą kolejności i zgubionymi pakietami: po zdekodowaniu w przeglądarce (Chromium) wspólne sygnały różniły się **najwyżej o 20 ms**.
- Przewijanie i długość pliku są poprawne. Cisza kosztuje ok. 0,84 MB na godzinę.
- Plik ucięty w połowie i plik wznowiony po symulowanym restarcie dekodują się poprawnie: dźwięk po wznowieniu trafił w swoje miejsce na osi, a przepadła tylko niezapisana strona (do 1 s).

### Niesprawdzone (wymaga tokena i ludzi na kanale)

Odbiór z prawdziwego kanału, ubytki przy DAVE, prawdziwy bitrate, RAM, wyciszenie opcode 15, wyjście UDP z Railway.

| Kryterium udanej próby (co najmniej 3 osoby, 5 minut) | Próg |
|---|---|
| Każdy mówiący ma swoją ścieżkę, a oś mówienia zgadza się z tym, kto kiedy mówił | 100% |
| Zgubione pakiety (`LostPackets` / `Packets`) | < 1% |
| Ktoś wychodzi i wraca | nagranie trwa, dźwięk wraca w < 2 s |
| Osoba bez zgody | brak ścieżki; po 1 s od opcode 15 nie przychodzi żaden jej pakiet |

**Wynik próby:** _do wpisania w G2_ (ubytki, kb/s, RAM, CPU).

### Bot krok po kroku

1. [Discord Developer Portal](https://discord.com/developers/applications) → **New Application** → nazwa, np. „HarnasHub Nagrywanie”. Osobna aplikacja, nie ta od logowania: jej token można wtedy unieważnić bez wpływu na logowanie.
2. **Bot** → wyłącz **Public Bot**. **Privileged Gateway Intents** zostaw wyłączone, nie są potrzebne.
3. **Bot → Reset Token** → skopiuj. Token jest jak hasło: nie wklejaj go do czatu, repo ani zrzutów ekranu.
4. **OAuth2 → URL Generator** → zakres `bot`, uprawnienia **View Channels**, **Send Messages**, **Connect**. Otwórz wygenerowany adres i dodaj bota na serwer.
5. Kanał prywatny: dodaj na nim rolę bota (Wyświetlanie kanału, Łączenie, Wysyłanie wiadomości).
6. Discord → Ustawienia → Zaawansowane → **Tryb dewelopera**, potem prawy klik na kanał głosowy → **Kopiuj ID kanału**.
7. Railway, środowisko `develop`, serwis aplikacji → **Variables** → `VoiceRecording__BotToken` (token) i `VoiceRecording__ChannelIds` (ID kanału). Produkcja dostaje te zmienne dopiero po udanej próbie i z **osobnym** botem.

Gdyby token wyciekł: **Reset Token**, stary przestaje działać od razu.

## 5. Zasady działania

### Kiedy bot wchodzi i wychodzi

Nagrywane są **tylko kanały z `VoiceRecording__ChannelIds`**. Na innych bot nigdy się nie pojawia, także ręcznie.

| Sytuacja | Zachowanie |
|---|---|
| Wejście automatyczne | Wydarzenie `Match`, `Scrim` lub `Tournament`, czas od 15 min przed startem do końca okna **i** co najmniej 3 osoby z drużyny (konto inne niż Gość) razem na dozwolonym kanale przez 60 s |
| Koniec okna | `EndsAtUtc` + 60 min, a bez końca: `StartsAtUtc` + 4 h |
| Dwa wydarzenia naraz | To, którego start jest najbliżej |
| Wejście ręczne | Trener lub Manager klika „Nagrywaj” i wybiera kanał. Wydarzenie i liczba osób nieważne |
| Wyjście | „Zatrzymaj”, albo mniej niż 2 osoby z drużyny przez 5 min, albo koniec okna (automatyczne), albo 5 h (każde) |
| Po ręcznym zatrzymaniu | To wydarzenie nie włączy się już samo, można włączyć ręcznie |
| Wyrzucenie bota z kanału (4014) | Traktowane jak ręczne zatrzymanie |
| Przeniesienie bota na inny kanał | Koniec nagrania, bez nagrywania nowego kanału |

Bot nagrywa jeden kanał naraz. Nasłuchuje `GUILD_VOICE_STATES`, więc wie, kto jest na kanale, zanim sam wejdzie. Wejście jest wyciszone (`selfMute`), ale nie ogłuszone.

### Komunikat i zgoda

Po wejściu bot pisze na czacie kanału głosowego:

> 🔴 **Nagrywam tę rozmowę** (mecz z _Rywal_). Nagrywani: Kuba, Olek. **Nie nagrywam:** Michał, Gość123.
> Nagrania słyszy tylko drużyna, znikają po 30 dniach. `[Zgadzam się]` `[Nie nagrywaj mnie]`

- Lista jest edytowana, gdy ktoś wejdzie lub zmieni zgodę. Po zakończeniu treść zmienia się na „Nagranie zakończone”.
- **Bez udanego komunikatu nie ma nagrywania:** gdy bot nie może pisać na kanale, wychodzi, a panel admina pokazuje powód.
- Przyciski działają przez gateway (`InteractionCreate`), bez publicznego endpointu. Klikający zmienia tylko własną zgodę (`interaction.User.Id`), odpowiedź widzi tylko on.
- Zgoda jest przypisana do **DiscordId**, więc działa też dla osób spoza aplikacji. Tę samą zgodę gracz zmienia w Ustawieniach.
- Stany: `Unknown` (domyślnie, **nie nagrywany**), `Granted`, `Denied`.
- **Egzekwowanie:** (1) opcode 15 dla każdej osoby bez `Granted`, wysyłany po każdym Speaking, Ready i zmianie zgody; (2) filtr przed zapisem, który przepuszcza tylko `Granted`. Filtr rozstrzyga; opcode 15 dodatkowo sprawia, że głos w ogóle nie przychodzi.
- Cofnięcie zgody działa od następnej ramki. Stare nagrania zostają, dopóki osoba ich nie usunie („Usuń moje nagrania”).

### Kto słucha

| Czynność | Kto |
|---|---|
| Słuchanie i lista | Gracz, Trener, Manager (polityka `TeamMember`). Gość nie |
| Start i stop, „Zachowaj”, usunięcie całego nagrania | Trener, Manager |
| Usunięcie własnej ścieżki | osoba nagrana, bez pytania o zgodę |
| Wybór, kto jest kim | Trener, Manager |

Link do pliku to presigned URL ważny 2 h, wydawany po sprawdzeniu uprawnień. Kto go skopiuje, odtworzy plik do końca tego czasu.

### Jak długo i jak usunąć

- Domyślnie **30 dni** od końca nagrania (`VoiceRecording__RetentionDays`). „Zachowaj” wyłącza usuwanie danego nagrania.
- Sprzątanie raz na godzinę w `StorageCleanupService`: najpierw pliki, potem wiersze. Nieudane usunięcie pliku zostawia wiersz do następnej próby.
- Prefiks `voice/` trafia do `OwnershipGuardedStorage.RetainedPrefixes`: środowisko z cudzym bucketem niczego nie usunie. Gdy zabezpieczenie blokuje, usunięcie zwraca błąd, a nie pozorny sukces.
- Usunięcie konta (`DeleteTeamMember`) usuwa też ścieżki i `VoiceSpeaker` tej osoby.

### Kto jest kim

Skład się zmienia, więc **przy każdej ścieżce** Trener lub Manager może wybrać na stronie, kto to jest, także gdy aplikacja podpisała ją sama. Podpis automatyczny (po DiscordId) jest tylko propozycją.

| Wybór w oknie „Kto to jest?” | Skutek |
|---|---|
| „Tylko w tym nagraniu” | zmienia jedną ścieżkę (`VoiceTrack.UserId` / `Alias`), np. gdy ktoś grał z konta kolegi |
| **„Zawsze” (zaznaczone domyślnie)** | zmienia `VoiceSpeaker`: wszystkie stare i nowe nagrania tej osoby, poza ścieżkami zmienionymi pojedynczo |
| „Przywróć automatyczny podpis” | usuwa ręczny wybór |

**Raz przypisana osoba jest rozpoznawana sama** w każdym kolejnym nagraniu, bez pytania. „Kto to jest?” wyróżniamy tylko przy osobach, których nikt jeszcze nie przypisał i które nie mają konta w aplikacji. Do wyboru jest każdy członek drużyny albo wpisana nazwa. Wybór zmienia tylko podpis: zgoda i prawo do usunięcia ścieżki zostają przy koncie Discord, z którego padł głos.

### Osoby spoza aplikacji

`VoiceSpeaker` powstaje przy pierwszym kontakcie z DiscordId i ma nazwę z Discorda. Trener lub Manager raz przypisuje go do członka drużyny (`UserId`) albo wpisuje nazwę (`Alias`). Ścieżki wskazują na `VoiceSpeaker`, więc przypisanie działa **wstecz i na kolejne nagrania**. Konto z tym samym DiscordId jest rozpoznawane samo. Boty (muzyka) są zawsze pomijane.

Podpis, pierwszy ustawiony wygrywa: wybór dla ścieżki → wybór „Zawsze” → konto z tym samym DiscordId → nazwa z Discorda. Dla członka drużyny pokazujemy `InGameNickname`, a gdy pusty, `DisplayName`.

## 6. Pliki, czas i zasoby

### Format

Ogg Opus, 48 kHz, jeden plik na osobę, dokładnie te ramki, które wysłał Discord. `audio/ogg` odtwarza Chrome, Edge, Firefox oraz **Safari od iOS 18.4 / macOS 15.4** ([MDN](https://developer.mozilla.org/en-US/docs/Web/Media/Guides/Formats/Containers#ogg)). Na starszym iPhonie pokazujemy „Zaktualizuj iOS, żeby odsłuchać”, bez konwersji.

### Synchronizacja

Discord nie wysyła nic, gdy ktoś milczy, a każdy ma własny zegar RTP z losowym początkiem. Dlatego:

1. Zero osi to `StartedAtUtc`, wspólne dla wszystkich ścieżek. Czas mierzy zegar monotoniczny procesu.
2. Pierwszy pakiet osoby trafia w miejsce wynikające z czasu nadejścia.
3. Kolejne idą według czasu RTP. Gdy RTP i czas nadejścia różnią się o > 150 ms (pauza, dryf zegara), ścieżka wraca do czasu nadejścia.
4. Luki wypełnia cisza Opus (`F8 FF FE`, 20 ms), więc **sekunda N jest tą samą chwilą w każdym pliku** i żaden odtwarzacz nie potrzebuje przesunięć.
5. Po powrocie na kanał osoba ma nowy `ssrc` i nową numerację: liczniki zaczynają się od nowa, a miejsce na osi daje czas nadejścia.
6. Bufor 8 pakietów układa kolejność (numer RTP, 16 bitów, z przepełnieniem).

### Zapis odporny na awarię

- Co 30 s każda ścieżka wysyła segment `voice/{recordingId}/{trackId}/{numer:D5}.part`, zawsze pełne strony Ogg. Segmenty to kolejne kawałki **jednego** pliku, więc złożenie to zwykłe sklejenie bajtów.
- Po zakończeniu bot składa ścieżki po kolei przez plik tymczasowy, wysyła `voice/{recordingId}/{trackId}.ogg` i kasuje segmenty.
- Przy składaniu powstaje oś mówienia: ramki dłuższe niż 3 bajty to mowa, przerwy < 300 ms są łączone.
- Awaria zabiera najwyżej ostatnie 30 s.

### Rozmiar i koszt

Bitrate ustala kanał Discorda (domyślnie 64 kb/s). Szacunek dla 6 osób i 2 h meczu:

| Założenie | Rozmiar nagrania |
|---|---|
| Każdy mówi przez 30% czasu, 64 kb/s | ok. 115 MB (104 MB mowy + 10 MB ciszy) |
| Górna granica: wszyscy bez przerwy, 96 kb/s | ok. 520 MB |

Trzy mecze w tygodniu przy 30 dniach to ok. 1,5 GB, więc mieścimy się w darmowych 10 GB R2, wspólnych z filmami granatów i osiami czasu. Powyżej: 0,015 USD/GB, a od 2027 r. 0,0185 USD/GB miesięcznie ([cennik R2](https://developers.cloudflare.com/r2/pricing/)). Ok. 1500 zapisów na mecz przy darmowym milionie miesięcznie. Limit bezpieczeństwa: `VoiceRecording__TeamLimitMb` (5120); po przekroczeniu nowe nagranie nie rusza, a panel mówi dlaczego.

### RAM i Railway

- W pamięci jest najwyżej 30 s segmentu na osobę: ok. 240 KB przy 64 kb/s, czyli < 2 MB na 6 osób. Klient NetCord z libdave: szacunkowo 30–60 MB, **niezmierzone**, wpisać z próby.
- Aplikacja ma ok. 215 MB, a przy analizie demki do 290 MB ([DEPLOYMENT.md](DEPLOYMENT.md)). Na 0,5 GB powinno wystarczyć przy `Jobs__DemoConcurrency=1`; zalecane 1 GB.
- **UDP:** bot sam otwiera połączenie, port przychodzący niepotrzebny. Dokumentacja Railway nie opisuje wychodzącego UDP. Na forum obsługa pisze, że wychodzące nie ma ograniczeń protokołu, ale jest też [nierozwiązane zgłoszenie o głosie Discorda](https://station.railway.com/questions/discord-voice-udp-connections-failing-502e2d88). Static Outbound IPs musi być wyłączone. **G2 sprawdza to na stagingu.** Wystarczy sam bot na pustym kanale: stan Ready oznacza, że UDP działa.
- **Obraz:** `libdave.so` wymaga glibc 2.38, a `aspnet:10.0` to Ubuntu 24.04 (2.39). Obraz Alpine nie zadziała.
- **Ryzyko jednego procesu:** błąd w natywnym libdave może wyłączyć całą aplikację. Jeśli zdarzy się choć raz, bot idzie do osobnego serwisu Railway z tego samego obrazu (kontrakt bez zmian).

### Rozłączenia i restart

| Zdarzenie | Zachowanie |
|---|---|
| Zerwany WebSocket głosu | NetCord wznawia sam. W pliku zostaje cisza |
| Kod 4006, 4009 lub zmiana serwera głosowego | Nowe wejście na ten sam kanał, 5 prób co 2, 4, 8, 16, 30 s. To samo nagranie, luka w `Gaps` |
| 4014, 4022 | Bez ponawiania, koniec nagrania |
| 4017 (brak DAVE) | Stop i komunikat w panelu admina: „Trzeba zaktualizować bota” |
| > 10% nieodszyfrowanych ramek przez 30 s | Jedno ponowne wejście. Gdy nie pomoże, `HasQualityIssues = true` |
| Wdrożenie (SIGTERM) | Wysłanie segmentów i wyjście bez kończenia nagrania. Na Railway ustaw `RAILWAY_DEPLOYMENT_DRAINING_SECONDS=30` |
| Start aplikacji z nagraniem `Recording` | Ostatni segment młodszy niż 10 min i ludzie na kanale: wznowienie tego samego pliku. Inaczej złożenie tego, co jest |
| Start z nagraniem `Finalizing` | Składanie od nowa (operacja powtarzalna) |
| Dwie instancje naraz (wdrożenie) | Bota prowadzi tylko posiadacz blokady `pg_advisory_lock` na osobnym, stale otwartym połączeniu. Druga próbuje co 5 s. `AdvisoryLock` jest transakcyjny, więc tu się nie nadaje |
| R2 nie odpowiada | Segmenty czekają w pamięci do 20 MB, potem nagranie kończy się jako `Failed` z tym, co zapisano |

**Staging i produkcja muszą mieć różne boty** (albo staging bez tokena), inaczej wyrzucają się nawzajem z kanału.

## 7. Kontrakt danych

### Tabele (jedna migracja, tylko nowe tabele)

```csharp
public enum VoiceConsent { Unknown = 0, Granted = 1, Denied = 2 }
public enum VoiceRecordingStatus { Recording = 0, Finalizing = 1, Ready = 2, Failed = 3 }
public enum VoiceRecordingEndReason { Manual = 0, ChannelEmpty = 1, WindowEnded = 2, TimeLimit = 3, Kicked = 4, Error = 5 }

/// <summary>A person heard (or seen) on a recorded channel, with or without an account.</summary>
public class VoiceSpeaker
{
	public Guid Id { get; set; }
	public string DiscordId { get; set; } = string.Empty;    // unique
	public string DiscordName { get; set; } = string.Empty;  // refreshed on every contact
	public string? Alias { get; set; }
	public Guid? UserId { get; set; }                        // "always" choice; null = match by DiscordId
	public VoiceConsent Consent { get; set; }
	public DateTime? ConsentChangedAtUtc { get; set; }
}

public class VoiceRecording
{
	public Guid Id { get; set; }
	public string ChannelId { get; set; } = string.Empty;
	public string ChannelName { get; set; } = string.Empty;
	public Guid? EventId { get; set; }                       // loose link
	public List<Guid> LinkedMatchIds { get; set; } = [];     // pinned by hand
	public Guid? StartedByUserId { get; set; }               // null = automatic
	public VoiceRecordingStatus Status { get; set; }
	public VoiceRecordingEndReason? EndReason { get; set; }
	public DateTime StartedAtUtc { get; set; }               // second 0 of every track
	public DateTime? EndedAtUtc { get; set; }
	public DateTime? LastSegmentAtUtc { get; set; }
	public List<int> Gaps { get; set; } = [];                // pairs [startMs, endMs] while the bot was away
	public bool HasQualityIssues { get; set; }
	public bool KeepForever { get; set; }
	public string? NoticeMessageId { get; set; }
}

public class VoiceTrack
{
	public Guid Id { get; set; }
	public Guid RecordingId { get; set; }                    // unique with SpeakerId
	public Guid SpeakerId { get; set; }
	public Guid? UserId { get; set; }                        // "only in this recording" choice
	public string? Alias { get; set; }                       // same, for someone without an account
	public string? ObjectKey { get; set; }                   // null until finalized
	public long SizeBytes { get; set; }
	public int DurationMs { get; set; }
	public List<int> Speech { get; set; } = [];              // pairs [startMs, endMs]
	public int Packets { get; set; }
	public int LostPackets { get; set; }
}
```

### Granica G2 / G3

```csharp
/// <summary>The recording bot as seen by the rest of the app.</summary>
public interface IVoiceRecorder
{
	VoiceRecorderStatus Status { get; }
	Task<ErrorOr<Guid>> StartAsync(string channelId, Guid startedByUserId, CancellationToken cancellationToken);
	Task<ErrorOr<Success>> StopAsync(CancellationToken cancellationToken);
	/// <summary>Applies a consent change to the recording in progress.</summary>
	Task ApplyConsentAsync(string discordId, VoiceConsent consent, CancellationToken cancellationToken);
}

public record VoiceRecorderStatus(bool IsConfigured, bool IsConnected, Guid? RecordingId, string? Problem, IReadOnlyList<VoiceChannelInfo> Channels);
public record VoiceChannelInfo(string Id, string Name, int MembersOnChannel);
```

Discordowe identyfikatory są wszędzie tekstem (nie mieszczą się w liczbie JS). Zmiany ogłasza `IRealtimeNotifier.NotifyAsync("voice")`.

### API (G3)

| Metoda i ścieżka | Kto | Co robi |
|---|---|---|
| `GET /api/voice/status` | TeamMember | stan bota, trwające nagranie, kanały |
| `POST /api/voice/recordings` `{channelId}` | Trener, Manager | start |
| `POST /api/voice/recordings/stop` | Trener, Manager | stop |
| `GET /api/voice/recordings?matchResultId=&offset=&limit=` | TeamMember | lista |
| `GET /api/voice/recordings/{id}` | TeamMember | ścieżki, podpisy, `speech`, `gaps`, adresy plików z `expiresAtUtc` |
| `PATCH /api/voice/recordings/{id}` `{keepForever, linkedMatchIds}` | Trener, Manager | „Zachowaj”, przypięcie do meczu |
| `DELETE /api/voice/recordings/{id}` | Trener, Manager | całość; trwające nagranie: 409 |
| `DELETE /api/voice/tracks/{id}` | osoba nagrana, Trener, Manager | jedna ścieżka |
| `PATCH /api/voice/tracks/{id}` `{userId, alias}` | Trener, Manager | kto to jest, tylko w tym nagraniu; oba `null` = podpis automatyczny |
| `GET /api/voice/speakers`, `PATCH /api/voice/speakers/{id}` `{userId, alias}` | Trener, Manager | kto to jest, zawsze |
| `GET` / `PUT /api/voice/consent` `{consent}` | TeamMember, tylko własna | zgoda |
| `DELETE /api/voice/consent/my-tracks` | TeamMember, tylko własne | usuwa wszystkie moje ścieżki |

**Nagranie przy meczu:** pokazujemy je, gdy id meczu jest w `LinkedMatchIds`, albo gdy wydarzenie nagrania ma tego samego rywala (bez wielkości liter) i ten sam dzień w czasie drużyny (`TeamTime`) co `PlayedAtUtc`. Jedno nagranie może należeć do kilku map BO3. Nagrania bez dopasowania są na liście „Wszystkie nagrania” z przyciskiem „Przypnij do meczu”.

### Konfiguracja

| Zmienna | Domyślnie | Znaczenie |
|---|---|---|
| `VoiceRecording__BotToken` | puste | puste = funkcja wyłączona, aplikacja działa jak dziś. **Jak hasło**, nigdy w logu ani w API |
| `VoiceRecording__ChannelIds` | puste | dozwolone kanały po przecinku; puste = bot nie nagrywa |
| `VoiceRecording__AutoStart` | `true` | `false` = tylko ręcznie |
| `VoiceRecording__RetentionDays` | `30` | |
| `VoiceRecording__TeamLimitMb` | `5120` | |

Serwer to `DiscordOAuth__RequiredGuildId`. Bez niego albo bez `S3__*` funkcja też jest wyłączona, z podanym powodem.

## 8. G2: bot

**Pliki**

- `Core/Entities/Voice{Speaker,Recording,Track}.cs`, enumy, `Core/Options/VoiceRecordingSettings.cs`
- `Application/Abstractions/IVoiceRecorder.cs`, `StorageKeys` (klucze `voice/`)
- `Infrastructure/Voice/`: `VoiceRecordingService` (hosted service, blokada, cykl życia), `RecordingRules` (czyste reguły wejścia i wyjścia), `VoiceSession` (NetCord, zgody, opcode 15), `TrackRecorder`, `OggOpusWriter`, `SegmentUploader`, `RecordingFinalizer`, `RecordingNotice`
- `StorageCleanupService`, `OwnershipGuardedStorage`, `DeleteTeamMember`, migracja, `Dockerfile` (`libdave-Linux-X64-boringssl.zip` v1.3.0, SHA-256 `096e2b4cb64f4c9a5551b954ff717a89db7c5fe94e901860c339dd98d6f2c15d`), `.env.example`, `DEPLOYMENT.md`

**Kolejność:** encje i migracja → zapis ścieżek → sesja i zgody → reguły automatu → restart i składanie → sprzątanie → próba na stagingu (punkt 4), w tym wyjście UDP z Railway.

**Gotowe, gdy**

1. Bez tokena aplikacja startuje i działa jak dziś, a status podaje powód wyłączenia.
2. Na stagingu, po odsłuchu plików z R2: w każdej ścieżce słychać tylko jej właściciela, a klaśnięcie słyszane w dwóch ścieżkach różni się o < 100 ms.
3. Wydarzenie w kalendarzu i 3 osoby na kanale: nagranie rusza samo w < 90 s i samo się kończy.
4. Każda osoba ze zgodą ma jeden plik na całe nagranie, także gdy wychodziła i wracała.
5. Osoba bez zgody nie ma żadnego bajtu w R2. Cofnięcie zgody działa w < 1 s.
6. Komunikat jest na kanale przed pierwszym zapisanym pakietem i pokazuje, kto nie jest nagrywany.
7. Ubity proces: po starcie w < 10 min to samo nagranie trwa dalej, strata ≤ 30 s, oś czasu się zgadza.
8. Dwie instancje naraz nie tworzą dwóch nagrań.
9. Token nie pojawia się w logach, odpowiedziach API ani komunikatach błędów.
10. Napisane testy (uruchamia T1): `RecordingRules`, `TrackRecorder` (pauza, dryf, powrót na kanał z nowym `ssrc`, przepełnienie numeru i czasu, zamiana kolejności, strata), `OggOpusWriter` (wznowienie, sklejanie segmentów), filtr zgód.
11. RAM i ubytki z prawdziwego nagrania wpisane do punktów 4 i 6.

## 9. G3: API i ekrany

**Pliki:** `Application/Features/Voice/*`, `Api/Endpoints/Voice/VoiceEndpoints.cs`, `frontend/src/features/voice/`, zakładka „Nagrania” w `MatchTabs`, `VoiceConsentSettings` w `SettingsPage`, sekcja w panelu admina, temat `voice` w `services/realtime`.

**Odtwarzacz**

- Jeden element `<audio preload="metadata">` na ścieżkę. Nie dekodujemy przez Web Audio: 2 h × 6 osób to kilka GB pamięci.
- Zegarem jest najdłuższa ścieżka. Co 1 s: różnica > 80 ms ustawia `currentTime` pozostałych. Buforowanie jednej zatrzymuje wszystkie.
- Wyciszenie i solo przez `muted` (na iOS `volume` nie działa). Prędkość 1×, 1,25×, 1,5×, 2×.
- Błąd pliku po wygaśnięciu adresu: pobranie nowego i powrót do tej samej sekundy.
- Oś „kto kiedy mówił”: wiersz na osobę z `speech`, `gaps` jako szare pole „Bot był rozłączony”. Kliknięcie przewija wszystkie. Przycisk „Pomiń ciszę” skacze do następnej wypowiedzi kogokolwiek.
- CSP już dopuszcza `S3__Endpoint` w `media-src`.

**Teksty:** „Nagrywaj”, „Zatrzymaj”, „Trwa nagrywanie”, „Składam nagranie…”, „Zachowaj”, „Zniknie za X dni”, „Kto to jest?”, „Zgadzam się na nagrywanie mojego głosu”. Bez słów: ścieżka Opus, segment, retencja.

**Gotowe, gdy**

1. Mecz pokazuje swoje nagrania, a w odtwarzaczu słychać wszystkich równo (różnica < 100 ms po 10 min i po przewinięciu).
2. Wyciszenie, solo i kliknięcie osi działają na telefonie (360 px) i desktopie.
3. Podpis każdej ścieżki, znanej i nieznanej osoby, da się zmienić z odtwarzacza. „Zawsze” działa na stare i nowe nagrania, „Tylko w tym nagraniu” na jedno. Osoba przypisana wcześniej jest w nowym nagraniu podpisana bez żadnego kliknięcia.
4. Gość dostaje 403 na każdym endpoincie, a Gracz 403 na start, stop, usunięcie całości i przypisanie. Sprawdza to serwer, nie tylko ukryty przycisk.
5. Gracz zmienia zgodę w Ustawieniach, a trwające nagranie reaguje od razu.
6. „Usuń moje nagrania” usuwa pliki z R2, nie tylko wiersze.
7. Bez skonfigurowanego bota nie ma pustej zakładki. Manager widzi w panelu, czego brakuje.
8. Stary iPhone widzi czytelny komunikat zamiast martwego przycisku.

## 10. Poza zakresem

Transkrypcja, podsumowania AI, synchronizacja z powtórką rundy (możliwa później: `StartedAtUtc` jest znane, ale demka nie ma pewnego czasu zegarowego), nagrywanie obrazu, kilka kanałów naraz.

## Załącznik: sprawdzone fragmenty próby

Do przeniesienia w G2 i usunięcia stąd. Przeszły kontrolę z punktu 4, nie były użyte na żywym kanale.

```csharp
// Wybranie, czyj głos przychodzi. NetCord nie ma tego w API, ale pozwala wysłać surową wiadomość.
await voice.SendMessageAsync(Encoding.UTF8.GetBytes($"{{\"op\":15,\"d\":{{\"any\":100,\"{ssrc}\":0}}}}"));
// Każda wiadomość zastępuje poprzednią: trzeba podać wszystkie wyciszone SSRC naraz.

// Odbiór: ramka żyje tylko w trakcie zdarzenia, więc kopiujemy ją od razu.
voice.VoiceReceive += e =>
{
	if (voice.Cache.SsrcUsers.TryGetValue(e.Ssrc, out var discordId) && IsGranted(discordId))
		TrackOf(discordId).Add(e.Frame, e.Ssrc, e.SequenceNumber, e.Timestamp, arrivalSamples);
	return default;
};
```

**`OggOpusWriter.cs`**

```csharp
using System.Buffers.Binary;
using System.Text;

/// <summary>Writes one logical Ogg stream with raw Opus frames. No transcoding. Pages are flushed every second, so any
/// prefix of the file that ends on a page boundary is playable.</summary>
public sealed class OggOpusWriter : IDisposable
{
	private const int PacketsPerPage = 50;
	private static readonly uint[] CrcTable = BuildCrcTable();
	private readonly Stream _output;
	private readonly uint _serial;
	private readonly List<byte> _lacing = [];
	private readonly MemoryStream _body = new();
	private uint _pageNumber;
	private long _granule;
	private int _packetsInPage;

	public OggOpusWriter(Stream output, uint serial, string discordId)
	{
		_output = output;
		_serial = serial;
		var head = new byte[19];
		"OpusHead"u8.CopyTo(head);
		head[8] = 1;
		head[9] = 2;
		BinaryPrimitives.WriteUInt16LittleEndian(head.AsSpan(10), 0);
		BinaryPrimitives.WriteUInt32LittleEndian(head.AsSpan(12), 48000);
		Add(head);
		WritePage(0x02);

		var vendor = "HarnasHub"u8.ToArray();
		var comment = Encoding.UTF8.GetBytes($"DISCORD_ID={discordId}");
		using var tags = new MemoryStream();
		using (var writer = new BinaryWriter(tags, Encoding.UTF8, true))
		{
			writer.Write("OpusTags"u8);
			writer.Write(vendor.Length);
			writer.Write(vendor);
			writer.Write(1);
			writer.Write(comment.Length);
			writer.Write(comment);
		}
		Add(tags.ToArray());
		WritePage(0);
	}

	private OggOpusWriter(Stream output, uint serial, uint nextPage, long granule)
	{
		_output = output;
		_serial = serial;
		_pageNumber = nextPage;
		_granule = granule;
	}

	/// <summary>Continues a stream cut off by a crash: <paramref name="output"/> receives the bytes that follow
	/// <paramref name="lastSegment"/>, whose last complete page says where the stream stopped.</summary>
	public static OggOpusWriter Resume(Stream output, ReadOnlySpan<byte> lastSegment)
	{
		var at = lastSegment.LastIndexOf("OggS"u8);
		var page = lastSegment[at..];
		return new OggOpusWriter(output,
			BinaryPrimitives.ReadUInt32LittleEndian(page[14..]),
			BinaryPrimitives.ReadUInt32LittleEndian(page[18..]) + 1,
			BinaryPrimitives.ReadInt64LittleEndian(page[6..]));
	}

	/// <summary>Samples (48 kHz) written so far, which is also the position of the next packet.</summary>
	public long Position => _granule;

	public void Write(ReadOnlySpan<byte> packet, int samples)
	{
		if (_lacing.Count + packet.Length / 255 + 1 > 255) WritePage(0);
		Add(packet);
		_granule += samples;
		if (++_packetsInPage >= PacketsPerPage) WritePage(0);
	}

	public void Dispose()
	{
		WritePage(0x04);
		_output.Dispose();
	}

	private void Add(ReadOnlySpan<byte> packet)
	{
		var left = packet.Length;
		while (left >= 255) { _lacing.Add(255); left -= 255; }
		_lacing.Add((byte)left);
		_body.Write(packet);
	}

	private void WritePage(byte flags)
	{
		var page = new byte[27 + _lacing.Count + (int)_body.Length];
		"OggS"u8.CopyTo(page);
		page[5] = flags;
		BinaryPrimitives.WriteInt64LittleEndian(page.AsSpan(6), _granule);
		BinaryPrimitives.WriteUInt32LittleEndian(page.AsSpan(14), _serial);
		BinaryPrimitives.WriteUInt32LittleEndian(page.AsSpan(18), _pageNumber++);
		page[26] = (byte)_lacing.Count;
		_lacing.CopyTo(page, 27);
		_body.GetBuffer().AsSpan(0, (int)_body.Length).CopyTo(page.AsSpan(27 + _lacing.Count));
		uint crc = 0;
		foreach (var value in page) crc = (crc << 8) ^ CrcTable[((crc >> 24) & 0xff) ^ value];
		BinaryPrimitives.WriteUInt32LittleEndian(page.AsSpan(22), crc);
		_output.Write(page);
		_lacing.Clear();
		_body.SetLength(0);
		_packetsInPage = 0;
	}

	private static uint[] BuildCrcTable()
	{
		var table = new uint[256];
		for (uint i = 0; i < 256; i++)
		{
			var r = i << 24;
			for (var j = 0; j < 8; j++) r = (r & 0x80000000) != 0 ? (r << 1) ^ 0x04c11db7 : r << 1;
			table[i] = r;
		}
		return table;
	}
}
```

**`TrackRecorder.cs`**

```csharp
/// <summary>One speaker's track on the shared recording clock. Gaps are filled with Opus silence, so sample N of every
/// track is the same moment.</summary>
public sealed class TrackRecorder(OggOpusWriter writer) : IDisposable
{
	public TrackRecorder(Stream output, uint serial, string discordId) : this(new OggOpusWriter(output, serial, discordId)) { }

	private const int Frame = 960;
	private const int ReorderWindow = 8;
	/// <summary>How far RTP time may sit from arrival time before the track is re-anchored to arrival (150 ms).</summary>
	private const int Tolerance = 7200;
	private static readonly byte[] Silence = [0xF8, 0xFF, 0xFE];
	private readonly OggOpusWriter _writer = writer;
	private readonly SortedList<long, (byte[] Data, uint Timestamp, long Arrival)> _pending = [];
	private long _lastSequence = -1;
	private long _writtenSequence = -1;
	private uint _lastTimestamp;
	private uint? _ssrc;
	private long _lastPosition;

	public int Packets, Lost, Late, Reanchors;
	public long Bytes;
	public long MaxDriftSamples;
	public List<(long Start, long End)> Speech { get; } = [];
	public long Position => _writer.Position;

	/// <summary><paramref name="arrival"/> is the monotonic time since the recording started, in 48 kHz samples.</summary>
	public void Add(ReadOnlySpan<byte> opus, uint ssrc, ushort sequence, uint timestamp, long arrival)
	{
		if (_ssrc != ssrc)
		{
			// The speaker left and came back: a new SSRC has unrelated numbering, so only arrival time links the two.
			while (_pending.Count > 0) WriteFirst();
			_lastSequence = _writtenSequence = -1;
			_ssrc = ssrc;
		}

		Packets++;
		Bytes += opus.Length;
		var extended = Extend(sequence);
		if (extended <= _writtenSequence || !_pending.TryAdd(extended, (opus.ToArray(), timestamp, arrival))) { Late++; return; }
		while (_pending.Count > ReorderWindow) WriteFirst();
	}

	public void Finish(long endOfRecording)
	{
		while (_pending.Count > 0) WriteFirst();
		FillTo(endOfRecording);
	}

	public void Dispose() => _writer.Dispose();

	private void WriteFirst()
	{
		var (sequence, (data, timestamp, arrival)) = (_pending.Keys[0], _pending.Values[0]);
		_pending.RemoveAt(0);
		var samples = SamplesOf(data);
		var byArrival = Math.Max(0, arrival - samples);
		long target;
		if (_writtenSequence < 0) target = byArrival;
		else
		{
			var byRtp = _lastPosition + unchecked((int)(timestamp - _lastTimestamp));
			var drift = Math.Abs(byRtp - byArrival);
			MaxDriftSamples = Math.Max(MaxDriftSamples, drift);
			target = drift <= Tolerance ? byRtp : byArrival;
			if (drift > Tolerance) Reanchors++;
			if (sequence > _writtenSequence + 1) Lost += (int)Math.Min(sequence - _writtenSequence - 1, 1000);
		}
		FillTo(target);
		var start = _writer.Position;
		_writer.Write(data, samples);
		_lastPosition = target;
		_lastTimestamp = timestamp;
		_writtenSequence = sequence;
		if (data.Length > 3) AddSpeech(start, start + samples);
	}

	private void FillTo(long target)
	{
		while (target - _writer.Position >= Frame / 2 + 1) _writer.Write(Silence, Frame);
	}

	private void AddSpeech(long start, long end)
	{
		if (Speech.Count > 0 && start - Speech[^1].End < 14400) Speech[^1] = (Speech[^1].Start, end);
		else Speech.Add((start, end));
	}

	private long Extend(ushort sequence)
	{
		if (_lastSequence < 0) return _lastSequence = sequence + 65536L;
		var value = _lastSequence + (short)(sequence - (ushort)_lastSequence);
		if (value > _lastSequence) _lastSequence = value;
		return value;
	}

	/// <summary>Packet duration from the Opus TOC byte (RFC 6716, section 3.1).</summary>
	public static int SamplesOf(ReadOnlySpan<byte> packet)
	{
		if (packet.IsEmpty) return Frame;
		var config = packet[0] >> 3;
		var frame = config < 12 ? new[] { 480, 960, 1920, 2880 }[config & 3] : config < 16 ? new[] { 480, 960 }[config & 1] : new[] { 120, 240, 480, 960 }[config & 3];
		var count = (packet[0] & 3) switch { 0 => 1, 3 => packet.Length > 1 ? packet[1] & 0x3f : 1, _ => 2 };
		return frame * count;
	}
}
```
