import { act, fireEvent, render, screen, within } from '@testing-library/react'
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
}

const value = {
  map: null,
  side: 'T' as const,
  role: null,
  variant: null,
  playersSeen: 10,
  samples: 900,
  minimumSample: 100,
}

const benchmarks: ProBenchmarks = {
  minimumPlayers: 5,
  demoCount: 3,
  rolePlayers: 0,
  values: [
    { ...value, metric: 'Kast', median: 0.74, percentile25: 0.7, percentile75: 0.78, players: 8 },
    { ...value, metric: 'Retake', median: null, percentile25: null, percentile75: null, players: 2 },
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
    expect(row("Retake'i (T)")).toHaveTextContent('za mało rund na gracza (pełna próba: 2 z 5 graczy)')
  })

  it('shows the rows again when the chosen role is no longer in the data', () => {
    const awper = { ...benchmarks.values[0], role: 'AWPer' as const }
    const { rerender } = render(
      <BenchmarkTable data={{ ...benchmarks, values: [...benchmarks.values, awper] }} />,
    )
    fireEvent.change(screen.getByLabelText('Rola'), { target: { value: 'AWPer' } })
    expect(screen.getAllByRole('rowheader')).toHaveLength(1)

    rerender(<BenchmarkTable data={benchmarks} />)

    expect(screen.getAllByRole('rowheader')).toHaveLength(2)
    expect(screen.getByLabelText('Rola')).toHaveDisplayValue('Wszyscy')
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

  it('sends the content of the role file', async () => {
    const setRoles = vi.spyOn(proDemosApi, 'setRoles').mockResolvedValue({ players: 1 })
    mock()
    renderWithProviders(<ProDemosTab />)

    await userEvent.upload(await screen.findByLabelText('Plik ról'), new File(['{"1":"AWPer"}'], 'r.json'))

    expect(await screen.findByText('Zapisano role graczy: 1.')).toBeInTheDocument()
    expect(setRoles).toHaveBeenCalledWith('{"1":"AWPer"}')
  })
})
