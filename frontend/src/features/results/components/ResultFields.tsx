import { DateTimePicker } from '../../../components/ui/DateTimePicker'
import { Field } from '../../../components/ui/Field'
import { Input, Select } from '../../../components/ui/Input'
import type { MapName } from '../../../services/nadesApi'
import type { MatchCategory } from '../../../services/resultsApi'
import { mapNames } from '../../nades/labels'
import { OpponentNameInput } from '../../opponents/components/OpponentNameInput'
import { FIELD_CONTROL_CLASS, MAX_SCORE } from '../constants'
import { useLeagues } from '../hooks/useLeagues'
import { useTournaments } from '../hooks/useTournaments'
import { matchCategories, matchCategoryLabels } from '../labels'
import type { ResultDraft } from '../resultDraft'
import type { TouchedField } from '../faceitPrefill'
import { LeaguePicker } from './LeaguePicker'
import { TournamentPicker } from './TournamentPicker'

interface ResultFieldsProps {
  draft: ResultDraft
  /** Applies a change and says which field the coach edited by hand. */
  onChange: (patch: Partial<ResultDraft>, field: TouchedField) => void
  /** The date is only the demo file's, so the coach has to check it. */
  isDateGuessed?: boolean
}

/** Opponent, score, category, map and date of a result, one column that fits a 320px screen. */
export function ResultFields({ draft, onChange, isDateGuessed = false }: ResultFieldsProps) {
  const { data: tournaments } = useTournaments()
  const { data: leagues } = useLeagues()

  return (
    <>
      <Field label="Rywal">
        {(control) => (
          <OpponentNameInput
            id={control.id}
            required
            placeholder="Nazwa drużyny"
            value={draft.opponent}
            onChange={(opponent) => onChange({ opponent }, 'opponent')}
            className={FIELD_CONTROL_CLASS}
          />
        )}
      </Field>

      <div className="grid grid-cols-2 gap-3">
        <Field label="Nasz wynik">
          {(control) => (
            <Input
              {...control}
              type="number"
              inputMode="numeric"
              min={0}
              max={MAX_SCORE}
              value={draft.ourScore}
              onChange={(event) => onChange({ ourScore: event.target.value }, 'score')}
            />
          )}
        </Field>
        <Field label="Wynik rywala">
          {(control) => (
            <Input
              {...control}
              type="number"
              inputMode="numeric"
              min={0}
              max={MAX_SCORE}
              value={draft.opponentScore}
              onChange={(event) => onChange({ opponentScore: event.target.value }, 'score')}
            />
          )}
        </Field>
      </div>

      <div className="grid gap-3 sm:grid-cols-2">
        <Field label="Rodzaj">
          {(control) => (
            <Select
              {...control}
              value={draft.category}
              onChange={(event) =>
                onChange(
                  { category: event.target.value as MatchCategory, tournamentId: '', leagueId: '' },
                  'category',
                )
              }
            >
              {matchCategories.map((option) => (
                <option key={option} value={option}>
                  {matchCategoryLabels[option]}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Field label="Mapa (opcjonalnie)">
          {(control) => (
            <Select
              {...control}
              value={draft.mapName}
              onChange={(event) => onChange({ mapName: event.target.value as MapName | '' }, 'map')}
            >
              <option value="">Bez mapy</option>
              {mapNames.map((map) => (
                <option key={map} value={map}>
                  {map}
                </option>
              ))}
            </Select>
          )}
        </Field>
      </div>

      <div className="flex min-w-0 flex-col gap-1">
        <span className="text-sm font-medium text-text">Data i godzina meczu</span>
        <DateTimePicker
          label="Data i godzina meczu"
          placeholder="Teraz"
          value={draft.playedAt}
          onChange={(playedAt) => onChange({ playedAt }, 'playedAt')}
          className="min-h-11 w-full !rounded-lg !border-control-border !bg-surface-raised"
        />
        {isDateGuessed && (
          <p className="text-xs text-warning-300">
            Data z pliku demki, nie z meczu — sprawdź ją przed zapisem.
          </p>
        )}
      </div>

      {draft.category === 'Tournament' && (
        <TournamentPicker
          tournaments={tournaments ?? []}
          value={draft.tournamentId}
          onChange={(tournamentId) => onChange({ tournamentId }, 'category')}
        />
      )}

      {draft.category === 'League' && (
        <LeaguePicker
          leagues={leagues ?? []}
          value={draft.leagueId}
          onChange={(leagueId) => onChange({ leagueId }, 'category')}
        />
      )}
    </>
  )
}
