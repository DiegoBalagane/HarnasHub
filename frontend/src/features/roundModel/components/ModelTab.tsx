import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { useRefreshAfterUploads } from '../../proDemos/hooks/useProDemos'
import { useModelVersions, useTrainingDemos } from '../hooks/useRoundModel'
import { DemoCounts } from './DemoCounts'
import { TrainingPanel } from './TrainingPanel'
import { VersionList } from './VersionList'

/** "Model" tab of the admin panel: pro demo counts, training and model versions. */
export function ModelTab() {
  const demos = useTrainingDemos()
  const versions = useModelVersions()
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
        Model liczy szansę na wygranie rundy. Uczy się na demkach pro i na naszych meczach.
      </p>
      {!demos.data.storageConfigured && (
        <p role="alert" className="text-sm text-danger-400">
          Magazyn plików nie jest skonfigurowany — trening jest niedostępny.
        </p>
      )}
      <DemoCounts data={demos.data} />
      <TrainingPanel data={demos.data} runningJobId={versions.data.trainingJobId} />
      <VersionList versions={versions.data.versions} />
    </div>
  )
}
