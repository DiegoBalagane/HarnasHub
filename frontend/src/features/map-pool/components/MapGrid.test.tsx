import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { MapGrid } from './MapGrid'

describe('MapGrid', () => {
  it('marks the chosen map and reports a new choice', async () => {
    const onSelect = vi.fn()
    render(<MapGrid value="Mirage" onSelect={onSelect} allowAll />)

    expect(screen.getByRole('button', { name: 'Mirage' })).toHaveAttribute('aria-pressed', 'true')
    await userEvent.click(screen.getByRole('button', { name: 'Inferno' }))
    await userEvent.click(screen.getByRole('button', { name: 'Wszystkie mapy' }))

    expect(onSelect.mock.calls).toEqual([['Inferno'], [undefined]])
  })
})
