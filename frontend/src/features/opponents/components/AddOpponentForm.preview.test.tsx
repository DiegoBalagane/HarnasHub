import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { AddOpponentForm } from './AddOpponentForm'

const room = 'https://www.faceit.com/pl/cs2/room/1-8da435dc-78fc-42f1-85ca-02f3e4d02a7e'

/** Answers the link preview with these names and the opponent list with nothing. */
function mockPreview(names: string[]) {
  vi.stubGlobal(
    'fetch',
    vi.fn(async (input: string | URL | Request) => {
      const body = String(input).includes('link-preview') ? { names } : []
      return new Response(JSON.stringify(body), { status: 200 })
    }),
  )
}

describe('AddOpponentForm name from FACEIT', () => {
  it('lets the coach pick the opponent of a room we did not play, then keep typing over it', async () => {
    mockPreview(['team_Alpha', 'team_Bravo'])
    renderWithProviders(<AddOpponentForm />)
    const name = screen.getByPlaceholderText('Nazwa przeciwnika')

    await userEvent.click(screen.getByLabelText(/FACEIT/))
    await userEvent.paste(room)
    await userEvent.click(await screen.findByRole('button', { name: 'team_Bravo' }))

    expect(name).toHaveValue('team_Bravo')
    await userEvent.clear(name)
    expect(name).toHaveValue('')
  })

  it('fills the name when the link points at one team', async () => {
    mockPreview(['Bravo Esports'])
    renderWithProviders(<AddOpponentForm />)

    await userEvent.click(screen.getByLabelText(/FACEIT/))
    await userEvent.paste(room)

    await waitFor(() => expect(screen.getByPlaceholderText('Nazwa przeciwnika')).toHaveValue('Bravo Esports'))
  })
})
