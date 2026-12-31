import { memo, useCallback, useState } from 'react'
import { Badge } from '../../../components/ui/Badge'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { EmptyState } from '../../../components/ui/EmptyState'
import { MODEL_PANEL } from '../../../constants'
import type { ModelVersion } from '../../../services/modelApi'
import { useSwitchVersion } from '../hooks/useRoundModel'
import { beatsTable, calibrationSentence, formatDate, versionStatus } from '../labels'

/** A switch waiting for confirmation: the version to turn on, or with a null id turning the model off. */
interface PendingSwitch {
  id: string | null
  title: string
  message: string
  confirmLabel: string
}

function pendingSwitch(version: ModelVersion | null): PendingSwitch {
  if (version === null) {
    return {
      id: null,
      title: 'Wyłączyć model?',
      message:
        'Drużyna przestanie widzieć kluczowe momenty meczów, a akceptacje trenera przestaną obowiązywać.',
      confirmLabel: 'Wyłącz',
    }
  }

  return {
    id: version.id,
    title: `Włączyć wersję ${version.number}?`,
    message:
      'Akceptacje kluczowych momentów udzielone dla innej wersji przestaną obowiązywać — trener musi je udostępnić ponownie.',
    confirmLabel: 'Włącz',
  }
}

const loss = (value: number | null) => (value === null ? '—' : value.toFixed(4))

interface VersionCardProps {
  version: ModelVersion
  busy: boolean
  onSwitch: (version: ModelVersion | null) => void
}

const VersionCard = memo(function VersionCard({ version, busy, onSwitch }: VersionCardProps) {
  const status = versionStatus(version)
  const evaluation = version.evaluation
  const calibration = evaluation && calibrationSentence(evaluation)
  const failed = evaluation?.criteria.filter((c) => c.status === 'Failed') ?? []
  const warnings = evaluation?.criteria.filter((c) => c.status === 'Warning') ?? []
  const learnedFromOwn = version.learnedFromOwnMatches ?? false

  return (
    <li className="flex flex-col gap-2 rounded-lg bg-surface-raised p-3 text-sm">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <span className="font-medium text-text">
          Wersja {version.number} · {formatDate(version.createdAtUtc)}
        </span>
        <span className="flex flex-wrap gap-1">
          {learnedFromOwn && <Badge tone="warning">Uczyła się na naszych meczach</Badge>}
          <Badge tone={status.tone}>{status.text}</Badge>
        </span>
      </div>

      {learnedFromOwn && !version.isActive && (
        <p className="text-warning-300">
          Ta wersja uczyła się także na naszych meczach. Wytrenuj nową, tylko na demkach pro.
        </p>
      )}

      {evaluation ? (
        <>
          <ul className="flex flex-col gap-1 text-text-muted">
            <li>Trafniejszy niż prosta tabela z historii rund: {beatsTable(evaluation)}</li>
            {calibration && <li>{calibration}</li>}
            {learnedFromOwn ? (
              <li>
                Mecze testowe: {evaluation.testMatches} (w tym nasze: {evaluation.testOwnMatches})
              </li>
            ) : (
              <li>
                Mecze testowe pro: {evaluation.testMatches}, sprawdzony na naszych:{' '}
                {evaluation.testOwnMatches}
              </li>
            )}
            {evaluation.testOwnMatches < MODEL_PANEL.minOwnTestMatches && (
              <li>Model nie był jeszcze sprawdzony na naszych meczach.</li>
            )}
          </ul>
          {failed.length > 0 && (
            <ul className="list-disc pl-5 text-warning-300" aria-label="Niespełnione warunki">
              {failed.map((criterion) => (
                <li key={criterion.check}>{criterion.reason}</li>
              ))}
            </ul>
          )}
          {warnings.length > 0 && (
            <ul className="rounded-lg bg-warning-500/10 p-2 text-warning-300" aria-label="Ostrzeżenia">
              {warnings.map((criterion) => (
                <li key={criterion.check}>{criterion.reason}</li>
              ))}
            </ul>
          )}
          <details>
            <summary className="flex min-h-11 cursor-pointer items-center text-text-muted">
              Szczegóły liczbowe
            </summary>
            <dl className="grid grid-cols-[auto_1fr] gap-x-3 gap-y-1 text-xs text-text-muted">
              <dt>Demki / mecze / rundy</dt>
              <dd>
                {version.demoCount} / {version.matchCount} / {version.roundCount}
              </dd>
              <dt>Błąd modelu (im mniej, tym lepiej)</dt>
              <dd>{loss(evaluation.modelLogLoss)}</dd>
              <dt>Błąd prostej tabeli</dt>
              <dd>{loss(evaluation.baselineLogLoss)}</dd>
              <dt>Błąd zgadywania w ciemno</dt>
              <dd>{loss(evaluation.constantLogLoss)}</dd>
              <dt>Błąd włączonej wtedy wersji</dt>
              <dd>{loss(evaluation.activeLogLoss)}</dd>
              <dt>Średnia pomyłka w szansach</dt>
              <dd>
                {evaluation.calibrationError === null
                  ? '—'
                  : `${(evaluation.calibrationError * 100).toFixed(1)} pkt proc.`}
              </dd>
            </dl>
            <ul className="mt-2 text-xs text-text-muted">
              {evaluation.criteria.map((criterion) => (
                <li key={criterion.check}>{criterion.reason}</li>
              ))}
            </ul>
          </details>
        </>
      ) : (
        <p className="text-text-muted">Nie można odczytać wyników tej wersji.</p>
      )}

      <div className="flex gap-2">
        {version.isActive ? (
          <Button variant="secondary" size="sm" disabled={busy} onClick={() => onSwitch(null)}>
            Wyłącz model
          </Button>
        ) : (
          version.passed &&
          version.compatible &&
          !learnedFromOwn && (
            <Button size="sm" disabled={busy} onClick={() => onSwitch(version)}>
              Włącz wersję {version.number}
            </Button>
          )
        )}
      </div>
    </li>
  )
})

/** Trained versions with their results in plain language; switching on and off. */
export function VersionList({ versions }: { versions: ModelVersion[] }) {
  const change = useSwitchVersion()
  const { mutate } = change
  const [pending, setPending] = useState<PendingSwitch | null>(null)
  const askToSwitch = useCallback((version: ModelVersion | null) => setPending(pendingSwitch(version)), [])

  return (
    <Card className="flex flex-col gap-3">
      <h2 className="text-base font-semibold text-text">Wersje modelu</h2>
      {versions.length === 0 ? (
        <EmptyState
          title="Nie ma jeszcze żadnej wersji."
          description="Po zebraniu danych użyj przycisku „Trenuj model”. Bez włączonej wersji aplikacja działa na samych regułach."
        />
      ) : (
        <>
          <p className="text-xs text-text-muted">
            {versions.some((v) => v.isActive)
              ? 'Jedna wersja jest włączona.'
              : 'Żadna wersja nie jest włączona — aplikacja działa na samych regułach.'}{' '}
            Mecze testowe były użyte tyle razy: {versions.length}. Przy wielu próbach wynik bywa zawyżony.
          </p>
          {change.isError && (
            <p role="alert" className="text-sm text-danger-400">
              {change.error.message}
            </p>
          )}
          <ul className="flex flex-col gap-2">
            {versions.map((version) => (
              <VersionCard
                key={version.id}
                version={version}
                busy={change.isPending}
                onSwitch={askToSwitch}
              />
            ))}
          </ul>
        </>
      )}
      {pending && (
        <ConfirmDialog
          title={pending.title}
          message={pending.message}
          confirmLabel={pending.confirmLabel}
          isDanger={false}
          onCancel={() => setPending(null)}
          onConfirm={() => {
            mutate(pending.id)
            setPending(null)
          }}
        />
      )}
    </Card>
  )
}
