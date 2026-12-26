import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import { Input } from '../../../components/ui/Input'
import { ApiError } from '../../../services/apiClient'
import { resultsApi, type AnalyzeDemoResult, type FaceitMatchPrefill } from '../../../services/resultsApi'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

interface FaceitMatchLinkFieldProps {
  analysis: AnalyzeDemoResult
  onFound: (match: FaceitMatchPrefill) => void
}

/** "Z którego meczu?" — for a demo whose name no longer identifies its FACEIT match, a pasted room link fills the same
 * fields. Not a form of its own, since it sits inside the result form. */
export function FaceitMatchLinkField({ analysis, onFound }: FaceitMatchLinkFieldProps) {
  const [link, setLink] = useState('')
  const lookup = useMutation({
    mutationFn: () =>
      resultsApi.getFaceitMatch(link.trim(), analysis.teamA.steamIds, analysis.teamB.steamIds),
    onSuccess: onFound,
  })
  useUnsavedWork(link.trim() !== '' && !lookup.isSuccess)

  return (
    <div className="flex flex-col gap-2 sm:flex-row sm:items-end">
      <Field label="Z którego meczu? (opcjonalnie, link FACEIT)" className="min-w-0 flex-1">
        {(control) => (
          <Input
            {...control}
            type="url"
            value={link}
            maxLength={1000}
            placeholder="https://www.faceit.com/pl/cs2/room/…"
            onChange={(event) => setLink(event.target.value)}
            onKeyDown={(event) => {
              if (event.key !== 'Enter') return
              event.preventDefault()
              if (link.trim()) lookup.mutate()
            }}
          />
        )}
      </Field>
      <Button
        variant="secondary"
        isLoading={lookup.isPending}
        disabled={!link.trim()}
        onClick={() => lookup.mutate()}
      >
        Uzupełnij z meczu
      </Button>
      {lookup.isError && (
        <p role="alert" className="text-xs text-danger-400">
          {lookup.error instanceof ApiError ? lookup.error.message : 'Nie udało się pobrać meczu.'}
        </p>
      )}
    </div>
  )
}
