import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { EventVetoEditor } from './EventVetoEditor'

describe('EventVetoEditor', () => {
  it('fills the list from a template and swaps maps when a taken one is chosen', async () => {
    renderWithProviders(<EventVetoEditor eventId="e1" initialSteps={[]} onDone={vi.fn()} />)

    await userEvent.click(screen.getByRole('button', { name: 'BO3' }))
    const maps = () =>
      screen
        .getAllByRole<HTMLSelectElement>('combobox')
        .filter((select) => [...select.options].some((option) => option.value === 'Mirage'))
    const [first, second] = maps().map((select) => select.value)
    await userEvent.selectOptions(maps()[0], second)

    expect(
      maps()
        .map((select) => select.value)
        .slice(0, 2),
    ).toEqual([second, first])
    expect(screen.queryByRole('button', { name: 'BO1' })).not.toBeInTheDocument()
  })
})
