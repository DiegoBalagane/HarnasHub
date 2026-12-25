import { screen } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import type { IndividualForm } from '../../../../services/opponentReportApi'
import { mockFetch, renderWithProviders } from '../../../../test/renderWithProviders'
import { insights, report } from '../../opponentDemo.fixtures'
import { PlayersTab } from './PlayersTab'

const side = { players: [], mapComfort: [] }
const form: IndividualForm = { theirs: side, ours: side }
const unresolved = [{ userId: 'u1', displayName: 'Ann', reason: 'brak konta' }]

describe('PlayersTab', () => {
  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it('leaves out the individual form for an opponent without FACEIT data', async () => {
    mockFetch(insights(), 200)

    renderWithProviders(
      <PlayersTab report={{ ...report(), individualForm: form, unresolvedOurPlayers: unresolved }} />,
    )

    expect(await screen.findByText('Brak graczy z demek')).toBeInTheDocument()
    expect(screen.queryByText('Forma indywidualna')).not.toBeInTheDocument()
  })

  it('shows the individual form once FACEIT has games of the opponent', async () => {
    mockFetch(insights(), 200)

    renderWithProviders(
      <PlayersTab
        report={{
          ...report(),
          theirTeamGames: 5,
          individualForm: form,
          unresolvedOurPlayers: unresolved,
        }}
      />,
    )

    expect(await screen.findByText('Forma indywidualna')).toBeInTheDocument()
  })
})
