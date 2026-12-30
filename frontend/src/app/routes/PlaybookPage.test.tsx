import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { useAuthStore } from '../../features/auth/stores/useAuthStore'
import { renderWithProviders } from '../../test/renderWithProviders'
import { PlaybookPage } from './PlaybookPage'

describe('PlaybookPage', () => {
  beforeEach(() => {
    useAuthStore.setState({ role: 'Manager', isCoach: false })
    vi.stubGlobal(
      'fetch',
      vi.fn(async () => new Response('[]', { status: 200 })),
    )
  })
  afterEach(() => useAuthStore.setState({ role: null, isCoach: false }))

  it('asks for a map on the positions tab and keeps one choice across tabs', async () => {
    renderWithProviders(<PlaybookPage />, { route: '/playbook' })

    await userEvent.click(screen.getByRole('button', { name: 'Inferno' }))
    expect(screen.getByRole('button', { name: 'Mapa: Inferno' })).toBeInTheDocument()

    await userEvent.click(screen.getByRole('tab', { name: 'Taktyki' }))
    expect(screen.getByRole('button', { name: 'Mapa: Inferno' })).toBeInTheDocument()
  })

  it('stays in the grenade map view after a map is picked there', async () => {
    renderWithProviders(<PlaybookPage />, { route: '/playbook?tab=nades&view=map' })

    await userEvent.click(screen.getByRole('button', { name: 'Inferno' }))

    expect(screen.getByRole('radio', { name: 'Mapa' })).toBeChecked()
  })

  it('offers the add button of the current tab in the header', async () => {
    renderWithProviders(<PlaybookPage />, { route: '/playbook?tab=materials' })

    expect(screen.getByRole('button', { name: '+ Dodaj materiał' })).toBeInTheDocument()
    await userEvent.click(screen.getByRole('tab', { name: 'Tablice taktyczne' }))
    expect(screen.getByRole('button', { name: '+ Nowa tablica' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: '+ Dodaj materiał' })).not.toBeInTheDocument()
  })

  it('offers the demo generator to the staff only', () => {
    const first = renderWithProviders(<PlaybookPage />, { route: '/playbook?tab=best' })
    expect(screen.getByRole('tab', { name: 'Z demek' })).toHaveAttribute('aria-selected', 'true')
    first.unmount()

    useAuthStore.setState({ role: 'Player' })
    renderWithProviders(<PlaybookPage />, { route: '/playbook?tab=best' })

    expect(screen.queryByRole('tab', { name: 'Z demek' })).not.toBeInTheDocument()
    expect(screen.getByRole('tab', { name: 'Pozycje' })).toHaveAttribute('aria-selected', 'true')
    expect(screen.getByText('Wybierz mapę, aby zobaczyć pozycje.')).toBeInTheDocument()
  })

  it('opens the new-board editor from the address', async () => {
    renderWithProviders(<PlaybookPage />, { route: '/playbook?tab=boards&board=new&map=Mirage' })

    const dialog = await screen.findByRole('dialog', { hidden: true })
    expect(within(dialog).getByText('Nowa tablica')).toBeInTheDocument()
  })
})
