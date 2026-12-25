import { act, renderHook } from '@testing-library/react'
import type { PointerEvent } from 'react'
import { describe, expect, it, vi } from 'vitest'
import { useRadarPinDrag } from './useRadarPinDrag'

const rect = { left: 0, top: 0, width: 200, height: 100 } as DOMRect
const containerRef = { current: { getBoundingClientRect: () => rect } as HTMLElement }
const pointer = (clientX: number, clientY: number) =>
  ({
    clientX,
    clientY,
    pointerId: 1,
    preventDefault: vi.fn(),
    stopPropagation: vi.fn(),
    currentTarget: { setPointerCapture: vi.fn() },
  }) as unknown as PointerEvent<HTMLElement>

describe('useRadarPinDrag', () => {
  it('reports a tap when the pointer did not move', () => {
    const onTap = vi.fn()
    const onDrop = vi.fn()
    const { result } = renderHook(() => useRadarPinDrag(containerRef, { onTap, onDrop }))

    act(() => result.current.start(pointer(0, 0), { id: 'a', x: 0.1, y: 0.1 }))
    act(() => result.current.end())

    expect(onTap).toHaveBeenCalledWith('a')
    expect(onDrop).not.toHaveBeenCalled()
  })

  it('drops the pin at the clamped position and keeps it until the caller is done', () => {
    let done = () => {}
    const onDrop = vi.fn((_id: string, _x: number, _y: number, finish: () => void) => {
      done = finish
    })
    const { result } = renderHook(() => useRadarPinDrag(containerRef, { onTap: vi.fn(), onDrop }))

    act(() => result.current.start(pointer(0, 0), { id: 'a', x: 0.1, y: 0.1 }))
    act(() => result.current.move(pointer(100, 500)))
    act(() => result.current.end())

    expect(onDrop).toHaveBeenCalledWith('a', 0.5, 1, expect.any(Function))
    expect(result.current.draft).not.toBeNull()
    act(() => done())
    expect(result.current.draft).toBeNull()
  })
})
