import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AddMaterialForm } from '../features/materials/components/AddMaterialForm'
import { hasUnsavedWork } from '../services/unsavedWork'

import { mockFetch, renderWithProviders } from '../test/renderWithProviders'

describe('unsaved work of a form', () => {
  afterEach(() => vi.unstubAllGlobals())

  it('starts with the first change and ends when the form is saved', async () => {
    mockFetch({}, 200)
    renderWithProviders(<AddMaterialForm />)
    const user = userEvent.setup()
    expect(hasUnsavedWork()).toBe(false)

    await user.type(screen.getByLabelText('Tytuł'), 'Smoke B')
    await user.type(screen.getByLabelText('Link'), 'https://example.com/a')
    expect(hasUnsavedWork()).toBe(true)

    await user.click(screen.getByRole('button', { name: /Dodaj/ }))
    await waitFor(() => expect(hasUnsavedWork()).toBe(false))
  })

  it('ends when the form is closed without saving', async () => {
    mockFetch({}, 200)
    const view = renderWithProviders(<AddMaterialForm />)

    await userEvent.setup().type(screen.getByLabelText('Tytuł'), 'Retake')
    view.unmount()

    expect(hasUnsavedWork()).toBe(false)
  })
})
