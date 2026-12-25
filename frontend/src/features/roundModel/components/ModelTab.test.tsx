import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { modelApi, type ModelVersion, type TrainingDemos } from '../../../services/modelApi'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { useModelUploadStore } from '../stores/useModelUploadStore'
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
    useModelUploadStore.setState({ items: [] })
  })

  it('shows the empty states and explains why training is blocked', async () => {
    mock({})
    renderWithProviders(<ModelTab />)

    expect(await screen.findByText('Nie ma jeszcze żadnej demki.')).toBeInTheDocument()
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

    expect(activate.mock.calls[0][0]).toBe('v1')
  })

  it('asks once for the date and source of the picked demos', async () => {
    mock({})
    const enqueue = vi.fn()
    useModelUploadStore.setState({ enqueue })
    renderWithProviders(<ModelTab />)
    const input = await screen.findByLabelText('Pliki demek')

    await userEvent.upload(input, [
      new File(['a'], 'a.dem', { lastModified: Date.UTC(2026, 4, 3, 12) }),
      new File(['b'], 'b.dem'),
    ])
    await userEvent.type(screen.getByLabelText('Źródło'), 'HLTV')
    await userEvent.click(screen.getByRole('button', { name: 'Wyślij' }))

    const [files, playedAt, source] = enqueue.mock.calls[0]
    expect([files.length, playedAt, source]).toEqual([2, '2026-05-03T12:00:00Z', 'HLTV'])
  })

  it('says when the data cannot be loaded', async () => {
    vi.spyOn(modelApi, 'getDemos').mockRejectedValue(new Error('boom'))
    vi.spyOn(modelApi, 'getVersions').mockRejectedValue(new Error('boom'))
    renderWithProviders(<ModelTab />)

    expect(await screen.findByRole('alert')).toHaveTextContent('Nie udało się pobrać danych modelu.')
  })
})
