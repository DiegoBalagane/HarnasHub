import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { Field } from '../../../components/ui/Field'
import { Input } from '../../../components/ui/Input'
import { toast } from '../../../components/ui/toastStore'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useUpdateOwnNickname } from '../hooks/useRoster'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

/** Settings form for the caller's in-game nickname: set/change it, or clear it back to the Discord name. */
export function NicknameSettings() {
  const displayName = useAuthStore((state) => state.displayName)
  const inGameNickname = useAuthStore((state) => state.inGameNickname)
  const updateNickname = useUpdateOwnNickname()
  const [draft, setDraft] = useState(inGameNickname ?? '')
  useUnsavedWork(draft.trim() !== (inGameNickname ?? ''))

  // The store only learns the nickname from the roster fetch, which resolves after this
  // component's first render — without this, the field stays stuck on the empty initial state.
  const [syncedValue, setSyncedValue] = useState(inGameNickname)
  if (inGameNickname !== syncedValue) {
    setSyncedValue(inGameNickname)
    setDraft(inGameNickname ?? '')
  }

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    updateNickname.mutate(draft.trim() === '' ? null : draft.trim(), {
      onSuccess: () => toast('Zapisano nick.', { tone: 'success' }),
    })
  }

  function handleClear() {
    setDraft('')
    updateNickname.mutate(null)
  }

  return (
    <Card>
      <form onSubmit={handleSubmit} className="flex flex-col gap-3">
        <Field
          label="Nick w grze"
          hint={`Wyświetla się w kalendarzu, składzie i na mapach zamiast nazwy z Discorda (${displayName}).`}
          error={updateNickname.isError ? updateNickname.error.message : undefined}
        >
          {(control) => (
            <Input
              {...control}
              maxLength={32}
              placeholder="np. s1mple"
              value={draft}
              onChange={(event) => setDraft(event.target.value)}
            />
          )}
        </Field>

        <div className="flex flex-wrap gap-2">
          <Button type="submit" isLoading={updateNickname.isPending}>
            Zapisz
          </Button>
          {displayName && draft !== displayName && (
            <Button
              variant="ghost"
              onClick={() => setDraft(displayName.slice(0, 32).replace(/[\uD800-\uDBFF]$/, ''))}
            >
              Użyj nazwy z Discorda
            </Button>
          )}
          {inGameNickname && (
            <Button variant="secondary" onClick={handleClear} disabled={updateNickname.isPending}>
              Usuń nick
            </Button>
          )}
        </div>
      </form>
    </Card>
  )
}
