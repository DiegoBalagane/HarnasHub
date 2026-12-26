import { screen, waitFor } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { TimelineWarning } from './TimelineWarning'

const message = 'Mecz zapisany, ale bez rund z demki.'

describe('TimelineWarning', () => {
  afterEach(() => vi.unstubAllGlobals())

  it('shows the warning while the match has no timeline', async () => {
    mockFetch({ detail: 'Brak osi czasu.' }, 404)

    renderWithProviders(<TimelineWarning matchResultId="m1" message={message} />)

    expect(await screen.findByRole('alert')).toHaveTextContent(message)
  })

  it('drops the warning once a demo attached afterwards gave the match a timeline', async () => {
    const fetchMock = mockFetch({ rounds: [] })

    renderWithProviders(<TimelineWarning matchResultId="m1" message={message} />)

    await waitFor(() => expect(fetchMock).toHaveBeenCalled())
    await waitFor(() => expect(screen.queryByRole('alert')).not.toBeInTheDocument())
  })
})
