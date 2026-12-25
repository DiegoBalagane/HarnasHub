import { useEffect } from 'react'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { useInvalidateModel, useModelVersions, useTrainingDemos } from '../hooks/useRoundModel'
import { useModelUploadStore } from '../stores/useModelUploadStore'
import { DemoList } from './DemoList'
import { DemoUpload } from './DemoUpload'
import { TrainingPanel } from './TrainingPanel'
import { VersionList } from './VersionList'

/** "Model" tab of the admin panel: pro demos, training and model versions. */
export function ModelTab() {
  const demos = useTrainingDemos()
  const versions = useModelVersions()
  const invalidate = useInvalidateModel()
  const added = useModelUploadStore((state) => state.items.filter((item) => item.status === 'done').length)

  useEffect(() => {
    if (added > 0) invalidate()
  }, [added, invalidate])

  if (demos.isPending || versions.isPending) {
    return <SectionLoading label="Ładowanie modelu…" />
  }

  if (!demos.data || !versions.data) {
    return <SectionError message="Nie udało się pobrać danych modelu." />
  }

  return (
    <div className="flex max-w-3xl min-w-0 flex-col gap-4">
      <p className="text-sm text-text-muted">
        Model liczy szansę na wygranie rundy. Uczy się na demkach pro wgranych tutaj i na naszych meczach.
      </p>
      {!demos.data.storageConfigured && (
        <p role="alert" className="text-sm text-danger-400">
          Magazyn plików nie jest skonfigurowany — wgrywanie demek i trening są niedostępne.
        </p>
      )}
      <DemoUpload disabled={!demos.data.storageConfigured} />
      <DemoList data={demos.data} />
      <TrainingPanel data={demos.data} runningJobId={versions.data.trainingJobId} />
      <VersionList versions={versions.data.versions} />
    </div>
  )
}
