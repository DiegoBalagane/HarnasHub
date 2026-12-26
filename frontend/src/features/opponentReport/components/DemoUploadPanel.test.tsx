import { fireEvent, screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { DemoUploadPanel } from './DemoUploadPanel'

const upload = vi.hoisted(() => vi.fn())

vi.mock('../hooks/useOpponentDemos', () => ({
  useUploadOpponentDemos: () => ({ items: [], busy: false, upload, complete: vi.fn(), fail: vi.fn() }),
  useFaceitDemoDownload: () => ({ start: vi.fn() }),
}))

describe('DemoUploadPanel', () => {
  it('uploads a .DEM file and names what it skipped', () => {
    renderWithProviders(<DemoUploadPanel opponentName="Rywal" autoDownloadAvailable={false} />)
    const demo = new File(['x'], 'mecz.DEM')

    fireEvent.drop(screen.getByText(/upuścić tu kilka plików/), {
      dataTransfer: { files: [demo, new File(['x'], 'notatki.txt')] },
    })

    expect(upload).toHaveBeenCalledWith([demo])
    expect(screen.getByRole('alert')).toHaveTextContent('Pominięto notatki.txt: to nie jest plik .dem')
  })
})
