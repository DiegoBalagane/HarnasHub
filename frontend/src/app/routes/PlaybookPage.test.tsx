import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { STORAGE_KEYS } from '../../constants'
import { useAuthStore } from '../../features/auth/stores/useAuthStore'
import { renderWithProviders } from '../../test/renderWithProviders'
import { PlaybookPage } from './PlaybookPage'

describe('PlaybookPage', () => {
  beforeEach(() => {
    useAuthStore.setState({ role: 'Manager', isCoach: false })
    vi.stubGlobal(
      'fetch',
      // Every list is empty; the statistics endpoint answers with an object, not a list.
      vi.fn(async (input: string | URL | Request) => {
        const body = String(input).endsWith('/analytics') ? { matchesAnalyzed: 0 } : []
        return new Response(JSON.stringify(body), { status: 200 })
      }),
    )
  })
  afterEach(() => {
    useAuthStore.setState({ role: null, isCoach: false })
    localStorage.clear()
  })

  const selected = (name: string) =>
    expect(screen.getByRole('tab', { name })).toHaveAttribute('aria-selected', 'true')

  it('keeps one map choice across tabs', async () => {
    renderWithProviders(<PlaybookPage />, { route: '/playbook?tab=stats' })

    await userEvent.click(screen.getByRole('button', { name: 'Inferno' }))
    expect(screen.getByRole('button', { name: 'Mapa: Inferno' })).toBeInTheDocument()

    await userEvent.click(screen.getByRole('tab', { name: 'Taktyki' }))
    expect(screen.getByRole('button', { name: 'Mapa: Inferno' })).toBeInTheDocument()
  })

  it('starts at the map seen last, unless the address says otherwise', async () => {
    localStorage.setItem(STORAGE_KEYS.playbookMap, 'Nuke')
    const bare = renderWithProviders(<PlaybookPage />, { route: '/playbook' })
    expect(await screen.findByRole('button', { name: 'Mapa: Nuke' })).toBeInTheDocument()
    bare.unmount()

    renderWithProviders(<PlaybookPage />, { route: '/playbook?tab=pool' })

    expect(screen.getByRole('button', { name: 'Mapa: wszystkie' })).toBeInTheDocument()
    selected('Mapa')
    expect(screen.getByText('Wybierz mapę, aby zobaczyć swoje zadania.')).toBeInTheDocument()
  })

  it('forgets the map when all maps are chosen', async () => {
    renderWithProviders(<PlaybookPage />, { route: '/playbook?tab=tactics&map=Nuke' })

    await userEvent.click(screen.getByRole('button', { name: 'Mapa: Nuke' }))
    await userEvent.click(await screen.findByRole('button', { name: 'Wszystkie mapy', hidden: true }))

    expect(localStorage.getItem(STORAGE_KEYS.playbookMap)).toBeNull()
  })

  it('stays in the grenade map view after a map is picked there', async () => {
    renderWithProviders(<PlaybookPage />, { route: '/playbook?tab=nades&view=map' })

    await userEvent.click(screen.getByRole('button', { name: 'Inferno' }))

    expect(screen.getByRole('radio', { name: 'Mapa' })).toBeChecked()
  })

  it('offers the add button of the current tab in the header', async () => {
    renderWithProviders(<PlaybookPage />, { route: '/playbook?tab=materials' })

    expect(screen.getByRole('button', { name: '+ Dodaj materiał' })).toBeInTheDocument()
    await userEvent.click(screen.getByRole('tab', { name: 'Taktyki' }))
    await userEvent.click(screen.getByRole('radio', { name: 'Tablice' }))
    expect(screen.getByRole('button', { name: '+ Nowa tablica' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: '+ Dodaj materiał' })).not.toBeInTheDocument()
    selected('Taktyki')
  })

  it('offers the demo generator to the staff only', () => {
    const first = renderWithProviders(<PlaybookPage />, { route: '/playbook?tab=best' })
    selected('Z demek pro')
    expect(screen.getAllByRole('tab')).toHaveLength(6)
    first.unmount()

    useAuthStore.setState({ role: 'Player' })
    renderWithProviders(<PlaybookPage />, { route: '/playbook?tab=best' })

    expect(screen.queryByRole('tab', { name: 'Z demek pro' })).not.toBeInTheDocument()
    expect(screen.getAllByRole('tab')).toHaveLength(5)
    selected('Mapa')
  })

  it('opens the retired positions address on the map tab', () => {
    renderWithProviders(<PlaybookPage />, { route: '/playbook?tab=positions&map=Mirage' })

    selected('Mapa')
    expect(screen.getByRole('heading', { name: 'Pozycje drużyny' })).toBeInTheDocument()
  })

  it('opens the new-board editor from the address', async () => {
    renderWithProviders(<PlaybookPage />, { route: '/playbook?board=new&map=Mirage' })

    const dialog = await screen.findByRole('dialog', { hidden: true })
    expect(within(dialog).getByText('Nowa tablica')).toBeInTheDocument()
    selected('Taktyki')
  })
})
