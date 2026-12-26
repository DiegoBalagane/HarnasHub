import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { AttachDemoButton } from './AttachDemoButton'
import { AttachDemoNotice } from './AttachDemoNotice'

const attach = vi.hoisted(() => ({
  start: vi.fn(),
  result: undefined as object | undefined,
  error: null as string | null,
}))

vi.mock('../hooks/useMatchAnalysis', () => ({
  useAttachDemo: () => ({
    start: attach.start,
    isBusy: false,
    isStarting: false,
    isSucceeded: attach.result !== undefined,
    result: attach.result,
    uploadPercent: null,
    error: attach.error,
  }),
}))
vi.mock('../../results/hooks/useResults', () => ({
  useResults: () => ({ data: [{ id: 'm1', ourScore: 0, opponentScore: 999, mapName: null }] }),
  useUpdateResult: () => ({ mutate: vi.fn(), isPending: false, isError: false, error: null }),
}))

const outcome = {
  matchResultId: 'm1',
  roundsCount: 23,
  parserVersion: 6,
  ourTeamResolved: true,
  demoOurScore: 10,
  demoOpponentScore: 13,
  demoMapName: 'Anubis',
}

describe('AttachDemoButton', () => {
  beforeEach(() => {
    attach.start.mockReset()
    attach.result = undefined
    attach.error = null
    mockFetch([])
  })

  it('reports a score and map that differ from the logged match, away from the button', () => {
    attach.result = outcome
    renderWithProviders(<AttachDemoNotice matchResultId="m1" />)

    expect(screen.getByRole('alert')).toHaveTextContent('Demka mówi 10:13, Anubis')
    expect(screen.getByRole('alert')).toHaveTextContent('0:999, bez mapy')
  })

  it('warns that the attached game is already logged under another match', () => {
    attach.result = {
      ...outcome,
      duplicateOf: { matchResultId: 'm2', opponent: 'Rywal', playedAtUtc: '2026-05-01T12:00:00Z' },
    }
    renderWithProviders(<AttachDemoNotice matchResultId="m1" />)

    expect(screen.getByRole('link', { name: 'Otwórz tamten mecz' })).toHaveAttribute('href', '/results/m2')
  })

  it('sends an incomplete demo again only when the coach says so', async () => {
    attach.result = { ...outcome, needsConfirmation: true }
    renderWithProviders(<AttachDemoButton matchResultId="m1" />)
    const demo = new File(['x'], 'a.dem')

    await userEvent.upload(screen.getByLabelText('Plik demki do meczu'), demo)
    expect(attach.start).toHaveBeenLastCalledWith({ file: demo, allowIncomplete: false })

    await userEvent.click(screen.getByRole('button', { name: 'Dołącz mimo to' }))
    expect(attach.start).toHaveBeenLastCalledWith({ file: demo, allowIncomplete: true })
  })

  it('runs a failed attach again without picking the file anew', async () => {
    attach.error = 'Brak połączenia'
    renderWithProviders(<AttachDemoButton matchResultId="m1" />)
    const demo = new File(['x'], 'a.dem')
    await userEvent.upload(screen.getByLabelText('Plik demki do meczu'), demo)

    await userEvent.click(screen.getByRole('button', { name: 'Spróbuj ponownie' }))

    expect(attach.start).toHaveBeenCalledTimes(2)
    expect(attach.start).toHaveBeenLastCalledWith({ file: demo, allowIncomplete: false })
  })
})
