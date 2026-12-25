import { useState } from 'react'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useRoster, useUpdateOwnPinMark } from '../hooks/useRoster'

/** Lets any roster member pick a single character shown on their map-radar pin instead of auto-generated initials. */
export function PinMarkSettings() {
  const userId = useAuthStore((state) => state.userId)
  const { data: roster } = useRoster()
  const updatePinMark = useUpdateOwnPinMark()
  const me = roster?.find((member) => member.id === userId)
  const [mark, setMark] = useState(me?.pinMark ?? '')

  // `me` only resolves once the roster query lands, which is after this component's first
  // render — without this, the field stays stuck on the empty initial state forever.
  const [syncedValue, setSyncedValue] = useState(me?.pinMark)
  if (me?.pinMark !== syncedValue) {
    setSyncedValue(me?.pinMark)
    setMark(me?.pinMark ?? '')
  }

  if (!me) {
    return null
  }

  // Counts grapheme clusters rather than raw characters, so a single emoji (which can span a
  // surrogate pair plus modifiers) still counts as "one", matching the backend's own check.
  function firstGrapheme(value: string): string {
    const [first] = new Intl.Segmenter(undefined, { granularity: 'grapheme' }).segment(value)
    return first?.segment ?? ''
  }

  function save() {
    updatePinMark.mutate(mark.trim() === '' ? null : mark.trim())
  }

  return (
    <div className="flex w-full max-w-md flex-col gap-3 rounded-md border border-surface-border p-4">
      <div>
        <h2 className="font-medium">Znak na pinezce</h2>
        <p className="text-xs text-text-subtle">
          Pojedynczy znak (cyfra, litera lub emoji) pokazywany na Twojej pinezce zamiast inicjałów.
        </p>
      </div>

      <div className="flex items-center gap-2">
        <input
          maxLength={8}
          placeholder="np. 7"
          value={mark}
          onChange={(event) => setMark(firstGrapheme(event.target.value))}
          className="w-20 rounded-md border border-surface-border bg-surface-card px-3 py-2 text-center text-sm outline-none focus:border-control-border"
        />
        <button
          type="button"
          disabled={updatePinMark.isPending}
          onClick={save}
          className="rounded-md bg-primary-500 px-3 py-1.5 text-xs font-medium text-primary-950 transition hover:bg-primary-400 disabled:opacity-50"
        >
          Zapisz
        </button>
        {me.pinMark && (
          <button
            type="button"
            disabled={updatePinMark.isPending}
            onClick={() => {
              setMark('')
              updatePinMark.mutate(null)
            }}
            className="rounded-md border border-surface-border px-3 py-1.5 text-xs text-text-muted transition hover:border-control-border disabled:opacity-50"
          >
            Usuń
          </button>
        )}
      </div>

      {updatePinMark.isError && <p className="text-sm text-danger-400">{updatePinMark.error.message}</p>}
    </div>
  )
}
