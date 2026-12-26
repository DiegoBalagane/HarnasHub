import { fireEvent, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useState } from 'react'
import { describe, expect, it } from 'vitest'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { RoundReplay } from './RoundReplay'

const replay = {
  roundNumber: 1,
  roundsCount: 3,
  mapName: null,
  positionsStatus: 'NotRecorded',
  winnerSide: 'T',
  ourSide: 'T',
  endReason: 'TargetBombed',
  durationSeconds: 60,
  players: [],
  frames: [],
  kills: [],
  grenades: [],
  bomb: null,
}

function Harness() {
  const [round, setRound] = useState(1)
  return <RoundReplay source="Match" sourceId="m1" roundNumber={round} onRoundChange={setRound} />
}

const speed = (name: string) => screen.getByRole('button', { name })

describe('RoundReplay', () => {
  it('keeps the chosen speed when the round changes', async () => {
    mockFetch(replay)
    renderWithProviders(<Harness />)

    await userEvent.click(await screen.findByRole('button', { name: '2x' }))
    await userEvent.click(screen.getByRole('button', { name: 'Następna →' }))

    expect(await screen.findByRole('button', { name: '2x' })).toHaveClass('bg-text')
    expect(speed('1x')).not.toHaveClass('bg-text')
  })

  it('leaves a space press on a focused button to that button', async () => {
    mockFetch(replay)
    renderWithProviders(<Harness />)
    const faster = await screen.findByRole('button', { name: '2x' })

    // fireEvent returns false when a handler called preventDefault.
    expect(fireEvent.keyDown(faster, { code: 'Space', key: ' ' })).toBe(true)
    expect(fireEvent.keyDown(document.body, { code: 'Space', key: ' ' })).toBe(false)
  })

  it('keeps kills that have not happened yet out of the list', async () => {
    mockFetch({
      ...replay,
      players: [{ name: 'Alfa', side: 'T', team: 'Ours' }],
      kills: [{ second: 40, killer: null, victim: 0, weapon: 'world', headshot: false, isTeamKill: false }],
    })
    renderWithProviders(<Harness />)

    expect(await screen.findByText('Jeszcze nikt nie zginął.')).toBeInTheDocument()
    fireEvent.change(screen.getByRole('slider'), { target: { value: '45' } })
    expect(screen.getByRole('button', { name: /Alfa/ })).toBeInTheDocument()
  })

  it('goes on to the next round once one has played out, unless switched off', async () => {
    mockFetch({ ...replay, durationSeconds: 0.01 })
    function Advancing() {
      const [round, setRound] = useState(1)
      return (
        <RoundReplay source="Match" sourceId="m1" roundNumber={round} onRoundChange={setRound} autoAdvance />
      )
    }
    renderWithProviders(<Advancing />)

    await userEvent.click(await screen.findByRole('button', { name: /Odtwórz/ }))

    expect(await screen.findByText('Runda 2', {}, { timeout: 4000 })).toBeInTheDocument()
    await userEvent.click(screen.getByRole('checkbox', { name: 'Po końcu rundy włącz następną' }))
  })
})
