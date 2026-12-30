import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { StatLegend } from './StatLegend'

describe('StatLegend', () => {
  it('shows the explanations only after it is opened', async () => {
    render(<StatLegend items={[{ label: 'ADR', title: 'Średnie obrażenia na rundę' }]} />)

    expect(screen.queryByText('Średnie obrażenia na rundę')).not.toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Co znaczą kolumny?' }))
    expect(screen.getByText('Średnie obrażenia na rundę')).toBeInTheDocument()
  })
})
