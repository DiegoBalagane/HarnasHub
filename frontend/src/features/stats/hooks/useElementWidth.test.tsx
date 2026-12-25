import { render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { useElementWidth } from './useElementWidth'

function Probe() {
  const [ref, width] = useElementWidth(600)
  return <div ref={ref}>{width}</div>
}

describe('useElementWidth', () => {
  afterEach(() => vi.restoreAllMocks())

  it('keeps the fallback while the element has no size', () => {
    render(<Probe />)
    expect(screen.getByText('600')).toBeInTheDocument()
  })

  it('reports the measured width', () => {
    vi.spyOn(Element.prototype, 'clientWidth', 'get').mockReturnValue(320)
    render(<Probe />)
    expect(screen.getByText('320')).toBeInTheDocument()
  })
})
