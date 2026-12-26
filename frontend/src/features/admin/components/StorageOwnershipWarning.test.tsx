import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { StorageOwnershipWarning } from './StorageOwnershipWarning'

describe('StorageOwnershipWarning', () => {
  it('warns about a shared bucket and claims it only after a confirmation', async () => {
    const user = userEvent.setup()
    const fetchMock = mockFetch({ storageOwnership: 'SharedBucket' })
    renderWithProviders(<StorageOwnershipWarning />)

    expect(await screen.findByRole('alert')).toHaveTextContent('inna baza')
    await user.click(screen.getByRole('button', { name: 'Ten magazyn należy tylko do tego środowiska' }))
    expect(fetchMock).toHaveBeenCalledTimes(1)
    await user.click(screen.getByRole('button', { name: 'Przypisz' }))

    await waitFor(() => expect(String(fetchMock.mock.calls[1][0])).toContain('/api/admin/storage/claim'))
  })

  it('stays silent for an owned bucket', async () => {
    const fetchMock = mockFetch({ storageOwnership: 'Owned' })
    renderWithProviders(<StorageOwnershipWarning />)

    await waitFor(() => expect(fetchMock).toHaveBeenCalled())
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })
})
