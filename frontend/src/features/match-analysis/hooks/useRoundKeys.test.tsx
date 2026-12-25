import { fireEvent, render } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { useRoundKeys } from './useRoundKeys'

function Probe(props: Parameters<typeof useRoundKeys>[0]) {
  useRoundKeys(props)
  return <input aria-label="pole" />
}

describe('useRoundKeys', () => {
  const base = { enabled: true, round: 2, roundsCount: 3 }

  it('moves between rounds and stops at the ends', () => {
    const onSelect = vi.fn()
    render(<Probe {...base} round={3} onSelect={onSelect} onReplay={vi.fn()} />)

    fireEvent.keyDown(document.body, { key: 'ArrowRight' })
    fireEvent.keyDown(document.body, { key: 'ArrowLeft' })
    fireEvent.keyDown(document.body, { key: 'Escape' })

    expect(onSelect.mock.calls).toEqual([[3], [2], [null]])
  })

  it('replays on space and stays quiet inside a text field', () => {
    const onSelect = vi.fn()
    const onReplay = vi.fn()
    const { getByLabelText } = render(<Probe {...base} onSelect={onSelect} onReplay={onReplay} />)

    fireEvent.keyDown(getByLabelText('pole'), { key: 'ArrowRight' })
    fireEvent.keyDown(document.body, { key: ' ', code: 'Space' })

    expect(onSelect).not.toHaveBeenCalled()
    expect(onReplay).toHaveBeenCalledWith(2)
  })
})
