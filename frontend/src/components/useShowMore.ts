import { useState } from 'react'

/** Shows a long list a page at a time; a change of `resetKey` (the active filters) goes back to the first page. */
export function useShowMore<T>(items: T[] | undefined, pageSize: number, resetKey = '') {
  const [state, setState] = useState({ key: resetKey, limit: pageSize })
  const limit = state.key === resetKey ? state.limit : pageSize

  return {
    visible: items?.slice(0, limit),
    hasMore: (items?.length ?? 0) > limit,
    showMore: () => setState({ key: resetKey, limit: limit + pageSize }),
  }
}
