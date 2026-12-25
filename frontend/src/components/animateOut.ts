/** Plays an exit animation and then calls `done`; calls it at once where animating is off or unavailable. */
export function animateOut(element: HTMLElement | null, to: Keyframe, duration: number, done: () => void) {
  const reduced = window.matchMedia?.('(prefers-reduced-motion: reduce)').matches
  if (!element || reduced || typeof element.animate !== 'function') {
    done()
    return
  }
  const animation = element.animate([to], { duration, easing: 'ease-in', fill: 'forwards' })
  let finished = false
  const finish = () => {
    if (finished) return
    finished = true
    clearTimeout(fallback)
    done()
    // Cancelled a frame later, after the closed element is gone, so it does not flash back.
    requestAnimationFrame(() => animation.cancel())
  }
  // A throttled or hidden page may never advance the animation; closing must not depend on it.
  const fallback = setTimeout(finish, duration + 100)
  animation.finished.then(finish, finish)
}
