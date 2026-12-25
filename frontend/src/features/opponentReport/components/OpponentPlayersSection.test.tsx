import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { demoPlayer } from '../opponentDemo.fixtures'
import { OpponentPlayersSection } from './OpponentPlayersSection'

const render = (props: Partial<Parameters<typeof OpponentPlayersSection>[0]> = {}) =>
  renderWithProviders(
    <OpponentPlayersSection
      opponentName="Rival"
      players={[demoPlayer()]}
      faceitConfigured
      canManage
      {...props}
    />,
  )

const lookup = (status: string, nickname: string | null = null) => ({
  players: [{ steamId64: '7656', status, nickname, elo: 2100, skillLevel: 10 }],
  complete: true,
})

describe('OpponentPlayersSection', () => {
  afterEach(() => vi.unstubAllGlobals())

  it('links the found FACEIT profile', async () => {
    mockFetch(lookup('Found', 'pro player'))
    render()

    await userEvent.click(screen.getByRole('button', { name: 'Znajdź na FACEIT' }))

    expect(await screen.findByRole('link', { name: /FACEIT: pro player · 2100 ELO/ })).toHaveAttribute(
      'href',
      'https://www.faceit.com/en/players/pro%20player',
    )
  })

  it.each([
    ['NotFound', 'Brak konta FACEIT'],
    ['Failed', 'Nie sprawdzono, spróbuj ponownie'],
  ])('reports %s next to the player', async (status, message) => {
    mockFetch(lookup(status))
    render()

    await userEvent.click(screen.getByRole('button', { name: 'Znajdź na FACEIT' }))

    expect(await screen.findByText(message)).toBeInTheDocument()
  })

  it('explains the missing server key instead of offering the lookup', () => {
    render({ faceitConfigured: false })

    expect(screen.getByText('Wyszukiwanie wymaga klucza FACEIT na serwerze')).toBeInTheDocument()
    expect(screen.queryByRole('button')).not.toBeInTheDocument()
  })

  it('shows a saved account to a player without the button', () => {
    const faceit = { playerId: 'p', nickname: 'saved', elo: 1500, skillLevel: 7 }
    render({ canManage: false, players: [demoPlayer({ faceit })] })

    expect(screen.getByRole('link', { name: /FACEIT: saved/ })).toBeInTheDocument()
    expect(screen.queryByRole('button')).not.toBeInTheDocument()
  })
})
