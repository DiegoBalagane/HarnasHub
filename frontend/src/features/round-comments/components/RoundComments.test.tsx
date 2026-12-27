import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { stubRoutes, writes } from '../../../test/stubRoutes'
import { RoundComments } from './RoundComments'

const comments = [
  { id: 'c1', roundNumber: 3, text: 'Za wolno', authorName: 'Ann', taggedName: 'Bob', canDelete: true },
  { id: 'c2', roundNumber: 4, text: 'Dobre wejście', authorName: 'Ann', taggedName: null, canDelete: false },
]

function renderRound(roundNumber: number) {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  const ui = (round: number) => (
    <QueryClientProvider client={client}>
      <RoundComments matchResultId="m1" roundNumber={round} />
    </QueryClientProvider>
  )
  const view = render(ui(roundNumber))
  return { showRound: (round: number) => view.rerender(ui(round)) }
}

describe('RoundComments', () => {
  it('shows the comments of the watched round only and deletes an own one', async () => {
    const fetchMock = stubRoutes({ 'round-comments': comments })
    renderRound(3)

    expect(await screen.findByText('Za wolno')).toBeInTheDocument()
    expect(screen.queryByText('Dobre wejście')).not.toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Usuń' }))

    await waitFor(() => expect(writes(fetchMock)[0]).toMatchObject({ method: 'DELETE' }))
  })

  it('keeps a draft with the round it was started on while the replay moves on', async () => {
    const fetchMock = stubRoutes({ 'round-comments': comments })
    const { showRound } = renderRound(3)

    await userEvent.type(screen.getByRole('textbox', { name: 'Komentarz (runda 3)' }), 'Uwaga')
    showRound(4)
    await userEvent.click(screen.getByRole('button', { name: 'Dodaj' }))

    await waitFor(() =>
      expect(writes(fetchMock)[0]?.body).toEqual({ roundNumber: 3, text: 'Uwaga', taggedUserId: null }),
    )
  })
})
