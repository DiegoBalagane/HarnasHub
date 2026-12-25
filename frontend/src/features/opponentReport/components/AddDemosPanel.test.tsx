import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { AddDemosPanel } from './AddDemosPanel'

const demos = { storageConfigured: true, autoDownloadAvailable: false, demos: [] }

describe('AddDemosPanel', () => {
  it('is one collapsed panel with maps and count under "Więcej opcji"', () => {
    renderWithProviders(
      <AddDemosPanel opponentName="Rival" demos={{ ...demos, autoDownloadAvailable: true }} />,
    )

    expect(screen.getByText('Dodaj demki').closest('details')).not.toHaveAttribute('open')
    expect(screen.getByText('Więcej opcji').closest('details')).not.toHaveAttribute('open')
  })

  it('starts open when asked to', () => {
    renderWithProviders(<AddDemosPanel opponentName="Rival" demos={demos} defaultOpen />)

    expect(screen.getByText('Dodaj demki').closest('details')).toHaveAttribute('open')
  })

  it('only explains a missing file storage', () => {
    renderWithProviders(<AddDemosPanel opponentName="Rival" demos={{ ...demos, storageConfigured: false }} />)

    expect(screen.getByText(/Magazyn plików nie jest skonfigurowany/)).toBeInTheDocument()
    expect(screen.queryByText('Dodaj demki')).not.toBeInTheDocument()
  })
})
