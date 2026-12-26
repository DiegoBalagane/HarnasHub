import { useEffect, useId, useRef, useState } from 'react'
import { useDialog } from '../../components/useDialog'
import { Button } from '../../components/ui/Button'
import { PWA_UPDATE_SETTINGS, STORAGE_KEYS } from '../../constants'
import { loadLatestVersion } from '../../services/appVersion'

const ignoreEscape = () => {}

/** Window over the whole app that only a refresh gets rid of: no close button, no Escape, no click outside. */
export function UpdateRequiredDialog() {
  const dialogRef = useRef<HTMLDialogElement>(null)
  const titleId = useId()
  const textId = useId()
  const [isLoading, setIsLoading] = useState(false)
  // The flag survives only when the last reload brought the old version again.
  const [error, setError] = useState(() =>
    sessionStorage.getItem(STORAGE_KEYS.updateAttempt)
      ? 'Nie udało się wczytać nowej wersji. Spróbuj ponownie za chwilę.'
      : null,
  )
  useDialog(dialogRef, ignoreEscape)

  // The one button keeps the focus; a native dialog would let Tab wander off to the browser's own controls.
  useEffect(() => {
    const focusButton = () => dialogRef.current?.querySelector('button')?.focus()
    function handleKeyDown(event: KeyboardEvent) {
      if (event.key !== 'Tab') return
      event.preventDefault()
      focusButton()
    }

    focusButton()
    document.addEventListener('keydown', handleKeyDown)
    return () => document.removeEventListener('keydown', handleKeyDown)
  }, [])

  async function refresh() {
    if (isLoading) return
    setIsLoading(true)
    setError(null)

    const fail = () => {
      setIsLoading(false)
      setError('Nie udało się pobrać nowej wersji. Sprawdź połączenie i spróbuj ponownie.')
    }
    // Also covers a reload the browser did not carry out.
    const timer = setTimeout(fail, PWA_UPDATE_SETTINGS.refreshTimeoutMs)
    try {
      await loadLatestVersion()
    } catch {
      clearTimeout(timer)
      fail()
    }
  }

  return (
    <dialog
      ref={dialogRef}
      className="overlay"
      role="alertdialog"
      aria-labelledby={titleId}
      aria-describedby={textId}
      // Browsers may close a dialog on a repeated Escape despite the cancelled event: put it straight back.
      onClose={(event) => {
        const dialog = event.currentTarget
        if (!dialog.open && dialog.isConnected) dialog.showModal?.()
      }}
    >
      <div className="flex h-full items-center justify-center overflow-y-auto p-4">
        <div
          data-dialog-panel
          tabIndex={-1}
          className="anim-pop my-auto w-full max-w-sm rounded-xl bg-surface-card p-5 shadow-layer outline-none"
        >
          <h2 id={titleId} className="text-lg font-semibold break-words text-text">
            Dostępna nowa wersja
          </h2>
          <p id={textId} className="mt-2 text-sm break-words text-text-muted">
            Ta karta działa na starszej wersji aplikacji. Odśwież, żeby korzystać z aktualnej.
          </p>
          {error && !isLoading && (
            <p role="alert" className="mt-3 text-sm text-danger-400">
              {error}
            </p>
          )}
          {/* aria-disabled, not disabled: the focus must stay inside the window while it works. */}
          <Button className="mt-5 w-full" onClick={refresh} aria-disabled={isLoading}>
            {isLoading ? 'Odświeżam…' : 'Odśwież'}
          </Button>
        </div>
      </div>
    </dialog>
  )
}
