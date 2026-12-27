# HarnasHub

**A team management platform for HArnasiESport (CS2)** — one place for scheduling, coaching tasks, match results, and team analytics, replacing scattered Discord/Messenger threads.

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![React](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)
![TypeScript](https://img.shields.io/badge/TypeScript-6-3178C6?logo=typescript&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-EF%20Core-4169E1?logo=postgresql&logoColor=white)
![License](https://img.shields.io/badge/license-MIT-green)

## Overview

HarnasHub is a full-stack web app built for a competitive Counter-Strike 2 team to run its day-to-day operations: who's available for practice, what the coach expects from each player, how the last scrim went, and whether the team is actually improving over time.

## Features

- **Sign in with Discord** — OAuth2, no local passwords; the team already lives on Discord.
- **Team dashboard** — upcoming events, open tasks, and recent results at a glance.
- **Calendar & availability** — matches, tournaments, trainings, and pickup games; players mark their availability and see the roster's at a glance.
- **Coach-assigned tasks** — coach/manager assigns action items to players, with status tracking.
- **Match results & demos** — scrim/match/tournament results, grouped by tournament or league season, with post-match notes and a demo link. Attach the `.dem` itself and the score and map are read straight out of it, round by round, so halftime and overtime side swaps are handled on their own.
- **Per-map nade library** — organized smoke/flash/molotov lineups filtered by map and CT/T side, with YouTube links or short own clips (trimmed and compressed in the browser, played in a small player with slow motion, frame steps and a crosshair marker), plus an optional pin on the map radar for each lineup.
- **Map starting positions** — a per-map radar board where the coach drags each player's pin onto their CT/T spot, and the team reads the setup at a glance.
- **Training materials** — a categorized library of learning resources.
- **Opponent scouting** — a profile per opponent that merges scouting notes, the head-to-head record (overall and per map), match history and upcoming games; the next match gets a "prepare" banner on the dashboard.
- **Map pool** — every map with the coach's status (comfort pick / playable / learning / ban), the team's record and win rate on it, recent form, and a shortcut to that map's tactics; filterable by scrims, league or tournament games.
- **Veto assistant** — suggests picks and bans against a given opponent from the map pool, the team's overall and head-to-head record, tactic coverage and the opponent's recorded veto habits; every score comes with plain-language reasons. The actual veto is recorded per match event.
- **Connect Steam** — players link their Steam account with one button (Steam OpenID 2.0, verified server-side; sign-in stays Discord-only), so demo stats find the right person and nobody types an account number.
- **Coach feedback on match insights** — the coach rates each automatic insight, adds what the rules missed and exports an anonymized test set for tuning them.
- **Match summary that learns from the coach** — after each analysed match: rounds won per side, what went badly and well with the rounds to replay, and up to three things to practise. It comes from deterministic rules, ranked by how accurate the coach found each kind of insight in other matches; no external AI needed.
- **Player trends** — 20 per-player metrics computed by our own code, compared between the last ten matches and the ten before; a change is called only when it is unlikely to be chance.
- **FACEIT opponent report** — paste a FACEIT team link, match room link or nickname list and get a "them vs us" page: TL;DR insights, a per-map matrix (their team games and win rate vs ours, smoothed advantage with a confidence level), the opponent's likely bans/picks, a simulated BO1/BO3 veto with reasons for every step, players to watch, recent form and individual form (per-player ELO, per-map K/D/ADR/WR split team vs solo, form arrows, and "map comfort" from solo games blended into the predictions with shrinkage). Our players are matched automatically by SteamID64; data is cached and refreshed in the background before scheduled matches.
- **Opponent demo tendencies** — upload several of the opponent's demos at once (or pull their latest FACEIT team games automatically when a Downloads API token is configured); the opponent's team is recognised by SteamID64, and every map gets a "how they play" card: T-side site and timing split, entry arrows and standard grenade clusters, CT default setups ("2A-1M-2B"), stacks, AWP spots, early aggression, retake vs save, key players — each with sample size, confidence and anti-strat suggestions. Grenade clusters can be saved as an analysis board or added to the nade library as "theirs". Any round of an analysed opponent demo can be replayed in 2D.
- **2D round replay & tactic matching** — every round of a match with a demo replays on the radar (per-second positions smoothly interpolated on a canvas, kill feed, grenades with their lifetimes, bomb, 1x/2x/4x, keyboard shortcuts) and can be snapshotted into an analysis board in one click. Our rounds are automatically matched to the Playbook tactics (player positions and grenade landings from the opening seconds vs tactic points), so each round shows the tactic it was played with and every tactic shows its real win rate ("5/8 rounds").
- **Plays mined from demos** — coaches pick a map and side and get the grenades and tactics that recur in pro demos or the team's own matches, each with its sample size and uncertainty, previewed on the radar and saved to the Playbook in one click.
- **Game plan per event** — the coach writes the plan for a match or training and attaches tactics and analysis boards from the libraries; players open everything from one place (the event, or the dashboard's next-match banner) with deep links straight into each tactic or board.
- **Team week** — weekly recurring events, a private calendar subscription link for phones (revocable), Discord nudges for members who have not answered or read the plan, a tickable training agenda, and a "needs your attention" card for staff.
- **Who knows what** — read confirmations for game plans and tactics, tactic points assigned to players or roles, "I know it / practising" marks on grenades, personal development goals with progress, comments on single rounds, and a one-screen match sheet for phones.
- **Player & team stats** — individual performance (K/D, ADR, HS%, rating), a win-rate trend chart over time, and one-click stat import straight from a CS2 demo file.
- **Team info page** — the constant technical bits in one place: Discord invite, training/test server addresses (one-click "Connect"), config snippets, with copy buttons and masked passwords; edited by the coach or manager.
- **Discord notifications** — four channels (announcements, match schedule, demo review, opponent scouting) with per-channel webhooks and a shared fallback: events, tasks, reminders, match results, demo analysis digests and opponent scouting briefings.
- **Live updates** — SignalR pushes changes (availability, tasks, results, ...) to every connected client, no polling.
- **Own round win model (admin panel)** — a manager uploads pro demos (anonymised before storage), trains a logistic regression in plain C# on them and on the team's own matches, and can switch a version on only if it beats a simple frequency table on held-out matches. A readiness card says what data is still missing and what to do next. No external AI service is used.
- **Key moments** — with a model switched on, a match page lists the rounds' biggest swings in win chance (with 2D replay), lost rounds that were winnable and untraded deaths, from our team's side. The coach reviews them and unticks any before the team sees them.
- **Background jobs with live progress** — demo parsing, FACEIT syncs and demo downloads run on an in-process job queue (`System.Threading.Channels` + a hosted worker with bounded concurrency); the API answers `202 { jobId }` and the UI shows a progress bar driven by SignalR (bytes-read progress for demos), so nobody waits on a blocking request. A FACEIT demo's original file name (`1-<uuid>-1-2.dem`) is recognised and pre-fills the opponent, map, date and category.
- **Linkable views** — tabs, filters, the chosen map and the open round, tactic or board live in the address, so a link shows the same view to a teammate (`/results/<id>?tab=rounds&round=17`, `/playbook?tab=tactics&map=Mirage`).
- **Installable PWA** — add-to-homescreen on mobile, no app store needed.

## Tech stack

| Layer | Stack |
|---|---|
| Backend | ASP.NET Core (.NET 10), Vertical Slice Architecture, MediatR 12 (CQRS), ErrorOr, FluentValidation, DemoFile.Net (CS2 demo parsing) |
| Database | PostgreSQL (EF Core 10) |
| Frontend | React 19, TypeScript, Vite, TailwindCSS 4, TanStack Query, Zustand, React Router, dnd-kit |
| Real-time | SignalR |
| Security | Discord OAuth2 with an anti-CSRF `state` cookie, JWT in an HttpOnly session cookie with `Origin` checks, "sign out everywhere" and a 90-day cap on a session, per-client rate limiting (strict on sign-in), HSTS and hardening headers including an enforced CSP; direct uploads are size-limited |
| PWA | vite-plugin-pwa — installable, offline-capable for static views |
| Deployment | Single Docker image (backend serves the built frontend) |

See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for the full layer breakdown and design decisions, [docs/ROADMAP.md](docs/ROADMAP.md) for the delivery plan, and [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md) for how it ships to production.

## Getting started

Requirements: .NET 10 SDK, Node 20+, Docker.

```bash
# database + local S3-compatible storage (SeaweedFS on :9000, bucket "harnashub" created on start) for demo uploads
docker compose up -d

# backend
cd backend
dotnet restore
# optional: FACEIT Data API v4 server key for the opponent report (the app runs without it)
dotnet user-secrets set "Faceit:ApiKey" "<your-key>" --project src/HarnasHub.Api
# optional: FACEIT Downloads API token (granted on application) for automatic opponent demo downloads
dotnet user-secrets set "Faceit:DownloadsApiToken" "<your-token>" --project src/HarnasHub.Api
dotnet run --project src/HarnasHub.Api

# frontend
cd frontend
npm install
npm run dev

# frontend tests (Vitest + Testing Library, no network or backend needed)
npm test
```

Or build and run the whole app as a single container (see [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md)):

```bash
docker build -t harnashub .
docker run -p 8080:8080 \
  -e ConnectionStrings__Database="..." \
  -e Jwt__Secret="..." \
  -e DiscordOAuth__ClientId="..." \
  -e DiscordOAuth__ClientSecret="..." \
  -e DiscordOAuth__RedirectUri="http://localhost:8080/api/auth/discord/callback" \
  -e SteamOpenId__ReturnUrl="https://<your-host>/api/steam/link/callback" \
  harnashub
```

`SteamOpenId__ReturnUrl` turns on "Connect Steam"; it must be an `https` address outside local development, so drop that line when trying the container on plain `http://localhost`.

Every environment variable the app reads is listed in [`.env.example`](.env.example).

An offline console tool computes reference values for the player metrics from a local folder of CS2 demos (no database, no network; both folders must be outside any git repository):

```bash
dotnet run --project backend/tools/HarnasHub.Benchmarks -c Release -- <demo-folder> <output-folder> [--roles roles.json]
```

## Status

All 13 delivery phases are built and tested — auth/roster, calendar & availability, results/nade library/map positions, stats & analysis, PWA/live updates, coach-role and calendar UX polish, tactics library, task-linked materials, roster member removal, grenade map pins/richer video embeds/tournament-league grouping/automatic demo stat import, opponent scouting and match preparation, 2D round replay with tactic matching, and background jobs with live progress. See [docs/ROADMAP.md](docs/ROADMAP.md) for the detailed breakdown and what's planned next.

### Project closure

The project is considered complete: the app is sufficient for the players' day-to-day needs. Further work happens only on a concrete team request; security and dependency maintenance continue.
