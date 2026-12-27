import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import type { ProDemoJob } from '../../../services/proDemosApi'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { UploadList } from './UploadList'

const job = (patch: Partial<ProDemoJob>): ProDemoJob =>
  ({ jobId: 'j1', fileName: 'mecz.dem', status: 'Succeeded', progress: 100, ...patch }) as ProDemoJob

describe('UploadList', () => {
  it('keeps a demo added with a warning on the list, with the warning', () => {
    renderWithProviders(<UploadList jobs={[job({ warning: 'Demka wygląda na uciętą.' })]} />)

    expect(screen.getByText('mecz.dem · dodana z ostrzeżeniem')).toBeInTheDocument()
    expect(screen.getByText('Demka wygląda na uciętą.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Usuń z listy: mecz.dem' })).toBeInTheDocument()
  })
})
