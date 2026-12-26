import type { KeyboardEvent } from 'react'

interface VideoKeyActions {
  toggle: () => void
  jump: (seconds: number) => void
  step: (frames: number) => void
  toggleLoop: () => void
  toggleFullscreen: () => void
}

/** Keyboard control of the player, active only while focus is inside it. */
export function handleVideoKey(event: KeyboardEvent<HTMLElement>, actions: VideoKeyActions) {
  if (event.ctrlKey || event.metaKey || event.altKey) return
  const target = event.target as HTMLElement
  const key = event.key.toLowerCase()
  // The slider keeps its own arrows; a focused button keeps its own Space.
  if (target.tagName === 'INPUT' && key.startsWith('arrow')) return
  if (target.tagName === 'BUTTON' && key === ' ') return

  const action = {
    ' ': actions.toggle,
    k: actions.toggle,
    arrowleft: () => actions.jump(-1),
    arrowright: () => actions.jump(1),
    ',': () => actions.step(-1),
    '.': () => actions.step(1),
    l: actions.toggleLoop,
    f: actions.toggleFullscreen,
  }[key]

  if (!action) return
  event.preventDefault()
  action()
}
