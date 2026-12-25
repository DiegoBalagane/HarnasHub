import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { RoundStrip } from './RoundStrip'

describe('RoundStrip', () => {
  it('writes the side letter where a run of one side starts and explains the bar height', () => {
    render(
      <RoundStrip
        size="lg"
        halfLength={2}
        rounds={[
          { number: 1, side: 'T', won: true },
          { number: 2, side: 'T', won: false },
          { number: 3, side: 'CT', won: true },
          { number: 4, side: 'CT', won: true },
        ]}
      />,
    )

    expect(screen.getAllByText('T')).toHaveLength(1)
    expect(screen.getAllByText('CT')).toHaveLength(1)
    expect(screen.getByText(/Wysoki słupek — wygrana/)).toBeInTheDocument()
  })
})
