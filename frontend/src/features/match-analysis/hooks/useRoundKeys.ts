import { useEffect } from 'react'

interface RoundKeys {
  /** Off while there is nothing to move through or a dialog is in front. */
  enabled: boolean
  round: number | null
  roundsCount: number
  onSelect: (round: number | null) => void
  onReplay: (round: number) => void
}

function isBusyTarget(target: EventTarget | null): boolean {
  return (
    target instanceof HTMLElement &&
    !!target.closest('input, select, textarea, [contenteditable="true"], dialog, [role="tablist"]')
  )
}

/** Keyboard on the match page: ← → change the round, space replays it, Escape closes it. */
export function useRoundKeys({ enabled, round, roundsCount, onSelect, onReplay }: RoundKeys) {
  useEffect(() => {
    if (!enabled) return

    function handleKeyDown(event: KeyboardEvent) {
      if (event.defaultPrevented || event.ctrlKey || event.metaKey || event.altKey) return
      if (isBusyTarget(event.target)) return

      if (event.key === 'ArrowRight' || event.key === 'ArrowLeft') {
        const step = event.key === 'ArrowRight' ? 1 : -1
        const next = round === null ? 1 : Math.min(roundsCount, Math.max(1, round + step))
        event.preventDefault()
        onSelect(next)
      } else if (event.code === 'Space' && round !== null) {
        // A focused button keeps its own space press.
        if (event.target instanceof HTMLElement && event.target.closest('button, a')) return
        event.preventDefault()
        onReplay(round)
      } else if (event.key === 'Escape' && round !== null) {
        onSelect(null)
      }
    }

    document.addEventListener('keydown', handleKeyDown)
    return () => document.removeEventListener('keydown', handleKeyDown)
  }, [enabled, round, roundsCount, onSelect, onReplay])
}
