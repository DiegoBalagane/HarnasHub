import { useState, type FormEvent } from 'react'
import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import { Input, Select } from '../../../components/ui/Input'
import { SectionError } from '../../../components/ui/SectionStates'
import { useRoster } from '../../roster/hooks/useRoster'
import { useAddRoundComment, useDeleteRoundComment, useRoundComments } from '../hooks/useRoundComments'

/** Team comments on the watched round, with an optional player tag. */
export function RoundComments({
  matchResultId,
  roundNumber,
}: {
  matchResultId: string
  roundNumber: number
}) {
  const { data: comments, isError } = useRoundComments(matchResultId)
  const { data: roster } = useRoster()
  const addComment = useAddRoundComment(matchResultId)
  const deleteComment = useDeleteRoundComment(matchResultId)
  const [text, setText] = useState('')
  const [taggedUserId, setTaggedUserId] = useState('')
  // Playback moves on by itself, so a draft stays with the round it was started on.
  const [draftRound, setDraftRound] = useState<number | null>(null)
  const targetRound = draftRound ?? roundNumber
  const ofRound = comments?.filter((comment) => comment.roundNumber === roundNumber)

  function submit(event: FormEvent) {
    event.preventDefault()
    addComment.mutate(
      { roundNumber: targetRound, text: text.trim(), taggedUserId: taggedUserId || null },
      {
        onSuccess: () => {
          setText('')
          setDraftRound(null)
        },
      },
    )
  }

  return (
    <section className="mt-4 flex flex-col gap-2">
      <h3 className="text-sm font-medium">Komentarze do rundy {roundNumber}</h3>
      {isError && <SectionError message="Nie udało się pobrać komentarzy." compact />}
      {ofRound && ofRound.length > 0 && (
        <ul className="flex flex-col gap-2">
          {ofRound.map((comment) => (
            <li
              key={comment.id}
              className="flex items-start gap-2 rounded-lg bg-surface-card px-3 py-2 text-sm"
            >
              <div className="min-w-0 flex-1">
                <p className="text-xs text-text-subtle">
                  {comment.authorName}
                  {comment.taggedName && ` → ${comment.taggedName}`}
                </p>
                <p className="break-words whitespace-pre-wrap text-text-muted">{comment.text}</p>
              </div>
              {comment.canDelete && (
                <Button variant="ghost" type="button" onClick={() => deleteComment.mutate(comment.id)}>
                  Usuń
                </Button>
              )}
            </li>
          ))}
        </ul>
      )}
      <form onSubmit={submit} className="flex flex-wrap items-end gap-2">
        <Field label={`Komentarz (runda ${targetRound})`} className="min-w-0 flex-1 basis-52">
          {(control) => (
            <Input
              {...control}
              maxLength={500}
              required
              value={text}
              onChange={(e) => {
                setText(e.target.value)
                setDraftRound(e.target.value ? targetRound : null)
              }}
            />
          )}
        </Field>
        <Field label="Dotyczy" className="max-w-44">
          {(control) => (
            <Select {...control} value={taggedUserId} onChange={(e) => setTaggedUserId(e.target.value)}>
              <option value="">Całej drużyny</option>
              {roster
                ?.filter((member) => member.role !== 'Guest')
                .map((member) => (
                  <option key={member.id} value={member.id}>
                    {member.inGameNickname ?? member.displayName}
                  </option>
                ))}
            </Select>
          )}
        </Field>
        <Button type="submit" variant="secondary" isLoading={addComment.isPending}>
          Dodaj
        </Button>
      </form>
      {addComment.isError && <SectionError message="Nie udało się dodać komentarza." compact />}
      {deleteComment.isError && <SectionError message="Nie udało się usunąć komentarza." compact />}
    </section>
  )
}
