import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import type { VetoFormat } from '../../../services/opponentReportApi'
import { useOpponentReport } from '../hooks/useOpponentReport'
import { DemosTab } from './tabs/DemosTab'
import { MapsTab } from './tabs/MapsTab'
import { PlayersTab } from './tabs/PlayersTab'
import { SummaryTab } from './tabs/SummaryTab'

interface ReportTabsProps {
  name: string
  tab: 'summary' | 'maps' | 'players' | 'demos'
  format: VetoFormat
  onFormatChange: (format: VetoFormat) => void
}

/** The report about one opponent, one section group per tab. */
export function ReportTabs({ name, tab, format, onFormatChange }: ReportTabsProps) {
  const { data: report, isLoading, isError } = useOpponentReport(name)

  if (isLoading) return <SectionLoading label="Ładowanie raportu…" />
  if (isError || !report) return <SectionError message="Nie udało się pobrać raportu przeciwnika." />

  if (tab === 'demos') return <DemosTab report={report} />
  if (tab === 'maps') return <MapsTab report={report} format={format} onFormatChange={onFormatChange} />
  if (tab === 'players') return <PlayersTab report={report} />
  return <SummaryTab report={report} format={format} />
}
