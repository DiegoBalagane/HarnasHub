import { act, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { modelApi, type ModelVersion, type TrainingDemos } from '../../../services/modelApi'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { useProUploadStore, type ProUploadItem } from '../../proDemos/stores/useProUploadStore'
import { ModelTab } from './ModelTab'

const demos: TrainingDemos = {
  storageConfigured: true,
  demos: [],
  maps: [{ map: 'Mirage', demos: 12 }],
  ownMatchCount: 3,
  matchCount: 15,
  roundCount: 300,
  minimumMatches: 100,
  minimumRounds: 2000,
  recommendedDemosPerMap: 15,
  canTrain: false,
}

const version = (number: number, patch: Partial<ModelVersion>): ModelVersion => ({
  id: `v${number}`,
  number,
  createdAtUtc: '2026-12-01T10:00:00Z',
  demoCount: 100,
  matchCount: 103,
  roundCount: 2400,
  ownMatchCount: 3,
  passed: true,
  isActive: false,
  compatible: true,
  evaluation: {
    testMatches: 31,
    testOwnMatches: 3,
    testRounds: 700,
    modelLogLoss: 0.5,
    baselineLogLoss: 0.55,
    constantLogLoss: 0.69,
    calibrationError: 0.03,
    activeLogLoss: null,
    calibration: [{ from: 0.6, to: 0.8, meanPredicted: 0.7, observed: 0.68, rounds: 100 }],
    criteria: [{ check: 'BeatsBaseline', status: 'Passed', reason: 'Lepszy od tabeli.' }],
  },
  ...patch,
})

function mock(data: Partial<TrainingDemos>, versions: ModelVersion[] = []) {
  vi.spyOn(modelApi, 'getDemos').mockResolvedValue({ ...demos, ...data })
  vi.spyOn(modelApi, 'getVersions').mockResolvedValue({ versions, trainingJobId: null })
}

describe('ModelTab', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
    useProUploadStore.setState({ items: [] })
  })

  it('shows what to do next above the panels', async () => {
    mock({})
    vi.spyOn(modelApi, 'getReadiness').mockResolvedValue({
      stage: 'CollectingData',
      matches: { have: 1, need: 100, missing: 99 },
      rounds: { have: 20, need: 2000, missing: 1980 },
      series: 1,
      proDemos: 1,
      ownMatches: 0,
      ownMatchesUnusable: [],
      matchesSinceLastTraining: null,
      failedChecks: [],
      ownMatchesReadyForKeyMoments: 0,
      nextStep: 'Brakuje meczów: 99.',
    })
    renderWithProviders(<ModelTab />)

    expect(await screen.findByRole('heading', { name: 'Co dalej' })).toBeInTheDocument()
    expect(screen.getByText('Brakuje meczów: 99.')).toBeInTheDocument()
  })

  it('shows the empty states and explains why training is blocked', async () => {
    mock({})
    renderWithProviders(<ModelTab />)

    expect(await screen.findByText('Demki pro w bazie: 0')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Demki pro/ })).toHaveAttribute('href', '/admin?tab=pro-demos')
    expect(screen.getByText('Nie ma jeszcze żadnej wersji.')).toBeInTheDocument()
    expect(screen.getByText('Mirage 12 z 15')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Trenuj model' })).toBeDisabled()
    expect(screen.getByText(/Trening jest zablokowany/)).toBeInTheDocument()
  })

  it('offers to switch on only a passed version and explains a failed one', async () => {
    const activate = vi.spyOn(modelApi, 'activate').mockResolvedValue()
    mock({ canTrain: true }, [
      version(2, {
        passed: false,
        evaluation: {
          ...version(2, {}).evaluation!,
          criteria: [{ check: 'BeatsBaseline', status: 'Failed', reason: 'Nie jest lepszy od tabeli.' }],
        },
      }),
      version(1, {}),
    ])
    renderWithProviders(<ModelTab />)

    const failed = await screen.findByRole('list', { name: 'Niespełnione warunki' })
    expect(within(failed).getByText('Nie jest lepszy od tabeli.')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Włącz wersję 2' })).not.toBeInTheDocument()
    expect(screen.getAllByText(/strona wygrywa rundę w 68%/)).toHaveLength(2)

    await userEvent.click(screen.getByRole('button', { name: 'Włącz wersję 1' }))
    const dialog = screen.getByRole('alertdialog', { name: 'Włączyć wersję 1?' })
    expect(within(dialog).getByText(/trener musi je udostępnić ponownie/)).toBeInTheDocument()
    expect(activate).not.toHaveBeenCalled()
    await userEvent.click(within(dialog).getByRole('button', { name: 'Włącz' }))

    expect(activate.mock.calls[0][0]).toBe('v1')
  })

  it('warns that approvals end before switching the model off, and can be cancelled', async () => {
    const deactivate = vi.spyOn(modelApi, 'deactivate').mockResolvedValue()
    mock({}, [version(1, { isActive: true })])
    renderWithProviders(<ModelTab />)

    await userEvent.click(await screen.findByRole('button', { name: 'Wyłącz model' }))
    const dialog = screen.getByRole('alertdialog', { name: 'Wyłączyć model?' })
    expect(within(dialog).getByText(/akceptacje trenera przestaną obowiązywać/)).toBeInTheDocument()
    await userEvent.click(within(dialog).getByRole('button', { name: 'Anuluj' }))

    expect(deactivate).not.toHaveBeenCalled()
  })

  it('refreshes the counts when an upload finishes', async () => {
    const upload: ProUploadItem = {
      id: 'u1',
      file: new File(['a'], 'a.dem'),
      playedAtUtc: '2026-05-03T12:00:00Z',
      source: 'HLTV',
      status: 'analysing',
      progress: 0,
    }
    useProUploadStore.setState({ items: [upload] })
    mock({})
    renderWithProviders(<ModelTab />)
    await screen.findByText('Demki pro w bazie: 0')
    expect(modelApi.getDemos).toHaveBeenCalledTimes(1)

    act(() => useProUploadStore.setState({ items: [{ ...upload, status: 'done' }] }))

    await waitFor(() => expect(modelApi.getDemos).toHaveBeenCalledTimes(2))
  })

  it('says when the data cannot be loaded', async () => {
    vi.spyOn(modelApi, 'getDemos').mockRejectedValue(new Error('boom'))
    vi.spyOn(modelApi, 'getVersions').mockRejectedValue(new Error('boom'))
    renderWithProviders(<ModelTab />)

    expect(await screen.findByRole('alert')).toHaveTextContent('Nie udało się pobrać danych modelu.')
  })

  it('marks a version that learned from our matches and does not offer to switch it on', async () => {
    mock({}, [version(1, { learnedFromOwnMatches: true })])
    renderWithProviders(<ModelTab />)

    expect(await screen.findByText('Uczyła się na naszych meczach')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Włącz wersję 1' })).toBeNull()
    expect(screen.getByText(/Uczy się tylko na demkach pro/)).toBeInTheDocument()
  })
})
