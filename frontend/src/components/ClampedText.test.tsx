import { act, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { ClampedText } from './ClampedText'

/** jsdom has no layout: fake the two heights and report a size as soon as the text is observed. */
function stubLayout(scrollHeight: number, clientHeight: number) {
  vi.spyOn(HTMLElement.prototype, 'scrollHeight', 'get').mockReturnValue(scrollHeight)
  vi.spyOn(HTMLElement.prototype, 'clientHeight', 'get').mockReturnValue(clientHeight)
  vi.stubGlobal(
    'ResizeObserver',
    class {
      private readonly callback: () => void
      constructor(callback: () => void) {
        this.callback = callback
      }
      observe() {
        act(() => this.callback())
      }
      disconnect() {}
    },
  )
}

describe('ClampedText', () => {
  afterEach(() => {
    vi.restoreAllMocks()
    vi.unstubAllGlobals()
  })

  it('offers no switch when the whole text fits', () => {
    stubLayout(40, 40)
    render(<ClampedText text="Short note" />)
    expect(screen.queryByRole('button')).not.toBeInTheDocument()
  })

  it('unfolds and folds a text that is cut', async () => {
    stubLayout(200, 40)
    render(<ClampedText text="Long note" />)

    await userEvent.click(screen.getByRole('button', { name: 'Więcej' }))
    expect(screen.getByText('Long note')).not.toHaveClass('line-clamp-2')

    await userEvent.click(screen.getByRole('button', { name: 'Mniej' }))
    expect(screen.getByText('Long note')).toHaveClass('line-clamp-2')
  })
})
