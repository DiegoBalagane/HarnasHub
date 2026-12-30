import { Button } from '../../../../components/ui/Button'
import { useCallback, useMemo, useState } from 'react'
import { useModalGuard } from '../../../../components/ModalGuardContext'
import type { MapSide } from '../../../../services/mapStrategyApi'
import type { DemoNades } from '../../../../services/tacticsApi'
import { DemoImportSaveForm } from './DemoImportSaveForm'
import { DemoNadeRadarPreview } from './DemoNadeRadarPreview'
import { DemoNadeSelectionList } from './DemoNadeSelectionList'
import { DemoRoundPicker } from './DemoRoundPicker'
import { DemoUploadStep } from './DemoUploadStep'
import { grenadesForSide, MAX_IMPORTED_GRENADES, toImportInputs } from './demoImport'

interface DemoImportWizardProps {
  /** Called with the new tactic's id once it has been saved. */
  onImported: (tacticId: string) => void
}

/** Import-tactic-from-demo wizard: upload → pick round/side and grenades on the radar → name and save. */
export function DemoImportWizard({ onImported }: DemoImportWizardProps) {
  const [demo, setDemo] = useState<DemoNades | null>(null)
  const [roundNumber, setRoundNumber] = useState(1)
  const [side, setSide] = useState<MapSide>('T')
  const [selectedIds, setSelectedIds] = useState<ReadonlySet<number>>(new Set())
  const [isSaving, setIsSaving] = useState(false)

  useModalGuard({ isBusy: false, isDirty: demo !== null })

  const round = demo?.rounds.find((candidate) => candidate.number === roundNumber)
  const grenades = useMemo(() => grenadesForSide(round, side), [round, side])

  const selectRoundAndSide = useCallback((nextDemo: DemoNades, nextRound: number, nextSide: MapSide) => {
    setRoundNumber(nextRound)
    setSide(nextSide)
    const nextGrenades = grenadesForSide(
      nextDemo.rounds.find((r) => r.number === nextRound),
      nextSide,
    )
    setSelectedIds(new Set(nextGrenades.map((grenade) => grenade.id)))
  }, [])

  const toggle = useCallback((ids: number[], selected: boolean) => {
    setSelectedIds((current) => {
      const next = new Set(current)
      for (const id of ids) {
        if (selected) next.add(id)
        else next.delete(id)
      }
      return next
    })
  }, [])

  if (!demo) {
    return (
      <DemoUploadStep
        onExtracted={(extracted) => {
          setDemo(extracted)
          selectRoundAndSide(extracted, extracted.rounds[0]?.number ?? 1, 'T')
        }}
      />
    )
  }

  if (demo.rounds.length === 0) {
    return <p className="text-sm text-text-muted">W tej demce nie znaleziono żadnej rundy meczowej.</p>
  }

  if (isSaving) {
    return (
      <DemoImportSaveForm
        mapName={demo.mapName}
        side={side}
        roundNumber={roundNumber}
        grenades={toImportInputs(grenades, selectedIds)}
        onBack={() => setIsSaving(false)}
        onSaved={onImported}
      />
    )
  }

  const selectedCount = grenades.filter((grenade) => selectedIds.has(grenade.id)).length

  return (
    <div className="flex flex-col gap-3">
      <div className="grid gap-3 md:grid-cols-[17rem_minmax(0,1fr)_13rem]">
        <DemoRoundPicker
          rounds={demo.rounds}
          selectedRound={roundNumber}
          side={side}
          onRoundChange={(number) => selectRoundAndSide(demo, number, side)}
          onSideChange={(nextSide) => selectRoundAndSide(demo, roundNumber, nextSide)}
        />
        <DemoNadeRadarPreview mapName={demo.mapName} grenades={grenades} selectedIds={selectedIds} />
        <DemoNadeSelectionList grenades={grenades} selectedIds={selectedIds} onToggle={toggle} />
      </div>

      {selectedCount > MAX_IMPORTED_GRENADES && (
        <p role="alert" className="text-sm text-warning-300">
          Taktyka mieści najwyżej {MAX_IMPORTED_GRENADES} rzutów. Odznacz część granatów.
        </p>
      )}

      <Button
        type="button"
        disabled={selectedCount === 0 || selectedCount > MAX_IMPORTED_GRENADES}
        onClick={() => setIsSaving(true)}
      >
        Dalej ({selectedCount})
      </Button>
    </div>
  )
}
