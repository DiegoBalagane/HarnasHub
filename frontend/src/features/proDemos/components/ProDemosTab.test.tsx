import { act, render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { PRO_DEMO_UPLOAD } from '../../../constants'
import { proDemosApi, type ProBenchmarks, type ProDemos } from '../../../services/proDemosApi'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { useProUploadStore } from '../stores/useProUploadStore'
import { BenchmarkTable } from './BenchmarkTable'
import { ProDemosTab } from './ProDemosTab'

const demo = {
  id: 'd1',
  mapName: 'Mirage' as const,
  rawMapName: 'de_mirage',
  roundsCount: 22,
  playedAtUtc: '2026-05-01T12:00:00Z',
  source: 'HLTV',
  createdAtUtc: '2026-05-02T12:00:00Z',
  hasBenchmarks: false,
  fileName: null,
}

const value = {
  map: null,
  side: 'T' as const,
  variant: null,
  playersSeen: 10,
  samples: 900,
  minimumSample: 100,
  smallSample: false,
}

const benchmarks: ProBenchmarks = {
  minimumPlayers: 5,
  minimumPlayerSample: 5,
  minimumTotalSample: 40,
  demoCount: 3,
  values: [
    { ...value, metric: 'Kast', median: 0.74, percentile25: 0.7, percentile75: 0.78, players: 8 },
    {
      ...value,
      metric: 'Retake',
      median: null,
      percentile25: null,
      percentile75: null,
      players: 2,
      minimumSample: 5,
    },
  ],
}

const job = {
  progress: 0,
  stage: null,
  error: null,
  duplicateReason: null,
  createdAtUtc: '2026-05-02T12:00:00Z',
}

function mock(data: Partial<ProDemos> = {}, values: ProBenchmarks = benchmarks) {
  vi.spyOn(proDemosApi, 'getDemos').mockResolvedValue({
    storageConfigured: true,
    demos: [],
    jobs: [],
    ...data,
  })
  vi.spyOn(proDemosApi, 'getBenchmarks').mockResolvedValue(values)
  vi.spyOn(proDemosApi, 'getCoverage').mockResolvedValue({ goal: 15, pendingDemos: 0, maps: [] })
}

describe('ProDemosTab', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
    useProUploadStore.setState({ items: [] })
  })

  it('asks once for the date and source of the picked demos', async () => {
    mock()
    const enqueue = vi.fn()
    useProUploadStore.setState({ enqueue })
    renderWithProviders(<ProDemosTab />)

    await userEvent.upload(await screen.findByLabelText('Pliki demek'), [
      new File(['a'], 'a.dem', { lastModified: Date.UTC(2026, 4, 3, 12) }),
      new File(['b'], 'b.dem'),
    ])
    await userEvent.type(screen.getByLabelText('Źródło'), 'HLTV')
    await userEvent.click(screen.getByRole('button', { name: 'Wyślij' }))

    const [files, playedAt, source] = enqueue.mock.calls[0]
    expect([files.length, playedAt, source]).toEqual([2, '2026-05-03T12:00:00Z', 'HLTV'])
  })

  it('rejects archives and files over the limit by name', async () => {
    mock()
    renderWithProviders(<ProDemosTab />)
    const huge = new File(['x'], 'huge.dem')
    Object.defineProperty(huge, 'size', { value: PRO_DEMO_UPLOAD.maxBytes + 1 })

    await userEvent.upload(await screen.findByLabelText('Pliki demek'), [new File(['a'], 'a.rar'), huge], {
      applyAccept: false,
    })

    expect(screen.getByText(/Pominięto pliki puste albo inne niż .dem: 1/)).toHaveTextContent(
      '.rar, .zip i .zst',
    )
    expect(screen.getByText(/większe niż 600 MB/)).toHaveTextContent('huge.dem')
    expect(screen.queryByRole('button', { name: 'Wyślij' })).not.toBeInTheDocument()
  })

  it('shows the state and error of uploads, removes a failed one and marks demos without values', async () => {
    const dismiss = vi.spyOn(proDemosApi, 'dismissJob').mockResolvedValue()
    mock({
      demos: [demo],
      jobs: [
        { ...job, jobId: 'j1', fileName: 'queued.dem', status: 'Queued' },
        { ...job, jobId: 'j2', fileName: 'bad.dem', status: 'Failed', error: 'Nie udało się odczytać.' },
      ],
    })
    renderWithProviders(<ProDemosTab />)

    expect(await screen.findByText('queued.dem · w kolejce')).toBeInTheDocument()
    expect(screen.getByText('Nie udało się odczytać.')).toBeInTheDocument()
    expect(screen.getByText(/Bez wartości odniesienia/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Usuń z listy: queued.dem' })).not.toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Usuń z listy: bad.dem' }))

    expect(dismiss.mock.calls[0][0]).toBe('j2')
  })

  it('shows median and range, or how many players are still missing', async () => {
    mock()
    renderWithProviders(<ProDemosTab />)
    await screen.findByRole('table')
    await userEvent.selectOptions(screen.getByLabelText('Mapa'), '')

    const row = (name: string) => screen.getByRole('rowheader', { name }).closest('tr')!
    expect(within(row('KAST (T)')).getByText('74%')).toBeInTheDocument()
    expect(within(row('KAST (T)')).getByText('70%–78%')).toBeInTheDocument()
    expect(row("Retake'i (T)")).toHaveTextContent('za mało przypadków (2 z 5 graczy)')
  })

  it('marks a value from a small sample with text', () => {
    const small = { ...benchmarks.values[0], smallSample: true }
    render(<BenchmarkTable data={{ ...benchmarks, values: [small] }} />)

    expect(screen.getByRole('cell', { name: /74%/ })).toHaveTextContent('mało danych')
  })

  it('tells missing data in the demos apart from too few events', () => {
    const missing = { ...benchmarks.values[1], minimumSample: 5 }
    const empty = { ...missing, metric: 'FlashToKill', playersSeen: 0, players: 0, samples: 0 }
    const thin = { ...missing, metric: 'Clutches', players: 6, samples: 33 }
    render(<BenchmarkTable data={{ ...benchmarks, values: [empty, thin] }} />)

    const [first, second] = screen.getAllByRole('row').slice(1)
    expect(first).toHaveTextContent('brak danych w demkach')
    expect(second).toHaveTextContent('za mało przypadków (razem 33)')
    expect(screen.queryByText('mało danych')).not.toBeInTheDocument()
  })

  it('takes the limits of the small sample from the API', () => {
    render(<BenchmarkTable data={{ ...benchmarks, minimumPlayerSample: 7, minimumTotalSample: 55 }} />)

    expect(screen.getByText(/Typowy zakres/)).toHaveTextContent('po co najmniej 7 przypadków i 55 razem')
  })

  it('says a row without a small level lacks players with a full sample', () => {
    const zone = { ...benchmarks.values[1], metric: 'RepeatedDeathZone', minimumSample: 30, players: 1 }
    render(<BenchmarkTable data={{ ...benchmarks, values: [zone] }} />)

    expect(screen.getAllByRole('row')[1]).toHaveTextContent('za mało graczy z pełnymi danymi (1 z 5)')
  })

  it('has no role card or role filter', async () => {
    mock()
    renderWithProviders(<ProDemosTab />)

    expect(await screen.findByLabelText('Mapa')).toBeInTheDocument()
    expect(screen.queryByLabelText('Rola')).not.toBeInTheDocument()
    expect(screen.queryByLabelText('Plik ról')).not.toBeInTheDocument()
  })

  it('keeps the table and its filters while the values load again after a new demo', async () => {
    mock()
    renderWithProviders(<ProDemosTab />)
    await userEvent.selectOptions(await screen.findByLabelText('Strona'), 'CT')
    vi.mocked(proDemosApi.getBenchmarks).mockReturnValue(new Promise(() => {}))
    vi.mocked(proDemosApi.getDemos).mockResolvedValue({ storageConfigured: true, demos: [demo], jobs: [] })

    const upload = { id: 'u1', file: new File(['a'], 'a.dem'), playedAtUtc: demo.playedAtUtc, source: 'HLTV' }
    act(() => useProUploadStore.setState({ items: [{ ...upload, status: 'done', progress: 1 }] }))

    expect(await screen.findByText('Demki pro w bazie: 1')).toBeInTheDocument()
    expect(screen.getByLabelText('Strona')).toHaveValue('CT')
  })

  it('confirms before removing a demo', async () => {
    const remove = vi.spyOn(proDemosApi, 'deleteDemo').mockResolvedValue()
    mock({ demos: [demo] })
    renderWithProviders(<ProDemosTab />)

    await userEvent.click(await screen.findByRole('button', { name: /^Usuń: Mirage/ }))
    expect(remove).not.toHaveBeenCalled()
    await userEvent.click(within(screen.getByRole('alertdialog')).getByRole('button', { name: 'Usuń' }))

    expect(remove.mock.calls[0][0]).toBe('d1')
  })
})
