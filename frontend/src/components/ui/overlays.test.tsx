import { act, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { UI_TIMINGS } from '../../constants'
import { renderWithProviders } from '../../test/renderWithProviders'
import { confirmAction } from '../confirmAction'
import { ConfirmHost } from '../ConfirmHost'
import { AsyncContent } from './AsyncContent'
import { Menu } from './Menu'
import { Sheet } from './Sheet'
import { ToastViewport } from './ToastViewport'
import { toast, useToastStore } from './toastStore'

afterEach(() => {
  vi.useRealTimers()
  useToastStore.setState({ toasts: [] })
})

describe('Menu', () => {
  it('moves with the arrows and returns focus to the trigger on Escape', async () => {
    renderWithProviders(<Menu label="Akcje" items={[{ label: 'Pierwsza' }, { label: 'Druga' }]} />)
    const trigger = screen.getByRole('button', { name: 'Akcje' })

    await userEvent.click(trigger)
    expect(screen.getByRole('menuitem', { name: 'Pierwsza' })).toHaveFocus()
    await userEvent.keyboard('{ArrowDown}')
    expect(screen.getByRole('menuitem', { name: 'Druga' })).toHaveFocus()
    await userEvent.keyboard('{Escape}')

    expect(screen.queryByRole('menu')).not.toBeInTheDocument()
    expect(trigger).toHaveFocus()
  })
})

describe('Sheet', () => {
  it('takes focus, locks page scroll and closes on Escape', async () => {
    const onClose = vi.fn()
    const view = render(
      <Sheet title="Szczegóły" onClose={onClose}>
        treść
      </Sheet>,
    )

    expect(screen.getByRole('dialog', { name: 'Szczegóły' })).toContainElement(
      document.activeElement as HTMLElement,
    )
    expect(document.body.style.overflow).toBe('hidden')
    await userEvent.keyboard('{Escape}')
    expect(onClose).toHaveBeenCalledTimes(1)
    view.unmount()
    expect(document.body.style.overflow).toBe('')
  })
})

describe('confirmAction', () => {
  it.each([
    ['Usuń', true],
    ['Anuluj', false],
  ])('resolves after "%s"', async (button, expected) => {
    render(<ConfirmHost />)
    let answer: Promise<boolean>
    act(() => {
      answer = confirmAction({ title: 'Usunąć?', message: 'Na pewno?' })
    })

    await userEvent.click(screen.getByRole('button', { name: button }))

    await expect(answer!).resolves.toBe(expected)
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument()
  })
})

describe('toasts', () => {
  it('keeps at most three and offers to undo', async () => {
    const undo = vi.fn()
    render(<ToastViewport />)

    act(() => {
      for (const message of ['a', 'b', 'c']) toast(message)
      toast('usunięto', { onUndo: undo })
    })
    expect(useToastStore.getState().toasts.map((item) => item.message)).toEqual(['b', 'c', 'usunięto'])
    // jsdom has no popover support and reports the viewport as hidden.
    await userEvent.click(screen.getByRole('button', { name: 'Cofnij', hidden: true }))

    expect(undo).toHaveBeenCalledTimes(1)
    expect(screen.queryByText('usunięto')).not.toBeInTheDocument()
  })

  it('leaves the undo offer on screen longer than a plain message', () => {
    vi.useFakeTimers()
    toast('zwykły')
    toast('z cofnięciem', { onUndo: () => undefined })

    vi.advanceTimersByTime(UI_TIMINGS.toastMs)
    expect(useToastStore.getState().toasts.map((item) => item.message)).toEqual(['z cofnięciem'])
    vi.advanceTimersByTime(UI_TIMINGS.undoToastMs - UI_TIMINGS.toastMs)
    expect(useToastStore.getState().toasts).toEqual([])
  })
})

describe('AsyncContent', () => {
  it('shows nothing, then a skeleton, then a slow notice', () => {
    vi.useFakeTimers()
    render(<AsyncContent isLoading>{() => <p>dane</p>}</AsyncContent>)

    expect(screen.queryByText('Ładowanie…')).not.toBeInTheDocument()
    act(() => void vi.advanceTimersByTime(UI_TIMINGS.skeletonDelayMs))
    expect(screen.getByText('Ładowanie…')).toBeInTheDocument()
    act(() => void vi.advanceTimersByTime(UI_TIMINGS.slowNoticeMs))
    expect(screen.getByRole('status')).toHaveTextContent('dłużej niż zwykle')
  })

  it('offers a retry after a failure', async () => {
    const retry = vi.fn()
    render(
      <AsyncContent isLoading={false} isError onRetry={retry}>
        {() => <p>dane</p>}
      </AsyncContent>,
    )

    await userEvent.click(screen.getByRole('button', { name: 'Spróbuj ponownie' }))

    expect(retry).toHaveBeenCalledTimes(1)
    expect(screen.queryByText('dane')).not.toBeInTheDocument()
  })
})
