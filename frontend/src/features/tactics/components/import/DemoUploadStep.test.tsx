import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { renderWithProviders } from '../../../../test/renderWithProviders'
import { DemoUploadStep } from './DemoUploadStep'

vi.mock('../../hooks/useDemoTacticImport', () => ({
  useExtractDemoNades: () => ({ start, error: 'Serwer nie odpowiada.', isBusy: false, isStarting: false }),
}))
const start = vi.hoisted(() => vi.fn())

describe('DemoUploadStep', () => {
  it('offers to try the same file again after a failure', async () => {
    renderWithProviders(<DemoUploadStep onExtracted={vi.fn()} />)
    const file = new File(['x'], 'mecz.dem')

    await userEvent.upload(screen.getByLabelText('Plik demki'), file)
    await userEvent.click(screen.getByRole('button', { name: 'Spróbuj ponownie' }))

    expect(start).toHaveBeenCalledWith(file)
  })
})
