import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { ourMatch } from '../opponentDemo.fixtures'
import { HeadToHeadMaps } from './HeadToHeadMaps'

describe('HeadToHeadMaps', () => {
  it('shows the record per map and links every match', () => {
    renderWithProviders(
      <HeadToHeadMaps
        profile={{ maps: [{ mapName: 'Nuke', wins: 1, losses: 0, draws: 0 }], matches: [ourMatch()] }}
      />,
    )

    expect(screen.getByRole('link', { name: /Nuke\s*13:9/ })).toHaveAttribute('href', '/results/match-1')
  })

  it('says when we have never played them', () => {
    renderWithProviders(<HeadToHeadMaps profile={{ maps: [], matches: [] }} />)

    expect(screen.getByText('Jeszcze z nimi nie graliście.')).toBeInTheDocument()
  })
})
