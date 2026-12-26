import { act, render, screen } from '@testing-library/react'
import { useEffect, useState } from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { Modal } from '../Modal'
import { ToastViewport } from './ToastViewport'
import { toast, useToastStore } from './toastStore'

describe('ToastViewport', () => {
  afterEach(() => {
    useToastStore.setState({ toasts: [] })
    // jsdom has no popovers of its own.
    Reflect.deleteProperty(HTMLElement.prototype, 'showPopover')
  })

  it('survives a toast raised in the same moment its host dialog closes', () => {
    // As in a browser: a detached popover cannot be shown.
    HTMLElement.prototype.showPopover = vi.fn(function (this: HTMLElement) {
      if (!this.isConnected) throw new DOMException('disconnected', 'InvalidStateError')
    })
    const matches = Element.prototype.matches
    vi.spyOn(Element.prototype, 'matches').mockImplementation(function (this: Element, selector: string) {
      return selector === ':popover-open' ? false : matches.call(this, selector)
    })
    const page = { close: () => {} }

    function Page() {
      const [isOpen, setIsOpen] = useState(true)
      const close = () => setIsOpen(false)
      useEffect(() => void (page.close = close))
      return (
        <>
          {isOpen && (
            <Modal title="Okno" onClose={close}>
              treść
            </Modal>
          )}
          <ToastViewport />
        </>
      )
    }
    render(<Page />)

    act(() => {
      toast('Zapisano')
      page.close()
    })

    expect(screen.getByText('Zapisano')).toBeInTheDocument()
    expect(screen.queryByText('treść')).not.toBeInTheDocument()
  })
})
