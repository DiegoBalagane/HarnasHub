import { fireEvent, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { nadesApi } from '../../../services/nadesApi'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { nadeFixture } from '../nade.fixtures'
import { AddNadeForm } from './AddNadeForm'

/** The radar picture, given a 100×100 box: jsdom lays nothing out. */
function radar() {
  const image = screen.getByRole('img', { name: 'Radar mapy Mirage' })
  vi.spyOn(image, 'getBoundingClientRect').mockReturnValue(new DOMRect(0, 0, 100, 100))
  return image
}

async function renderForm() {
  const user = userEvent.setup()
  const add = vi.spyOn(nadesApi, 'addNade').mockResolvedValue(nadeFixture())
  renderWithProviders(<AddNadeForm defaultMapName="Mirage" />)
  await user.click(screen.getByRole('radio', { name: /\(T\)/ }))
  return { user, add }
}

describe('adding a grenade with a position', () => {
  it('sends the throw and landing spots, leaving the name to the server', async () => {
    const { user, add } = await renderForm()

    fireEvent.click(radar(), { clientX: 90, clientY: 30 })
    fireEvent.click(radar(), { clientX: 50, clientY: 40 })
    await user.click(screen.getByRole('button', { name: 'Dodaj granat' }))

    await waitFor(() => expect(add).toHaveBeenCalled())
    expect(add.mock.calls[0][0]).toMatchObject({ throwX: 0.9, throwY: 0.3, landingX: 0.5, landingY: 0.4 })
    expect(add.mock.calls[0][0].title).toBeUndefined()
  })

  it('asks for the landing spot when only the throw spot is marked', async () => {
    const { user, add } = await renderForm()

    fireEvent.click(radar(), { clientX: 90, clientY: 30 })
    await user.click(screen.getByRole('button', { name: 'Dodaj granat' }))

    expect(screen.getByRole('alert')).toHaveTextContent('Zaznacz oba punkty')
    expect(add).not.toHaveBeenCalled()
  })

  it('clears the marked spots', async () => {
    const { user, add } = await renderForm()

    fireEvent.click(radar(), { clientX: 90, clientY: 30 })
    await user.click(screen.getByRole('button', { name: 'Wyczyść punkty' }))
    await user.click(screen.getByRole('button', { name: 'Dodaj granat' }))

    await waitFor(() => expect(add).toHaveBeenCalled())
    expect(add.mock.calls[0][0]).not.toHaveProperty('throwX')
  })
})
