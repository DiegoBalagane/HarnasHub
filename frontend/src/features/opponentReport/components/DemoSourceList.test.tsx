import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { demo, source } from '../opponentDemo.fixtures'
import { DemoSourceList } from './DemoSourceList'

const render = (props: Partial<Parameters<typeof DemoSourceList>[0]> = {}) =>
  renderWithProviders(
    <DemoSourceList opponentName="Rival" sources={[source()]} demos={[demo()]} canManage {...props} />,
  )

describe('DemoSourceList', () => {
  afterEach(() => vi.unstubAllGlobals())

  it('states whether every demo counts and dates uploads by their upload', () => {
    render({
      sources: [
        source(),
        source({ sourceId: 'demo-2', status: 'Duplicate' }),
        source({ kind: 'Match', sourceId: 'match-1', status: 'TeamUnknown', ourScore: 13, opponentScore: 7 }),
      ],
    })

    expect(screen.getByText('Rozpoznano rywala')).toBeInTheDocument()
    expect(screen.getByText('Duplikat — nie liczy się drugi raz')).toBeInTheDocument()
    expect(screen.getByText(/wgrano 12\.12/)).toBeInTheDocument()
    expect(screen.getByText(/połączenie konta Steam/)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Otwórz mecz' })).toHaveAttribute('href', '/results/match-1')
  })

  it('asks before deleting', async () => {
    const fetchMock = mockFetch(null, 204)
    render()

    await userEvent.click(screen.getByRole('button', { name: 'Usuń' }))
    expect(fetchMock).not.toHaveBeenCalled()
    await userEvent.click(screen.getByRole('button', { name: 'Usuń demkę' }))

    expect(fetchMock).toHaveBeenCalledWith(
      expect.stringContaining('demo-1'),
      expect.objectContaining({ method: 'DELETE' }),
    )
  })

  it('lets a coach pick the team by nicknames, not a player', () => {
    const unresolved = {
      sources: [source({ status: 'TeamUnknown' })],
      demos: [demo({ teamResolved: false, opponentTeam: null })],
    }

    const { unmount } = render(unresolved)
    expect(screen.getByRole('button', { name: /bravo/ })).toBeInTheDocument()
    unmount()

    render({ ...unresolved, canManage: false })
    expect(screen.queryByRole('button', { name: /bravo/ })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Usuń' })).not.toBeInTheDocument()
  })
})
