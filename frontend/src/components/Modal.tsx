import { useCallback, useId, useRef, useState } from 'react'
import { ConfirmDialog } from './ConfirmDialog'
import { ModalGuardContext, type ModalGuardState } from './ModalGuardContext'
import { IconButton } from './ui/IconButton'
import { useDialog } from './useDialog'
import { isAtLeast, useExitClose } from './useExitClose'

interface ModalProps {
  title: string
  onClose: () => void
  children: React.ReactNode
  /** Wider content (e.g. a drawing canvas) needs more than the default form-sized max width. */
  wide?: boolean
  /** Near full-screen width for content that benefits from every pixel, such as the 2D round replay. */
  extraWide?: boolean
}

/** Popup for a form/content block (a bottom sheet on phones) — click outside, Escape or ✕ close it, unless a form inside
 * reports (via `useModalGuard`) that it is busy or dirty: then closing first asks for confirmation. */
export function Modal({ title, onClose, children, wide, extraWide }: ModalProps) {
  const [guards, setGuards] = useState<Record<string, ModalGuardState>>({})
  const [isConfirming, setIsConfirming] = useState(false)
  const dialogRef = useRef<HTMLDialogElement>(null)
  const panelRef = useRef<HTMLDivElement>(null)
  const titleId = useId()
  const leave = useExitClose(panelRef, onClose, () =>
    isAtLeast(640) ? { opacity: 0 } : { transform: 'translateY(100%)' },
  )
  const reporters = Object.values(guards)
  const isBusy = reporters.some((state) => state.isBusy)
  const needsConfirm = isBusy || reporters.some((state) => state.isDirty)
  const report = useCallback((key: string, state: ModalGuardState | null) => {
    setGuards((current) => {
      const { [key]: _removed, ...rest } = current
      return state ? { ...rest, [key]: state } : rest
    })
  }, [])

  function requestClose() {
    if (needsConfirm) setIsConfirming(true)
    else leave()
  }

  useDialog(dialogRef, requestClose)

  function confirmClose() {
    if (!isBusy) reporters.forEach((state) => state.onDiscard?.())
    setIsConfirming(false)
    onClose()
  }

  return (
    <ModalGuardContext.Provider value={report}>
      <dialog ref={dialogRef} className="overlay" aria-labelledby={titleId}>
        <div
          role="presentation"
          className="flex h-full flex-col items-stretch justify-end overflow-y-auto sm:block sm:p-4"
          onClick={requestClose}
        >
          <div className="sm:flex sm:min-h-full sm:items-center sm:justify-center">
            <div
              ref={panelRef}
              data-dialog-panel
              tabIndex={-1}
              onClick={(event) => event.stopPropagation()}
              className={`anim-modal flex max-h-[90dvh] w-full flex-col rounded-t-2xl bg-surface-card shadow-layer outline-none sm:max-h-none sm:rounded-xl ${
                extraWide ? 'sm:max-w-7xl' : wide ? 'sm:max-w-4xl' : 'sm:max-w-xl'
              }`}
            >
              <div className="flex shrink-0 items-center justify-between gap-2 py-2 pr-2 pl-4 sm:pl-5">
                <h2 id={titleId} className="min-w-0 text-lg font-semibold break-words text-text">
                  {title}
                </h2>
                <IconButton icon="close" label="Zamknij" onClick={requestClose} />
              </div>

              <div className="min-h-0 overflow-y-auto overscroll-contain px-4 pb-[calc(1rem+env(safe-area-inset-bottom))] sm:overflow-visible sm:px-5 sm:pb-5">
                {children}
              </div>
            </div>
          </div>
        </div>
      </dialog>

      {isConfirming && (
        <ConfirmDialog
          title="Porzucić wpisane dane?"
          message={
            isBusy
              ? 'Trwa wgrywanie lub analiza. Zamknięcie okna nie przerwie zadania — jego wynik wróci do formularza po ponownym otwarciu.'
              : 'Formularz zawiera niezapisane dane. Zamknięcie okna je utraci.'
          }
          confirmLabel={isBusy ? 'Zamknij okno' : 'Porzuć'}
          cancelLabel="Wróć do formularza"
          isDanger={!isBusy}
          onConfirm={confirmClose}
          onCancel={() => setIsConfirming(false)}
        />
      )}
    </ModalGuardContext.Provider>
  )
}
