import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import type { AnalyzeDemoResult } from '../../../services/resultsApi'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { FaceitMatchLinkField } from './FaceitMatchLinkField'

const analysis = {
  teamA: { steamIds: ['1'] },
  teamB: { steamIds: ['2'] },
} as AnalyzeDemoResult

describe('FaceitMatchLinkField', () => {
  it("sends the room link with the demo's teams and hands the match back", async () => {
    const fetchMock = mockFetch({ matchId: 'm1' })
    const onFound = vi.fn()
    renderWithProviders(<FaceitMatchLinkField analysis={analysis} onFound={onFound} />)

    await userEvent.type(screen.getByLabelText(/Z którego meczu/), 'https://faceit.com/room/x{Enter}')

    await waitFor(() => expect(onFound).toHaveBeenCalled())
    expect(JSON.parse(String(fetchMock.mock.calls[0][1]?.body))).toEqual({
      matchLink: 'https://faceit.com/room/x',
      teamASteamIds: ['1'],
      teamBSteamIds: ['2'],
    })
  })
})
