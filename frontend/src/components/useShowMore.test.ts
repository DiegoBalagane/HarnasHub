import { act, renderHook } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { useShowMore } from './useShowMore'

const items = [1, 2, 3, 4, 5]

describe('useShowMore', () => {
  it('adds a page at a time and starts over when the filters change', () => {
    const { result, rerender } = renderHook(({ key }) => useShowMore(items, 2, key), {
      initialProps: { key: 'all' },
    })

    expect(result.current.visible).toEqual([1, 2])
    act(() => result.current.showMore())
    act(() => result.current.showMore())
    expect(result.current.visible).toEqual(items)
    expect(result.current.hasMore).toBe(false)

    rerender({ key: 'smoke' })
    expect(result.current.visible).toEqual([1, 2])
    expect(result.current.hasMore).toBe(true)
  })
})
