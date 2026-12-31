import { screen } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { proDemosApi } from '../../../services/proDemosApi'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { ProCoverage } from './ProCoverage'

describe('ProCoverage', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
  })

  it('says for every map what to upload', async () => {
    vi.spyOn(proDemosApi, 'getCoverage').mockResolvedValue({
      goal: 15,
      pendingDemos: 4,
      maps: [
        { map: 'Mirage', demos: 7, series: 2, status: 'Few', demosNeeded: 3, seriesNeeded: 1 },
        { map: 'Nuke', demos: 15, series: 6, status: 'Good', demosNeeded: 0, seriesNeeded: 0 },
      ],
    })
    renderWithProviders(<ProCoverage />)

    expect(await screen.findByText(/Wgraj jeszcze 3, żeby porównywać z tą mapą\./)).toHaveTextContent(
      'Liczba różnych serii w tych demkach: 2.',
    )
    expect(screen.getByText('Porównujemy z tą mapą.')).toBeInTheDocument()
    expect(screen.getByRole('status')).toHaveTextContent('Przeliczam 4 z 22 demki.')
  })
})
