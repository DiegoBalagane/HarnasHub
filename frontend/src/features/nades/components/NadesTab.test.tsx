import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useLocation } from 'react-router-dom'
import { beforeEach, describe, expect, it } from 'vitest'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { nadeFixture } from '../nade.fixtures'
import { NadesTab } from './NadesTab'

const nades = [
  nadeFixture({ id: 'a', title: 'Smoke na CT', side: 'CT', landingX: 0.2, landingY: 0.3 }),
  nadeFixture({ id: 'b', title: 'Flash z mida', type: 'Flash', side: 'T' }),
  nadeFixture({ id: 'c', title: 'Stary molotov', type: 'Molotov' }),
]

function Location() {
  return <output data-testid="location">{useLocation().search}</output>
}

function renderTab(route = '/?tab=nades&map=Mirage') {
  return renderWithProviders(
    <>
      <NadesTab mapName="Mirage" onPickMap={() => {}} />
      <Location />
    </>,
    { route },
  )
}

const location = () => screen.getByTestId('location').textContent

describe('NadesTab', () => {
  beforeEach(() => {
    mockFetch(nades)
    useAuthStore.setState({ userId: 'someone-else', role: 'Player', isCoach: false })
  })

  it('combines filters, keeps them in the address and clears them', async () => {
    const user = userEvent.setup()
    renderTab()
    expect(await screen.findByText('Wyniki: 3')).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Flasha' }))
    await user.click(screen.getByRole('button', { name: 'Dymna' }))
    expect(screen.getByText('Wyniki: 2')).toBeInTheDocument()
    await user.click(screen.getByRole('radio', { name: 'Atakujący (T)' }))
    expect(screen.getByText('Wyniki: 1')).toBeInTheDocument()
    expect(location()).toContain('type=Smoke%2CFlash')
    expect(location()).toContain('side=T')

    await user.type(screen.getByRole('searchbox'), 'xyz')
    expect(screen.getByText('Nic nie pasuje do filtrów.')).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Wyczyść filtry' }))
    expect(screen.getByText('Wyniki: 3')).toBeInTheDocument()
    expect(location()).toBe('?tab=nades&map=Mirage')
  })

  it('restores filters from the address and ignores unknown values', async () => {
    renderTab('/?side=none&type=Molotov,Nope&view=bogus')
    expect(await screen.findByText('Wyniki: 1')).toBeInTheDocument()
    expect(screen.getByText('Stary molotov')).toBeInTheDocument()
    expect(screen.getByRole('radio', { name: 'Bez strony' })).toBeChecked()
  })

  it('offers editing only on the own entry', async () => {
    useAuthStore.setState({ userId: 'author' })
    renderTab()
    expect(await screen.findAllByRole('button', { name: 'Edytuj' })).toHaveLength(3)
  })

  it('lets a player open a teammate’s pin but not move it', async () => {
    const user = userEvent.setup()
    renderTab('/?view=map')
    const pin = await screen.findByRole('button', { name: 'Smoke na CT' })
    expect(screen.queryByRole('button', { name: 'Edytuj' })).not.toBeInTheDocument()

    expect(screen.getByText(/Możesz zmieniać swoje wpisy\./)).toBeInTheDocument()
    await user.click(pin)
    expect(screen.getByRole('button', { name: 'Zamknij' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Usuń pozycję z mapy' })).not.toBeInTheDocument()
  })
})
