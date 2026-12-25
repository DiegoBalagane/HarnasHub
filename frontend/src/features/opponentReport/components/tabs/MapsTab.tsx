import type { OpponentReport, VetoFormat } from '../../../../services/opponentReportApi'
import { useOpponentProfile } from '../../../opponents/hooks/useOpponents'
import { VetoSuggestionPanel } from '../../../veto/components/VetoSuggestionPanel'
import { useVetoSuggestion } from '../../../veto/hooks/useVeto'
import { hasOpponentData, hasVetoData } from '../../vetoData'
import { HeadToHeadMaps } from '../HeadToHeadMaps'
import { MapMatrix } from '../MapMatrix'
import { VetoPlanSection } from '../VetoPlanSection'
import { ConnectFaceit } from './ConnectFaceit'

interface MapsTabProps {
  report: OpponentReport
  format: VetoFormat
  onFormatChange: (format: VetoFormat) => void
}

/** "Mapy i veto": our history first, the FACEIT comparison when there is data, the veto assistant when it knows anything. */
export function MapsTab({ report, format, onFormatChange }: MapsTabProps) {
  const { data: profile } = useOpponentProfile(report.opponentName)
  const { data: suggestion } = useVetoSuggestion(report.opponentName)
  const hasData = hasOpponentData(report)

  return (
    <>
      {profile && <HeadToHeadMaps profile={profile} />}
      {hasData && (
        <>
          <MapMatrix
            maps={report.maps}
            comfort={report.individualForm?.theirs.mapComfort}
            lineup={report.activeLineup}
          />
          <VetoPlanSection plans={report.vetoPlans} format={format} onFormatChange={onFormatChange} />
        </>
      )}
      {hasVetoData(report, suggestion, profile?.matches ?? []) ? (
        <VetoSuggestionPanel opponentName={report.opponentName} />
      ) : (
        <p className="text-sm text-text-muted">
          Brak danych do veto: połącz rywala z FACEIT, zapisz veto przy wydarzeniu albo dodaj mecz z wpisaną
          mapą.
        </p>
      )}
      {!hasData && <ConnectFaceit report={report} />}
    </>
  )
}
