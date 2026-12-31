import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { useProBenchmarks, useProDemos, useRefreshAfterUploads } from '../hooks/useProDemos'
import { BenchmarkTable } from './BenchmarkTable'
import { DemoList } from './DemoList'
import { DemoUpload } from './DemoUpload'
import { ProCoverage } from './ProCoverage'
import { UploadList } from './UploadList'

/** "Demki pro" tab of the admin panel: upload, stored demos and reference values. */
export function ProDemosTab() {
  const demos = useProDemos()
  const benchmarks = useProBenchmarks(demos.data?.demos.length ?? 0)
  useRefreshAfterUploads()

  if (demos.isPending) {
    return <SectionLoading label="Ładowanie demek pro…" />
  }

  if (!demos.data) {
    return <SectionError message="Nie udało się pobrać demek pro." />
  }

  return (
    <div className="flex max-w-3xl min-w-0 flex-col gap-4">
      <p className="text-sm text-text-muted">
        Z demek pro liczymy wartości, z którymi porównujemy nasze mecze. Te same demki uczą model rund. Nicki
        i SteamID nie są zapisywane.
      </p>
      {!demos.data.storageConfigured && (
        <p role="alert" className="text-sm text-danger-400">
          Magazyn plików nie jest skonfigurowany — wgrywanie demek jest niedostępne.
        </p>
      )}
      <DemoUpload disabled={!demos.data.storageConfigured} />
      <UploadList jobs={demos.data.jobs} />
      <ProCoverage />
      <DemoList demos={demos.data.demos} />
      {benchmarks.data && <BenchmarkTable data={benchmarks.data} />}
      {benchmarks.isError && <SectionError message="Nie udało się pobrać wartości graczy pro." />}
    </div>
  )
}
