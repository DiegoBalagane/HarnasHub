import { useState } from 'react'
import { Modal } from '../../../components/Modal'
import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import { Input, Select } from '../../../components/ui/Input'
import { Checkbox } from '../../../components/ui/Toggle'
import type { VoiceTrack } from '../../../services/voiceApi'
import { useRoster } from '../../roster/hooks/useRoster'
import { useNameVoice, useRestoreVoiceName } from '../hooks/useVoice'

/** The value of the list entry for somebody without an account. */
const OUTSIDER = 'outsider'

/** "Kto to jest?" of one voice: a team member or a typed name, remembered for later recordings unless unticked. */
export function WhoIsThisDialog({ track, onClose }: { track: VoiceTrack; onClose: () => void }) {
  const roster = useRoster()
  const save = useNameVoice()
  const restore = useRestoreVoiceName()
  const [person, setPerson] = useState(track.userId ?? (track.isUnknown ? '' : OUTSIDER))
  const [alias, setAlias] = useState(track.userId || track.isUnknown ? '' : track.name)
  const [always, setAlways] = useState(true)

  const members = (roster.data ?? []).filter((member) => member.role !== 'Guest')
  const isOutsider = person === OUTSIDER
  const isIncomplete = person === '' || (isOutsider && alias.trim() === '')

  return (
    <Modal title="Kto to jest?" onClose={onClose}>
      <form
        className="flex flex-col gap-4"
        onSubmit={(event) => {
          event.preventDefault()
          if (isIncomplete) return
          save.mutate(
            {
              track,
              assignment: isOutsider
                ? { userId: null, alias: alias.trim() }
                : { userId: person, alias: null },
              always,
            },
            { onSuccess: onClose },
          )
        }}
      >
        <p className="text-sm break-words text-text-muted">Na Discordzie: {track.discordName}</p>

        <Field label="Osoba">
          {(control) => (
            <Select {...control} value={person} onChange={(event) => setPerson(event.target.value)}>
              <option value="" disabled>
                Wybierz…
              </option>
              {members.map((member) => (
                <option key={member.id} value={member.id}>
                  {member.inGameNickname || member.displayName}
                </option>
              ))}
              <option value={OUTSIDER}>Ktoś inny (wpiszę nazwę)</option>
            </Select>
          )}
        </Field>

        {isOutsider && (
          <Field label="Nazwa">
            {(control) => (
              <Input
                {...control}
                value={alias}
                maxLength={50}
                onChange={(event) => setAlias(event.target.value)}
              />
            )}
          </Field>
        )}

        <Checkbox
          label="Zapamiętaj też na inne nagrania"
          checked={always}
          onChange={(event) => setAlways(event.target.checked)}
        />

        <div className="flex flex-wrap justify-end gap-2">
          {(track.hasOwnChoice || track.hasSpeakerChoice) && (
            <Button
              variant="ghost"
              className="mr-auto"
              isLoading={restore.isPending}
              onClick={() => restore.mutate(track, { onSuccess: onClose })}
            >
              Przywróć automatyczny podpis
            </Button>
          )}
          <Button type="submit" isLoading={save.isPending} disabled={isIncomplete}>
            Zapisz
          </Button>
        </div>
      </form>
    </Modal>
  )
}
