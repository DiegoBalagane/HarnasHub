// Files at or under this go straight through /api/results/analyze-demo (proven, simple); bigger ones go through
// the presigned-upload-to-object-storage path instead, since the hosting platform's own edge proxy rejects large
// request bodies well before this app's own (much higher) Kestrel limit ever comes into play.
export const DEMO_DIRECT_UPLOAD_MAX_BYTES = 250 * 1024 * 1024

/** Pro demo upload: the server allows 10 unfinished jobs and 60 demo requests per 10 minutes, so only this many files
 * go at once and a refused request is repeated later. `maxBytes` mirrors the server's UploadLimits.MaxDemoBytes. */
export const PRO_DEMO_UPLOAD = {
  concurrentUploads: 2,
  maxActiveFiles: 8,
  maxBytes: 600 * 1024 * 1024,
  maxFileNameLength: 200,
  pollIntervalMs: 2_000,
  listPollIntervalMs: 5_000,
  retryDelayMs: 30_000,
  maxRetries: 40,
  maxPollFailures: 5,
} as const

/** Page size of the pro demo list. */
export const PRO_DEMO_PAGE_SIZE = 10

/** Sizes of the model panel; the own-match count mirrors the server's activation criteria. */
export const MODEL_PANEL = { minOwnTestMatches: 10 } as const

/** Server-side cap on an event game plan's notes (SetEventGamePlanCommandValidator). */
export const GAME_PLAN_NOTES_MAX_LENGTH = 4000

/** Explains the "Ocena HarnasHub" columns: the value is this app's own formula, not FACEIT's or HLTV's. */
export const RATING_HINT =
  'Własna ocena gry liczona przez HarnasHub, podobna do HLTV Rating (różni się od ratingu FACEIT): im wyżej, tym lepiej; 1.00 to poziom przeciętny'

/** Mirrors the server's task validation limits. */
export const TASK_LIMITS = { titleMaxLength: 150 } as const

/** Server-side cap on the pasted FACEIT link source (LinkOpponentFaceitCommandValidator). */
export const FACEIT_LINK_SOURCE_MAX_LENGTH = 1000

/** Public FACEIT profile page of a player. */
export const faceitProfileUrl = (nickname: string) =>
  `https://www.faceit.com/en/players/${encodeURIComponent(nickname)}`

/** Opponent demos: default and server-side max (DownloadOpponentDemosCommand.MaxCount) demos per FACEIT download run. */
export const OPPONENT_DEMO_DOWNLOAD = { defaultCount: 3, maxCount: 5 } as const

/** FACEIT match room page — where a demo can be downloaded by hand while the Downloads API isn't available. */
export const faceitMatchRoomUrl = (faceitMatchId: string) =>
  `https://www.faceit.com/en/cs2/room/${encodeURIComponent(faceitMatchId)}`

/** 2D round replay: playback speeds, seconds skipped by ←/→ (Shift = fast) and dot/label sizes in CSS pixels. */
export const REPLAY_SETTINGS = {
  speeds: [1, 2, 4],
  seekStepSeconds: 1,
  fastSeekStepSeconds: 5,
  dotRadiusPx: 6,
  /** Pause on a played-out round before the next one starts. */
  nextRoundDelayMs: 1500,
  labelFontPx: 11,
  /** Radar width below which nicknames are drawn smaller and cut sooner. */
  narrowWidthPx: 480,
  narrowLabelFontPx: 9,
  narrowLabelChars: 6,
} as const

export const API_SETTINGS = {
  // Empty string = same-origin relative requests. That's the production default: the backend
  // serves this built frontend itself (see docs/DEPLOYMENT.md), so there's no separate API host.
  // Local dev overrides this via .env.development (VITE_API_BASE_URL) to point at the dotnet process.
  baseUrl: import.meta.env.VITE_API_BASE_URL ?? '',
  timeoutMs: 10_000,
} as const

export const API_ENDPOINTS = {
  auth: {
    discordLogin: '/api/auth/discord/login',
    refresh: '/api/auth/refresh',
    logout: '/api/auth/logout',
    logoutEverywhere: '/api/auth/logout-all',
  },
  roster: {
    list: '/api/roster',
    byId: (userId: string) => `/api/roster/${userId}`,
    role: (userId: string) => `/api/roster/${userId}/role`,
    isCoach: (userId: string) => `/api/roster/${userId}/is-coach`,
    teamRole: (userId: string) => `/api/roster/${userId}/team-role`,
    rosterSlot: (userId: string) => `/api/roster/${userId}/roster-slot`,
    secondaryTeamRoles: (userId: string) => `/api/roster/${userId}/secondary-team-roles`,
    pinColor: (userId: string) => `/api/roster/${userId}/pin-color`,
    steamId64: (userId: string) => `/api/roster/${userId}/steam-id`,
    visibility: (userId: string) => `/api/roster/${userId}/visibility`,
    faceitNickname: (userId: string) => `/api/roster/${userId}/faceit-nickname`,

    faceitLookup: (userId: string) => `/api/roster/${userId}/faceit-lookup`,
    myNickname: '/api/roster/me/nickname',
    myPinColor: '/api/roster/me/pin-color',
    myPinMark: '/api/roster/me/pin-mark',
    mySteamId64: '/api/roster/me/steam-id',
  },
  steamLink: {
    start: '/api/steam/link/start',
    complete: '/api/steam/link/complete',
  },
  admin: {
    status: '/api/admin/status',
    discordTest: '/api/admin/discord/test',
    storageClaim: '/api/admin/storage/claim',
    statsRecalculate: '/api/admin/stats/recalculate',
    proDemos: {
      list: '/api/admin/pro-demos',
      demoById: (id: string) => `/api/admin/pro-demos/${id}`,
      failedJob: (jobId: string) => `/api/admin/pro-demos/failed/${jobId}`,
      benchmarks: '/api/admin/pro-demos/benchmarks',
      coverage: '/api/admin/pro-demos/coverage',
    },
    model: {
      demos: '/api/admin/model/demos',
      readiness: '/api/admin/model/readiness',
      train: '/api/admin/model/train',
      cancelTraining: '/api/admin/model/train/cancel',
      versions: '/api/admin/model/versions',
      activate: (id: string) => `/api/admin/model/versions/${id}/activate`,
      deactivate: '/api/admin/model/versions/deactivate',
    },
  },
  voice: {
    status: '/api/voice/status',
    recordings: '/api/voice/recordings',
    recordingById: (id: string) => `/api/voice/recordings/${id}`,
    stop: '/api/voice/recordings/stop',
    trackById: (id: string) => `/api/voice/tracks/${id}`,
    speakerById: (id: string) => `/api/voice/speakers/${id}`,
    myTracks: '/api/voice/my-tracks',
  },
  dashboard: '/api/dashboard',
  goals: {
    list: (userId: string | null) => (userId ? `/api/goals?userId=${userId}` : '/api/goals'),
    byId: (goalId: string) => `/api/goals/${goalId}`,
  },
  nadeSkills: '/api/nades/skills',
  nadeSkill: (nadeId: string) => `/api/nades/${nadeId}/skill`,
  readReceipt: (kind: string, targetId: string) => `/api/read-receipts/${kind}/${targetId}`,
  roundComments: (matchResultId: string) => `/api/round-comments/${matchResultId}`,
  agenda: (eventId: string) => `/api/agendas/${eventId}`,
  agendaItemDone: (eventId: string, itemId: string) => `/api/agendas/${eventId}/items/${itemId}/done`,
  calendar: {
    events: '/api/calendar/events',
    feed: '/api/calendar/feed.ics',
    feedToken: '/api/calendar/feed-token',
    event: (eventId: string) => `/api/calendar/events/${eventId}`,
    availability: (eventId: string) => `/api/calendar/events/${eventId}/availability`,
  },
  availability: {
    week: '/api/availability/week',
    day: '/api/availability/day',
    vacations: '/api/availability/vacations',
    vacationById: (vacationId: string) => `/api/availability/vacations/${vacationId}`,
  },
  tasks: {
    mine: '/api/tasks/mine',
    all: '/api/tasks/all',
    assign: '/api/tasks',
    byId: (taskId: string) => `/api/tasks/${taskId}`,
    submit: (taskId: string) => `/api/tasks/${taskId}/submit`,
    approve: (taskId: string) => `/api/tasks/${taskId}/approve`,
    reject: (taskId: string) => `/api/tasks/${taskId}/reject`,
  },
  results: '/api/results',
  resultById: (matchResultId: string) => `/api/results/${matchResultId}`,
  matchTimeline: (matchResultId: string) => `/api/results/${matchResultId}/timeline`,
  matchInsights: (matchResultId: string) => `/api/results/${matchResultId}/insights`,
  matchSummary: (matchResultId: string) => `/api/results/${matchResultId}/insights/summary`,
  playerTrends: (matchResultId: string) => `/api/results/${matchResultId}/insights/trends`,
  matchAnalysis: (matchResultId: string) => `/api/results/${matchResultId}/analysis`,
  keyMoments: (matchResultId: string) => `/api/results/${matchResultId}/key-moments`,
  keyMomentsApproval: (matchResultId: string) => `/api/results/${matchResultId}/key-moments/approval`,
  excludeAnalysisPlayer: (matchResultId: string) => `/api/results/${matchResultId}/analysis/exclude`,
  includeAnalysisPlayer: (matchResultId: string) => `/api/results/${matchResultId}/analysis/include`,
  proStatus: (mapName: string | null | undefined) =>
    mapName ? `/api/pro-status?map=${mapName}` : '/api/pro-status',
  mapAnalytics: (mapName: string) => `/api/maps/${mapName}/analytics`,
  insightRatings: (matchResultId: string) => `/api/results/${matchResultId}/insight-ratings`,
  insightRating: (matchResultId: string, key: string) =>
    `/api/results/${matchResultId}/insight-ratings/${key}`,
  missedInsights: (matchResultId: string) => `/api/results/${matchResultId}/insight-ratings/missed`,
  exportInsightRatings: '/api/insight-ratings/export',
  insightSharing: (matchResultId: string, ratingId: string) =>
    `/api/results/${matchResultId}/insight-ratings/${ratingId}/sharing`,
  coachNotes: (matchResultId: string) => `/api/results/${matchResultId}/coach-notes`,
  roundReplay: (matchResultId: string, roundNumber: number) =>
    `/api/results/${matchResultId}/rounds/${roundNumber}/replay`,
  matchTacticMatches: (matchResultId: string) => `/api/results/${matchResultId}/tactic-matches`,
  attachResultDemo: (matchResultId: string) => `/api/results/${matchResultId}/demo`,
  analyzeResultDemo: '/api/results/analyze-demo',
  resultFaceitMatch: '/api/results/faceit-match',
  presignResultDemo: '/api/results/analyze-demo/presign',
  analyzeResultDemoFromStorage: '/api/results/analyze-demo/from-storage',
  tournaments: '/api/tournaments',
  tournamentById: (tournamentId: string) => `/api/tournaments/${tournamentId}`,
  leagues: '/api/leagues',
  leagueById: (leagueId: string) => `/api/leagues/${leagueId}`,
  bestPlaysGenerate: '/api/best-plays/generate',
  bestPlaysReplay: (demoId: string, roundNumber: number, side: string) =>
    `/api/best-plays/demos/${demoId}/rounds/${roundNumber}/replay?side=${side}`,
  nades: '/api/nades',
  nadeById: (nadeId: string) => `/api/nades/${nadeId}`,
  nadePosition: (nadeId: string) => `/api/nades/${nadeId}/position`,
  nadeVideo: (nadeId: string) => `/api/nades/${nadeId}/video`,
  mapStrategy: {
    positions: (mapName: string, side: string) => `/api/map-strategy/${mapName}/${side}`,
    set: '/api/map-strategy',
    remove: (positionId: string) => `/api/map-strategy/${positionId}`,
    textAnnotations: (mapName: string, side: string) =>
      `/api/map-strategy/${mapName}/${side}/text-annotations`,
    addTextAnnotation: '/api/map-strategy/text-annotations',
    textAnnotationById: (annotationId: string) => `/api/map-strategy/text-annotations/${annotationId}`,
  },
  tactics: {
    list: '/api/tactics',
    byId: (tacticId: string) => `/api/tactics/${tacticId}`,
    importDemoExtract: '/api/tactics/import-demo/extract',
    importDemo: '/api/tactics/import-demo',
    effectiveness: (mapName: string) => `/api/tactics/effectiveness?mapName=${mapName}`,
    myTasks: (mapName?: string) =>
      mapName ? `/api/tactics/my-tasks?mapName=${mapName}` : '/api/tactics/my-tasks',
  },
  playbookRules: {
    list: (mapName: string) => `/api/playbook-rules?mapName=${mapName}`,
    set: '/api/playbook-rules',
  },
  analysisBoards: {
    list: (mapName?: string) =>
      mapName ? `/api/analysis-boards?mapName=${mapName}` : '/api/analysis-boards',
    byId: (boardId: string) => `/api/analysis-boards/${boardId}`,
    presignImageUpload: '/api/analysis-boards/presign-image-upload',
    fromRound: '/api/analysis-boards/from-round',
  },
  trainingMaterials: '/api/training-materials',
  matchStats: (matchResultId: string) => `/api/matches/${matchResultId}/stats`,
  statsMine: '/api/stats/mine',
  teamTrend: '/api/stats/team-trend',
  statsLeaderboard: (category?: string) =>
    category ? `/api/stats/leaderboard?category=${category}` : '/api/stats/leaderboard',
  statsAdvanced: (category?: string, map?: string, last?: number) => {
    const params = new URLSearchParams()
    if (category) params.set('category', category)
    if (map) params.set('map', map)
    if (last) params.set('last', String(last))
    const query = params.toString()
    return query ? `/api/stats/advanced?${query}` : '/api/stats/advanced'
  },
  gamePlan: (eventId: string) => `/api/game-plans/${eventId}`,
  veto: {
    suggestion: (opponent: string) => `/api/veto/suggestion?opponent=${encodeURIComponent(opponent)}`,
    event: (eventId: string) => `/api/veto/events/${eventId}`,
  },
  mapPool: {
    list: (category?: string) => (category ? `/api/map-pool?category=${category}` : '/api/map-pool'),
    byMap: (mapName: string) => `/api/map-pool/${mapName}`,
  },
  opponents: {
    list: '/api/opponents',
    faceitLinkPreview: (source: string) =>
      `/api/opponents/report/link-preview?source=${encodeURIComponent(source)}`,
    listWithHidden: '/api/opponents?includeHidden=true',
    deletePreview: (name: string) => `/api/opponents/delete-preview?name=${encodeURIComponent(name)}`,
    remove: (name: string, includeHistory: boolean) =>
      `/api/opponents?name=${encodeURIComponent(name)}&includeHistory=${includeHistory}`,
    hide: '/api/opponents/hide',
    unhide: '/api/opponents/unhide',
    rename: '/api/opponents/rename',
    profile: (name: string) => `/api/opponents/profile?name=${encodeURIComponent(name)}`,
    notes: '/api/opponents/notes',
    noteById: (noteId: string) => `/api/opponents/notes/${noteId}`,
    report: (name: string) => `/api/opponents/report?name=${encodeURIComponent(name)}`,
    reportLink: '/api/opponents/report/link',
    reportRefresh: (name: string) => `/api/opponents/report/refresh?name=${encodeURIComponent(name)}`,
    demos: (name: string) => `/api/opponents/report/demos?name=${encodeURIComponent(name)}`,
    analyzeDemo: '/api/opponents/report/demos',
    demoById: (demoId: string) => `/api/opponents/report/demos/${demoId}`,
    demoTeam: (demoId: string) => `/api/opponents/report/demos/${demoId}/team`,
    demoReplay: (demoId: string, roundNumber: number) =>
      `/api/opponents/report/demos/${demoId}/rounds/${roundNumber}/replay`,
    faceitDemoDownload: '/api/opponents/report/demos/faceit-download',
    demoInsights: (name: string) => `/api/opponents/report/demo-insights?name=${encodeURIComponent(name)}`,
    faceitPlayerLookup: '/api/opponents/report/players/faceit-lookup',
  },
  teamInfo: {
    list: '/api/team-info',
    byId: (id: string) => `/api/team-info/${id}`,
    order: '/api/team-info/order',
  },
  attendance: {
    summary: '/api/attendance/summary',
    incidents: (userId?: string) =>
      userId ? `/api/attendance/incidents?userId=${userId}` : '/api/attendance/incidents',
    incidentById: (incidentId: string) => `/api/attendance/incidents/${incidentId}`,
  },
  jobs: {
    byId: (jobId: string) => `/api/jobs/${jobId}`,
  },
} as const

/** When a demo upload is given up: no bytes moving (`stallMs`), no answer to a sent file (`responseMs`) or to a small
 * request that starts or checks an analysis (`requestMs`). The total time is never limited. */
export const UPLOAD_TIMEOUTS = { stallMs: 60_000, responseMs: 120_000, requestMs: 60_000 } as const

/** How a newly deployed build is detected and loaded. `deferWhileUnsaved` keeps the blocking window away while a
 * form holds unsaved changes or something is being sent; a bar is shown instead. */
export const PWA_UPDATE_SETTINGS = {
  checkIntervalMs: 60_000,
  minCheckGapMs: 3_000,
  /** Spread of the check after the server dropped everyone, so clients do not all ask at once. */
  reconnectJitterMs: 3_000,
  refreshTimeoutMs: 15_000,
  workerSwitchTimeoutMs: 3_000,
  shellUrl: '/',
  /** Cache of app pages kept by the service worker (vite.config.ts). */
  shellCacheName: 'app-shell',
  deferWhileUnsaved: true,
} as const

/** Waits between attempts to restore the live connection. Denser than the library default (0, 2, 10, 30 s), so that
 * after a deploy the connection, and with it the version check, is back within seconds. */
export const REALTIME_RECONNECT_DELAYS_MS = [
  0, 2_000, 3_000, 3_000, 5_000, 5_000, 5_000, 10_000, 10_000, 15_000, 30_000,
]

/** Background jobs: status poll interval without a live SignalR connection, and the slower safety poll while connected
 * (pushes on the `job:{id}` topic normally drive the refetches). */
export const JOB_SETTINGS = { pollIntervalMs: 2_000, connectedPollIntervalMs: 10_000 } as const

/** Limits of the "from demos" generator, mirroring the backend validator and MapRadarSupport. */
export const BEST_PLAYS_SETTINGS = {
  defaultNades: 5,
  maxNades: 20,
  defaultTactics: 3,
  maxTactics: 10,
  unverifiedRadarMaps: ['Dust2', 'Inferno'],
} as const

export const STORAGE_KEYS = {
  /** Which generated results were already saved to the Playbook, kept for the browser tab. */
  savedPlays: 'harnashub.savedPlays',
  /** Map last looked at in the Playbook, where a visit without an address starts. */
  playbookMap: 'harnashub.playbookMap',
  /** Token kept by versions before the session cookie; removed once the cookie takes over. */
  accessToken: 'harnashub.accessToken',
  /** Profile of the signed-in account (no secrets). */
  session: 'harnashub.session',
  /** Set while the server has not confirmed a sign-out. */
  logoutPending: 'harnashub.logoutPending',
  /** Background jobs a tab is following (sessionStorage), so a refresh finds them again. */
  jobSlots: 'harnashub.jobSlots',
  /** Set before reloading for a new build, so a reload that brought the old one again is reported (sessionStorage). */
  updateAttempt: 'harnashub.updateAttempt',
  steamBannerSnoozedUntil: (userId: string) => `harnashub.steamBannerSnoozedUntil.${userId}`,
} as const

/** How long "Później" hides the dashboard's "Connect Steam" reminder. */
export const STEAM_BANNER_SNOOZE_MS = 7 * 24 * 60 * 60 * 1000

/** Public Steam profile page of a connected account. */
export const steamProfileUrl = (steamId64: string) =>
  `https://steamcommunity.com/profiles/${encodeURIComponent(steamId64)}`

/** Sidebar navigation: localStorage key of the collapsed flag and the two widths (px) the layout offsets content by. */
export const SIDEBAR_SETTINGS = {
  storageKey: 'harnashub.sidebarCollapsed',
  expandedWidthPx: 240,
  collapsedWidthPx: 64,
} as const

/** Loading and toast timings shared by the UI components (milliseconds). */
export const UI_TIMINGS = {
  skeletonDelayMs: 150,
  skeletonMinMs: 300,
  slowNoticeMs: 8_000,
  toastMs: 5_000,
  undoToastMs: 8_000,
  maxToasts: 3,
} as const

/** Server data: how long it counts as fresh and how often a network/5xx failure is retried. */
export const QUERY_SETTINGS = { staleTimeMs: 30_000, retries: 1 } as const

/** How much the visible viewport must shrink (px) to count as an open on-screen keyboard. */
export const KEYBOARD_MIN_HEIGHT_PX = 150
