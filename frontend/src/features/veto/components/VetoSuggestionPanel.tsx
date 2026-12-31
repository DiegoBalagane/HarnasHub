import { memo, useState } from 'react'
import type { MapVetoSuggestion } from '../../../services/vetoApi'
import { useVetoSuggestion } from '../hooks/useVeto'
import { vetoActionClasses, vetoRecommendationLabels } from '../labels'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { Icon } from '../../../components/ui/Icon'

/** Suggested veto against an opponent: maps from best pick to first ban, each expandable to the reasons behind its score. */
export function VetoSuggestionPanel({ opponentName }: { opponentName: string }) {
  const { data: suggestion, isLoading, isError } = useVetoSuggestion(opponentName)

  return (
    <section className="flex flex-col gap-2">
      <h2 className="text-lg font-medium">Asystent veto (z naszych danych)</h2>
      <p className="text-xs text-text-subtle">
        Na podstawie puli map, Waszych wyników (ogólnie i z tym rywalem), taktyk w bibliotece i zapisanych
        veto rywala. Liczba przy mapie to jej ocena: plus przemawia za wyborem, minus za banem. To podpowiedź,
        nie wyrocznia — kliknij mapę, żeby zobaczyć dlaczego.
      </p>

      {isLoading && <SectionLoading label="Liczenie sugestii…" />}
      {isError && <SectionError message="Nie udało się pobrać sugestii veto." compact />}

      {suggestion && (
        <>
          <ol className="flex flex-col gap-1">
            {suggestion.maps.map((map) => (
              <SuggestionRow key={map.mapName} map={map} />
            ))}
          </ol>

          <p className="text-xs text-text-subtle">
            {suggestion.recordedOpponentVetoes === 0
              ? 'Brak zapisanych veto rywala — zapisz veto przy wydarzeniu, a asystent zacznie uwzględniać ich nawyki.'
              : `Nawyki rywala z ${suggestion.recordedOpponentVetoes} zapisanych veto: ` +
                suggestion.opponentTendencies
                  .map(
                    (t) =>
                      `${t.mapName} (${[t.picks && `pick ${t.picks}×`, t.bans && `ban ${t.bans}×`].filter(Boolean).join(', ')})`,
                  )
                  .join(', ')}
          </p>
        </>
      )}
    </section>
  )
}

/** One suggested map; clicking it reveals the reasons. */
const SuggestionRow = memo(function SuggestionRow({ map }: { map: MapVetoSuggestion }) {
  const [isOpen, setIsOpen] = useState(false)

  return (
    <li className="min-w-0 rounded-xl bg-surface-card">
      <button
        type="button"
        onClick={() => setIsOpen((current) => !current)}
        aria-expanded={isOpen}
        disabled={map.reasons.length === 0}
        className="flex min-h-11 w-full items-center justify-between gap-2 px-3 py-2 text-left text-sm"
      >
        <span className="flex items-center gap-2">
          <span
            className={`w-14 rounded-full border px-2 py-0.5 text-center text-xs ${vetoActionClasses[map.recommendation]}`}
          >
            {vetoRecommendationLabels[map.recommendation]}
          </span>
          {map.mapName}
        </span>
        {map.reasons.length === 0 ? (
          <span className="text-xs text-text-subtle">brak danych</span>
        ) : (
          <span className="tabular-nums text-text-subtle">
            {map.score > 0 ? `+${map.score}` : map.score}{' '}
            <Icon name={isOpen ? 'chevronUp' : 'chevronDown'} className="inline h-4 w-4" />
          </span>
        )}
      </button>
      {isOpen && (
        <ul className="list-disc px-8 pb-2 text-xs text-text-muted">
          {map.reasons.map((reason) => (
            <li key={reason}>{reason}</li>
          ))}
        </ul>
      )}
    </li>
  )
})
