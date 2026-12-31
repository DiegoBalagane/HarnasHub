import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { useRefreshAfterUploads } from '../../proDemos/hooks/useProDemos'
import { useModelReadiness, useModelVersions, useTrainingDemos } from '../hooks/useRoundModel'
import { DemoCounts } from './DemoCounts'
import { ReadinessCard } from './ReadinessCard'
import { TrainingPanel } from './TrainingPanel'
import { VersionList } from './VersionList'

/** "Model" tab of the admin panel: pro demo counts, training and model versions. */
export function ModelTab() {
  const demos = useTrainingDemos()
  const versions = useModelVersions()
  const readiness = useModelReadiness()
  useRefreshAfterUploads()

  if (demos.isPending || versions.isPending) {
    return <SectionLoading label="Ładowanie modelu…" />
  }

  if (!demos.data || !versions.data) {
    return <SectionError message="Nie udało się pobrać danych modelu." />
  }

  return (
    <div className="flex max-w-3xl min-w-0 flex-col gap-4">
      <p className="text-sm text-text-muted">
        Model liczy szansę na wygranie rundy. Uczy się tylko na demkach pro. Na naszych meczach jest
        sprawdzany.
      </p>
      {!demos.data.storageConfigured && (
        <p role="alert" className="text-sm text-danger-400">
          Magazyn plików nie jest skonfigurowany — trening jest niedostępny.
        </p>
      )}
      {readiness.data && <ReadinessCard data={readiness.data} />}
      {readiness.isError && <SectionError message="Nie udało się sprawdzić, czego brakuje modelowi." />}
      <DemoCounts data={demos.data} />
      <TrainingPanel
        data={demos.data}
        runningJobId={versions.data.trainingJobId}
        matchesSinceLastTraining={readiness.data?.matchesSinceLastTraining ?? null}
      />
      <VersionList versions={versions.data.versions} />
    </div>
  )
}
