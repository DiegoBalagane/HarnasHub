import type {
  OpponentDemoInsights,
  OpponentDemoPlayer,
  OpponentDemoSource,
  OpponentFinding,
} from '../../services/opponentDemoInsightsApi'
import type { OpponentDemo } from '../../services/opponentDemosApi'
import type { OpponentReport } from '../../services/opponentReportApi'
import type { OpponentMatch } from '../../services/opponentsApi'

/** Test data: a finding with its sample. */
export const finding = (key: string, overrides: Partial<OpponentFinding> = {}): OpponentFinding => ({
  key,
  category: 'T',
  mapName: 'Mirage',
  text: `Atakują A (${key})`,
  count: 18,
  sample: 24,
  unit: 'rund T',
  demos: 2,
  confidence: 'Medium',
  ...overrides,
})

/** Test data: an uploaded demo source that counts. */
export const source = (overrides: Partial<OpponentDemoSource> = {}): OpponentDemoSource => ({
  kind: 'Upload',
  sourceId: 'demo-1',
  mapName: 'Mirage',
  playedAtUtc: null,
  roundsCount: 24,
  ourScore: null,
  opponentScore: null,
  status: 'Included',
  ...overrides,
})

/** Test data: the insights of one opponent. */
export const insights = (overrides: Partial<OpponentDemoInsights> = {}): OpponentDemoInsights => ({
  summary: { storageConfigured: true, matches: 0, matchesWithDemo: 0, includedDemos: 1, rounds: 24 },
  sources: [source()],
  findings: [finding('a')],
  maps: [],
  players: [],
  ...overrides,
})

/** Test data: an uploaded demo whose opponent team may be unknown. */
export const demo = (overrides: Partial<OpponentDemo> = {}): OpponentDemo => ({
  id: 'demo-1',
  mapName: 'Mirage',
  rawMapName: 'de_mirage',
  playedAtUtc: null,
  source: 'Upload',
  faceitMatchId: null,
  roundsCount: 24,
  teamResolved: true,
  opponentTeam: 'A',
  teams: [
    { team: 'A', steamIds: ['1'], names: ['alfa'] },
    { team: 'B', steamIds: ['2'], names: ['bravo'] },
  ],
  createdAtUtc: '2026-12-12T10:00:00Z',
  ...overrides,
})

/** Test data: a player seen in the demos. */
export const demoPlayer = (overrides: Partial<OpponentDemoPlayer> = {}): OpponentDemoPlayer => ({
  steamId64: '7656',
  name: 'sniper',
  rounds: 24,
  demos: 1,
  matchesAgainstUs: 0,
  maps: ['Mirage'],
  kills: 20,
  openingDuels: 8,
  openingWins: 5,
  awpKills: 9,
  clutchAttempts: 2,
  clutchWins: 1,
  lastSeenAtUtc: null,
  faceit: null,
  ...overrides,
})

/** Test data: a match of ours against them. */
export const ourMatch = (overrides: Partial<OpponentMatch> = {}) =>
  ({
    matchResultId: 'match-1',
    playedAtUtc: '2026-11-01T18:00:00Z',
    mapName: 'Nuke',
    ourScore: 13,
    opponentScore: 9,
    ...overrides,
  }) as OpponentMatch

/** Test data: a report of an opponent without a FACEIT link. */
export const report = (overrides: Partial<OpponentReport> = {}): OpponentReport =>
  ({
    opponentName: 'Rival',
    faceitConfigured: true,
    link: null,
    dataSyncedAtUtc: null,
    generatedAtUtc: '2026-12-20T10:00:00Z',
    theirTeamGames: 0,
    theirSoloGames: 0,
    nextEventId: null,
    maps: [],
    vetoPlans: [],
    insights: [],
    form: { lastGames: [] },
    individualForm: null,
    activeLineup: null,
    playersToWatch: [],
    unresolvedOurPlayers: [],
    ...overrides,
  }) as OpponentReport
