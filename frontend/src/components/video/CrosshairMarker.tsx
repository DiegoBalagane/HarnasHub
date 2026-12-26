const arms = 'M1 11h6M15 11h6M11 1v6M11 15v6'

/** A crosshair drawn over the middle of the picture: compression smears the game's own, a few pixels wide. */
export function CrosshairMarker() {
  return (
    <svg
      data-testid="crosshair-marker"
      aria-hidden="true"
      width="22"
      height="22"
      viewBox="0 0 22 22"
      fill="none"
      className="pointer-events-none absolute top-1/2 left-1/2 -translate-x-1/2 -translate-y-1/2"
    >
      <path d={arms} stroke="#000" strokeWidth="4" />
      <path d={arms} stroke="#0f0" strokeWidth="2" />
    </svg>
  )
}
