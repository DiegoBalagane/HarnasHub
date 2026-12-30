import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { Tabs } from './Tabs'

const tabs = [
  { id: 'a', label: 'Pierwsza' },
  { id: 'b', label: 'Druga' },
] as const

describe('Tabs', () => {
  it('marks only the active tab as selected', () => {
    render(<Tabs tabs={tabs} value="b" onChange={vi.fn()} />)
    expect(screen.getByRole('tab', { name: 'Druga' })).toHaveAttribute('aria-selected', 'true')
    expect(screen.getByRole('tab', { name: 'Pierwsza' })).toHaveAttribute('aria-selected', 'false')
  })

  it('reports the clicked tab id', async () => {
    const onChange = vi.fn()
    render(<Tabs tabs={tabs} value="a" onChange={onChange} />)
    await userEvent.click(screen.getByRole('tab', { name: 'Druga' }))
    expect(onChange).toHaveBeenCalledWith('b')
  })

  it('scrolls the bar to an active tab that does not fit', () => {
    const offsetLeft = vi.spyOn(HTMLElement.prototype, 'offsetLeft', 'get').mockImplementation(function (
      this: HTMLElement,
    ) {
      return this.textContent === 'Druga' ? 300 : 0
    })
    const { rerender } = render(<Tabs tabs={tabs} value="a" onChange={vi.fn()} />)
    rerender(<Tabs tabs={tabs} value="b" onChange={vi.fn()} />)
    expect(screen.getByRole('tablist').scrollLeft).toBe(300)
    offsetLeft.mockRestore()
  })
})
