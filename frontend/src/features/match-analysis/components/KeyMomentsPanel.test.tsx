import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { keyMomentsApi, type KeyMoments, type KeyMomentsReview } from '../../../services/keyMomentsApi'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { ApiError } from '../../../services/apiClient'
import { KeyMomentsPanel } from './KeyMomentsPanel'

let allowed = true
vi.mock('../../auth/hooks/useIsCoachOrManager', () => ({ useIsCoachOrManager: () => allowed }))
vi.mock('./RoundReplayModal', () => ({
  RoundReplayModal: ({ initialRound }: { initialRound: number }) => <p>odtwarzanie {initialRound}</p>,
}))

const content = {
  moments: [
    {
      id: 'r14-3',
      roundNumber: 14,
      kind: 'Loss' as const,
      title: 'Runda 14, 0:42: strata zawodnika w 5v4.',
      detail: 'Szansa na rundę spadła z 71% do 48%.',
    },
    {
      id: 'r6-1',
      roundNumber: 6,
      kind: 'Gain' as const,
      title: 'Runda 6, 0:10: eliminacja rywala w 5v5.',
      detail: 'Szansa na rundę wzrosła z 50% do 70%.',
    },
  ],
  winnableRounds: [19],
  untradedSummary: 'Śmierci bez pomszczenia: 9.',
}

const review = (patch: Partial<KeyMomentsReview> = {}): KeyMomentsReview => ({
  fingerprint: 'abc',
  approved: false,
  outdated: false,
  approvedAtUtc: null,
  approvedByName: null,
  hiddenMomentIds: [],
  testedOnOwnMatches: true,
  ...patch,
})

function show(data: KeyMoments) {
  const get = vi.spyOn(keyMomentsApi, 'get').mockResolvedValue(data)
  const view = renderWithProviders(<KeyMomentsPanel matchResultId="m1" />)
  return { get, ...view }
}

const ready = (patch: Partial<KeyMomentsReview> = {}): KeyMoments => ({
  status: 'Ready',
  content,
  review: review(patch),
})

describe('KeyMomentsPanel', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
    allowed = true
  })

  it('shows a player nothing when there is nothing shared', async () => {
    allowed = false
    const { get, container } = show({ status: 'Hidden', content: null, review: null })

    await waitFor(() => expect(get).toHaveBeenCalled())

    expect(container).toBeEmptyDOMElement()
  })

  it('shows a player nothing, not even an error, when the request fails', async () => {
    allowed = false
    const get = vi.spyOn(keyMomentsApi, 'get').mockRejectedValue(new ApiError(500, 'boom'))
    const { container } = renderWithProviders(<KeyMomentsPanel matchResultId="m1" />)

    await waitFor(() => expect(get).toHaveBeenCalled())

    await waitFor(() => expect(container).toBeEmptyDOMElement())
  })

  it('shows a player the shared moments without any controls and replays a round', async () => {
    allowed = false
    show({ status: 'Ready', content, review: null })

    expect(await screen.findByText('Runda 14, 0:42: strata zawodnika w 5v4.')).toBeInTheDocument()
    expect(screen.getByText('Śmierci bez pomszczenia: 9.')).toBeInTheDocument()
    expect(screen.queryByRole('checkbox')).toBeNull()
    expect(screen.queryByRole('button', { name: 'Udostępnij drużynie' })).toBeNull()

    await userEvent.click(screen.getByRole('button', { name: 'Odtwórz rundę 19' }))

    expect(screen.getByText('odtwarzanie 19')).toBeInTheDocument()
  })

  it('explains to a coach why there is nothing to show', async () => {
    show({ status: 'NoPositions', content: null, review: null })

    expect(await screen.findByText(/bez pozycji graczy/)).toBeInTheDocument()
  })

  it('shares only the ticked moments', async () => {
    const approve = vi.spyOn(keyMomentsApi, 'approve').mockResolvedValue()
    show(ready({ testedOnOwnMatches: false }))

    expect(
      await screen.findByText('Model nie był jeszcze sprawdzony na naszych meczach.'),
    ).toBeInTheDocument()
    await userEvent.click(screen.getByRole('checkbox', { name: /Runda 6/ }))
    await userEvent.click(screen.getByRole('button', { name: 'Udostępnij drużynie' }))

    expect(approve).toHaveBeenCalledWith('m1', 'abc', ['r14-3'])
  })

  it('warns when the model does worse on our matches than a plain table', async () => {
    show(ready({ ownMatchesWarning: true }))

    expect(await screen.findByText(/myli się bardziej niż prosta tabela/)).toBeInTheDocument()
  })

  it('takes a shared choice back', async () => {
    const revoke = vi.spyOn(keyMomentsApi, 'revoke').mockResolvedValue()
    show(
      ready({
        approved: true,
        approvedAtUtc: '2026-12-25T10:00:00Z',
        approvedByName: 'Trener',
        hiddenMomentIds: ['r6-1'],
      }),
    )

    expect(await screen.findByText(/Udostępnione .* przez Trener/)).toBeInTheDocument()
    expect(screen.getByRole('checkbox', { name: /Runda 6/ })).not.toBeChecked()
    expect(screen.queryByRole('button', { name: 'Zapisz wybór' })).toBeNull()
    await userEvent.click(screen.getByRole('button', { name: 'Cofnij udostępnienie' }))

    expect(revoke).toHaveBeenCalledWith('m1')
  })

  it('says when an earlier approval no longer applies and shows a refused save', async () => {
    vi.spyOn(keyMomentsApi, 'approve').mockRejectedValue(new ApiError(409, 'Dane się zmieniły.'))
    show(ready({ outdated: true }))

    expect(await screen.findByText(/przestało obowiązywać/)).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Udostępnij drużynie' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Dane się zmieniły.')
  })
})
