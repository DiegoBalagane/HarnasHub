import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { stubRoutes, writes } from '../../../test/stubRoutes'
import { ReadReceiptBar } from './ReadReceiptBar'

describe('ReadReceiptBar', () => {
  it('names who is missing and confirms my read', async () => {
    const fetchMock = stubRoutes({ 'read-receipts': { isReadByMe: false, read: ['Ann'], unread: ['Bob'] } })
    renderWithProviders(<ReadReceiptBar kind="Tactic" targetId="t1" />)

    expect(await screen.findByText(/Potwierdziło 1 z 2/)).toHaveTextContent('brakuje: Bob')
    await userEvent.click(screen.getByRole('button', { name: 'Przeczytałem' }))

    await waitFor(() => expect(writes(fetchMock)).toHaveLength(1))
  })

  it('says it is read once I confirmed', async () => {
    stubRoutes({ 'read-receipts': { isReadByMe: true, read: ['Ann'], unread: [] } })
    renderWithProviders(<ReadReceiptBar kind="GamePlan" targetId="e1" />)

    expect(await screen.findByText('✓ Przeczytane')).toBeInTheDocument()
    expect(screen.queryByRole('button')).not.toBeInTheDocument()
  })
})
