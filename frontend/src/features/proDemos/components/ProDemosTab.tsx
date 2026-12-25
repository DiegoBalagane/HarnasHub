import { useEffect } from 'react'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { useInvalidateProDemos, useProBenchmarks, useProDemos } from '../hooks/useProDemos'
import { isPending, useProUploadStore } from '../stores/useProUploadStore'
import { BenchmarkTable } from './BenchmarkTable'
import { DemoList } from './DemoList'
import { DemoUpload } from './DemoUpload'
import { RolesCard } from './RolesCard'
import { UploadList } from './UploadList'

/** "Demki pro" tab of the admin panel: upload, stored demos, reference values and player roles. */
export function ProDemosTab() {
  const demos = useProDemos()
  const benchmarks = useProBenchmarks(demos.data?.demos.length ?? 0)
  const invalidate = useInvalidateProDemos()
  const finished = useProUploadStore((state) => state.items.filter((item) => !isPending(item)).length)

  useEffect(() => {
    if (finished > 0) invalidate()
  }, [finished, invalidate])

  if (demos.isPending) {
    return <SectionLoading label="Ładowanie demek pro…" />
  }

  if (!demos.data) {
    return <SectionError message="Nie udało się pobrać demek pro." />
  }

  return (
    <div className="flex max-w-3xl min-w-0 flex-col gap-4">
      <p className="text-sm text-text-muted">
        Z demek pro liczymy wartości, z którymi porównujemy nas w podsumowaniu meczu. Te same demki uczą model
        rund. Nicki i SteamID nie są zapisywane.
      </p>
      {!demos.data.storageConfigured && (
        <p role="alert" className="text-sm text-danger-400">
          Magazyn plików nie jest skonfigurowany — wgrywanie demek jest niedostępne.
        </p>
      )}
      <DemoUpload disabled={!demos.data.storageConfigured} />
      <UploadList jobs={demos.data.jobs} />
      <DemoList demos={demos.data.demos} />
      {benchmarks.data && (
        <>
          <BenchmarkTable data={benchmarks.data} />
          <RolesCard rolePlayers={benchmarks.data.rolePlayers} />
        </>
      )}
      {benchmarks.isError && <SectionError message="Nie udało się pobrać wartości odniesienia." />}
    </div>
  )
}
