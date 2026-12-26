import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { AnalyzeDemoResult } from '../../../services/resultsApi'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { AddResultForm } from './AddResultForm'

const analysisState = vi.hoisted(() => ({
  result: undefined as AnalyzeDemoResult | undefined,
  reset: vi.fn(),
  saved: [] as object[],
}))

vi.mock('../hooks/useResults', () => ({
  useResults: () => ({ data: analysisState.saved }),
  useAddResult: () => ({ mutate: vi.fn(), isPending: false, isError: false, error: null }),
  useAnalyzeDemo: () => ({
    start: vi.fn(),
    reset: analysisState.reset,
    cancel: vi.fn(),
    job: undefined,
    result: analysisState.result,
    isStarting: false,
    isRunning: false,
    isBusy: false,
    isSucceeded: analysisState.result !== undefined,
    error: null,
  }),
}))
vi.mock('../hooks/useTournaments', async (importOriginal) => ({
  ...(await importOriginal<object>()),
  useTournaments: () => ({ data: [] }),
}))
vi.mock('../hooks/useLeagues', async (importOriginal) => ({
  ...(await importOriginal<object>()),
  useLeagues: () => ({ data: [] }),
}))
vi.mock('../../opponentReport/hooks/useOpponentReport', () => ({
  useLinkOpponentFaceit: () => ({ start: vi.fn() }),
}))

const notesLabel = 'Notatki pomeczowe (opcjonalnie)'

function analysis(isMatchmaking = false): AnalyzeDemoResult {
  return {
    roundsPlayed: 24,
    mapName: 'Mirage',
    teamA: { playerNames: ['a'], steamIds: ['1'], ourScore: 13, opponentScore: 11 },
    teamB: { playerNames: ['b'], steamIds: ['2'], ourScore: 11, opponentScore: 13 },
    suggestedTeam: 'A',
    players: [],
    pendingTimelineKey: null,
    faceitMatch: {
      matchId: 'm1',
      competitionName: 'Cup',
      category: 'Tournament',
      playedAtUtc: '2026-10-01T18:00:00Z',
      mapName: 'Mirage',
      ourFactionIndex: 0,
      isMatchmaking,
      factions: [
        { name: 'Us', demoTeam: 'A', playerIds: [], nicknames: ['u'], linkedOpponentName: null },
        { name: 'Them', demoTeam: 'B', playerIds: [], nicknames: ['t'], linkedOpponentName: null },
      ],
    },
  } as unknown as AnalyzeDemoResult
}

describe('AddResultForm demo warnings', () => {
  beforeEach(() => {
    analysisState.result = undefined
    analysisState.saved = []
    mockFetch([])
  })

  it('warns about a hand-typed result that is already logged and still lets it be saved', async () => {
    analysisState.saved = [
      {
        id: 'm9',
        opponent: 'Rywal',
        ourScore: 13,
        opponentScore: 7,
        mapName: null,
        playedAtUtc: new Date().toISOString(),
      },
    ]
    renderWithProviders(<AddResultForm />)
    await userEvent.click(screen.getByRole('button', { name: 'Wpisz ręcznie' }))
    await userEvent.type(screen.getByLabelText('Rywal'), 'rywal ')
    await userEvent.type(screen.getByLabelText('Nasz wynik'), '13')
    await userEvent.type(screen.getByLabelText('Wynik rywala'), '7')

    expect(await screen.findByRole('alert')).toHaveTextContent('Taki wynik jest już zapisany')
    expect(screen.getByRole('button', { name: 'Zapisz wynik' })).toBeEnabled()
  })

  it('saves a truncated demo only after the coach confirms it', async () => {
    analysisState.result = { ...analysis(), faceitMatch: null, isIncomplete: true }
    renderWithProviders(<AddResultForm />)
    await userEvent.type(screen.getByLabelText('Rywal'), 'Rywal')

    expect(screen.getByRole('button', { name: 'Zapisz wynik' })).toBeDisabled()
    await userEvent.click(screen.getByRole('checkbox', { name: 'Zapisz mimo to' }))
    expect(screen.getByRole('button', { name: 'Zapisz wynik' })).toBeEnabled()
  })

  it('warns about a game that is already logged without blocking the save', async () => {
    analysisState.result = {
      ...analysis(),
      faceitMatch: null,
      duplicateOf: { matchResultId: 'm9', opponent: 'Rywale', playedAtUtc: '2026-10-01T18:00:00Z' },
    }
    renderWithProviders(<AddResultForm />)
    await userEvent.type(screen.getByLabelText('Rywal'), 'Rywal')

    expect(screen.getByRole('alert')).toHaveTextContent('Ten mecz jest już zapisany (Rywale')
    expect(screen.getByRole('link', { name: 'Otwórz zapisany mecz' })).toHaveAttribute('href', '/results/m9')
    expect(screen.getByRole('button', { name: 'Zapisz wynik' })).toBeEnabled()
  })

  it('says that there will be no rounds when the timeline could not be stored', () => {
    analysisState.result = { ...analysis(), timelineNote: 'Nie udało się zapisać rund z tej demki.' }
    renderWithProviders(<AddResultForm />)

    expect(screen.getByRole('alert')).toHaveTextContent('Nie udało się zapisać rund')
  })
})

describe('AddResultForm demo analysis prefill', () => {
  beforeEach(() => {
    analysisState.result = undefined
    mockFetch([])
  })

  it('keeps fields the coach already edited when the analysis finishes, and fills the untouched ones', async () => {
    renderWithProviders(<AddResultForm />)
    await userEvent.click(screen.getByRole('button', { name: 'Wpisz ręcznie' }))
    await userEvent.selectOptions(screen.getByLabelText('Rodzaj'), 'League')
    await userEvent.type(screen.getByLabelText('Nasz wynik'), '7')
    await userEvent.type(screen.getByLabelText(notesLabel), 'ważne notatki')

    analysisState.result = analysis()
    // Any state change re-renders the form; the slotted job result is then picked up by its effect.
    await userEvent.type(screen.getByLabelText(notesLabel), '!')

    expect(await screen.findByText(/Rund w demce: 24/)).toBeInTheDocument()
    expect(screen.getByLabelText('Rodzaj')).toHaveValue('League')
    expect(screen.getByLabelText('Nasz wynik')).toHaveValue(7)
    expect(screen.getByLabelText(notesLabel)).toHaveValue('ważne notatki!')
    expect(screen.getByLabelText('Mapa (opcjonalnie)')).toHaveValue('Mirage')
    expect(screen.getByLabelText('Rywal')).toHaveValue('Them')
  })

  it('applies category and score from the analysis when nothing was touched', async () => {
    analysisState.result = analysis()
    renderWithProviders(<AddResultForm />)

    expect(await screen.findByText(/Rund w demce: 24/)).toBeInTheDocument()
    expect(screen.getByLabelText('Rodzaj')).toHaveValue('Tournament')
    expect(screen.getByLabelText('Nasz wynik')).toHaveValue(13)
  })

  it.each([
    { isMatchmaking: false, checked: true },
    { isMatchmaking: true, checked: false },
  ])(
    'offers the FACEIT link checked=$checked when matchmaking=$isMatchmaking',
    async ({ isMatchmaking, checked }) => {
      analysisState.result = analysis(isMatchmaking)
      renderWithProviders(<AddResultForm />)

      const box = await screen.findByRole('checkbox', { name: /Powiąż rywala z FACEIT/ })
      expect((box as HTMLInputElement).checked).toBe(checked)
    },
  )

  it('says that a date taken from the file has to be checked', async () => {
    renderWithProviders(<AddResultForm />)

    await userEvent.upload(
      screen.getByLabelText('Plik demki'),
      new File(['demo'], 'match.dem', { lastModified: Date.UTC(2026, 9, 1) }),
    )

    expect(screen.getByText(/Data z pliku demki/)).toBeInTheDocument()
  })

  it('says what is still missing before saving', async () => {
    renderWithProviders(<AddResultForm />)
    await userEvent.click(screen.getByRole('button', { name: 'Wpisz ręcznie' }))
    await userEvent.type(screen.getByLabelText('Nasz wynik'), '13')

    expect(screen.getByText('Żeby zapisać, uzupełnij: rywal, wynik rywala.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Zapisz wynik' })).toBeDisabled()
  })

  it('starts with the demo step and shows the fields only after choosing to type', async () => {
    renderWithProviders(<AddResultForm />)
    expect(screen.getByLabelText('Plik demki')).toBeInTheDocument()
    expect(screen.queryByLabelText('Rywal')).not.toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Wpisz ręcznie' }))
    expect(screen.getByLabelText('Rywal')).toBeInTheDocument()
  })
})
