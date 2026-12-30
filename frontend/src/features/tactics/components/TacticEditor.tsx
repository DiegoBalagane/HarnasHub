import { useMemo, useState } from 'react'
import { confirmAction } from '../../../components/confirmAction'
import { Badge } from '../../../components/ui/Badge'
import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import { IconButton } from '../../../components/ui/IconButton'
import { Textarea } from '../../../components/ui/Input'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { SegmentedControl } from '../../../components/ui/SegmentedControl'
import { isAtLeast } from '../../../components/useExitClose'
import { useUnsavedWork } from '../../../components/useUnsavedWork'
import type { TacticDetail, TacticPoint } from '../../../services/tacticsApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { mapSideLabels } from '../../map-strategy/labels'
import { useNades } from '../../nades/hooks/useNades'
import { ReadReceiptBar } from '../../read-receipts/components/ReadReceiptBar'
import { useRoster } from '../../roster/hooks/useRoster'
import { assigneeLabel } from '../assignee'
import { useTacticEffectiveness } from '../hooks/useTacticMatching'
import { useDeleteTactic, useTacticDetail, useUpdateTactic } from '../hooks/useTactics'
import { economyLabels, formatEffectiveness, UNCALIBRATED_MAP_MESSAGE } from '../labels'
import {
  addStep,
  copyStep,
  draftProblem,
  hasContent,
  MAX_STEPS,
  moveStep,
  removeStep,
  throwCount,
  MAX_THROWS,
  toDraft,
  toPayload,
  type TacticDraft,
} from './editor/draft'
import { EditorRadar } from './editor/EditorRadar'
import { PlayersEditor } from './editor/PlayersEditor'
import type { RadarTool } from './editor/radarTool'
import { RadarNotes } from './editor/RadarNotes'
import { StepEditor } from './editor/StepEditor'
import { ThrowEditor } from './editor/ThrowEditor'
import { radarLayout } from './playback/radarLayout'
import { StepStrip } from './playback/StepStrip'
import { TacticPlayback } from './playback/TacticPlayback'
import { TacticDetailsForm } from './TacticDetailsForm'

interface TacticEditorProps {
  tacticId: string
  /** The step shown, from 0; kept by the caller so that it can be linked to. */
  stepIndex: number
  onStepChange: (index: number) => void
  onClose: () => void
}

const modes = [
  { id: 'edit', label: 'Edycja' },
  { id: 'view', label: 'Podgląd' },
] as const

const serialize = (draft: TacticDraft) => JSON.stringify(toPayload(draft))

/** One tactic: players watch it step by step; Coach/Manager also edit it and save once. Small screens start in preview
 * so that scrolling does not move players by accident. */
export function TacticEditor({ tacticId, stepIndex, onStepChange, onClose }: TacticEditorProps) {
  const { data: tactic, isLoading, isError } = useTacticDetail(tacticId)
  const canManage = useIsCoachOrManager()
  const [isEditing, setIsEditing] = useState(() => isAtLeast(1024))
  const updateTactic = useUpdateTactic(tacticId)
  const deleteTactic = useDeleteTactic()
  const { data: effectiveness } = useTacticEffectiveness(tactic?.mapName)
  const { data: roster } = useRoster()
  const { data: nades } = useNades({ mapName: tactic?.mapName })
  const [tool, setTool] = useState<RadarTool | null>(null)
  const [selectedThrow, setSelectedThrow] = useState<string | null>(null)

  // The draft starts from the server copy. A newer copy replaces it only when nothing was changed here.
  const [loaded, setLoaded] = useState<TacticDetail | undefined>(undefined)
  const [draft, setDraft] = useState<TacticDraft | null>(null)
  const savedForm = useMemo(() => (loaded ? serialize(toDraft(loaded)) : null), [loaded])
  if (tactic && tactic !== loaded) {
    setLoaded(tactic)
    const incoming = toDraft(tactic)
    if (!draft || (serialize(draft) === savedForm && serialize(incoming) !== savedForm)) setDraft(incoming)
  }
  const isDirty = draft !== null && savedForm !== null && serialize(draft) !== savedForm
  useUnsavedWork(isDirty)

  const players = draft?.players
  const steps = draft?.steps
  const mapName = tactic?.mapName
  const side = tactic?.side
  const content = useMemo(
    () => (players && steps && mapName && side ? { mapName, side, players, steps } : null),
    [mapName, side, players, steps],
  )
  const playerNames = useMemo(
    () =>
      new Map(
        (players ?? []).flatMap((player) => {
          const name = assigneeLabel(player, roster)
          return name ? [[player.slot, name] as const] : []
        }),
      ),
    [players, roster],
  )

  if (isLoading) return <SectionLoading label="Ładowanie taktyki…" />
  if (isError || !tactic || !draft || !content)
    return <SectionError message="Nie udało się pobrać taktyki." />

  const index = Math.min(draft.steps.length - 1, Math.max(0, stepIndex))
  const canEdit = canManage && isEditing
  const stats = effectiveness?.tactics.find((item) => item.tacticId === tacticId)
  const problem = draftProblem(draft)

  function goTo(next: number) {
    setTool(null)
    setSelectedThrow(null)
    onStepChange(next)
  }

  function change(next: TacticDraft, nextIndex = index) {
    setDraft(next)
    if (nextIndex !== index) goTo(nextIndex)
  }

  function handleSave() {
    if (!draft) return
    const sent = serialize(draft)
    updateTactic.mutate(toPayload(draft), {
      onSuccess: (saved) => {
        // Takes over what the server tidied up, unless more was changed in the meantime.
        setDraft((current) => (current && serialize(current) === sent ? toDraft(saved) : current))
        setSelectedThrow(null)
      },
    })
  }

  async function handleDelete() {
    const confirmed = await confirmAction({
      title: 'Usunąć taktykę?',
      message: `„${tactic!.name}” zniknie na stałe razem z momentami i rzutami.`,
    })
    if (confirmed) deleteTactic.mutate(tacticId, { onSuccess: onClose })
  }

  async function handleRemoveStep() {
    if (hasContent(draft!.steps[index])) {
      const confirmed = await confirmAction({
        title: 'Usunąć moment?',
        message: `„${draft!.steps[index].title}” zniknie razem z pozycjami, rzutami i notatkami.`,
      })
      if (!confirmed) return
    }
    change(removeStep(draft!, index), Math.max(0, index - 1))
    setTool(null)
    setSelectedThrow(null)
  }

  async function handleClose() {
    if (isDirty) {
      const confirmed = await confirmAction({
        title: 'Porzucić zmiany?',
        message: 'Zmiany w taktyce nie są zapisane.',
        confirmLabel: 'Porzuć',
      })
      if (!confirmed) return
    }
    onClose()
  }

  const pointDetail = (point: TacticPoint) => {
    const forWhom = assigneeLabel(point, roster)
    const nade = nades?.find((candidate) => candidate.id === point.nadeEntryId)
    return [forWhom && `Dla: ${forWhom}`, nade && `Granat: ${nade.title}`].filter(Boolean).join(' · ') || null
  }

  const meta = (
    <span className="text-xs text-text-subtle">
      {tactic.mapName} · {mapSideLabels[tactic.side]}
      {effectiveness &&
        (effectiveness.mapCalibrated ? ` · ${formatEffectiveness(stats)}` : ` · ${UNCALIBRATED_MAP_MESSAGE}`)}
    </span>
  )

  return (
    <div className="flex w-full flex-col gap-3">
      <div className="flex flex-wrap items-center gap-2">
        <Button variant="ghost" onClick={handleClose}>
          ← Wróć do listy
        </Button>
        {canManage && (
          <SegmentedControl
            label="Tryb"
            options={modes}
            value={isEditing ? 'edit' : 'view'}
            onChange={(mode) => {
              setTool(null)
              setIsEditing(mode === 'edit')
            }}
          />
        )}
        {canEdit ? (
          <TacticDetailsForm
            value={draft}
            onChange={(changes) => setDraft({ ...draft, ...changes })}
            onSave={handleSave}
            onDelete={handleDelete}
            isSaving={updateTactic.isPending}
            isDeleting={deleteTactic.isPending}
            canSave={problem === null}
          />
        ) : (
          <div className="flex min-w-0 flex-wrap items-center gap-2">
            <h2 className="min-w-0 text-lg font-semibold break-words">{draft.name}</h2>
            <Badge>{economyLabels[draft.economy]}</Badge>
            {meta}
          </div>
        )}
      </div>

      {canEdit ? (
        <>
          <div className="flex min-w-0 flex-wrap items-center gap-2">
            <StepStrip steps={draft.steps} stepIndex={index} onSelect={goTo} className="max-w-full" />
            <div className="flex flex-wrap items-center gap-1">
              <Button
                variant="secondary"
                disabled={draft.steps.length >= MAX_STEPS}
                onClick={() => change(addStep(draft, index), index + 1)}
              >
                + Dodaj moment
              </Button>
              <IconButton
                icon="copy"
                label="Kopiuj moment"
                disabled={
                  draft.steps.length >= MAX_STEPS ||
                  throwCount(draft) + draft.steps[index].throws.length > MAX_THROWS
                }
                onClick={() => change(copyStep(draft, index), index + 1)}
              />
              <IconButton
                icon="chevronLeft"
                label="Przesuń moment wcześniej"
                disabled={index === 0}
                onClick={() => change(moveStep(draft, index, -1), index - 1)}
              />
              <IconButton
                icon="chevronRight"
                label="Przesuń moment później"
                disabled={index === draft.steps.length - 1}
                onClick={() => change(moveStep(draft, index, 1), index + 1)}
              />
              <IconButton
                icon="trash"
                label="Usuń moment"
                disabled={draft.steps.length === 1}
                onClick={handleRemoveStep}
              />
            </div>
            {(problem || updateTactic.isError || isDirty) && (
              <p
                role="status"
                className={`text-sm ${problem || updateTactic.isError ? 'text-danger-400' : 'text-warning-300'}`}
              >
                {problem ??
                  (updateTactic.isError
                    ? `Nie udało się zapisać taktyki. ${updateTactic.error.message}`
                    : 'Masz niezapisane zmiany.')}
              </p>
            )}
          </div>

          <div {...radarLayout(tactic.mapName, '22rem')}>
            <div className="mx-auto w-full max-w-3xl min-w-0">
              <EditorRadar
                mapName={tactic.mapName}
                side={tactic.side}
                draft={draft}
                stepIndex={index}
                onChange={setDraft}
                tool={tool}
                onToolChange={setTool}
                selectedThrow={selectedThrow}
                onSelectThrow={setSelectedThrow}
              />
            </div>

            <div className="flex min-w-0 flex-col gap-4 lg:max-h-[calc(var(--radar-h)+3.25rem)] lg:overflow-y-auto lg:pr-1">
              <StepEditor
                key={draft.steps[index].key}
                draft={draft}
                stepIndex={index}
                onChange={setDraft}
                onToolChange={setTool}
              />
              <ThrowEditor
                draft={draft}
                stepIndex={index}
                onChange={setDraft}
                onToolChange={setTool}
                selectedThrow={selectedThrow}
                onSelectThrow={setSelectedThrow}
                nades={nades}
              />
              <PlayersEditor
                side={tactic.side}
                draft={draft}
                stepIndex={index}
                onChange={setDraft}
                onToolChange={setTool}
              />
              <RadarNotes
                draft={draft}
                stepIndex={index}
                onChange={setDraft}
                onToolChange={setTool}
                nades={nades}
              />
              <Field label="Notatka do całej taktyki (opcjonalnie)">
                {(control) => (
                  <Textarea
                    {...control}
                    maxLength={500}
                    value={draft.note}
                    onChange={(event) => setDraft({ ...draft, note: event.target.value })}
                  />
                )}
              </Field>
              {meta}
              <ReadReceiptBar kind="Tactic" targetId={tacticId} />
            </div>
          </div>
        </>
      ) : (
        <TacticPlayback
          content={content}
          mySlots={tactic.mySlots}
          stepIndex={index}
          onStepChange={onStepChange}
          playerNames={playerNames}
          pointDetail={pointDetail}
        >
          {draft.note && <p className="text-sm break-words text-text-muted">{draft.note}</p>}
          <ReadReceiptBar kind="Tactic" targetId={tacticId} />
        </TacticPlayback>
      )}
    </div>
  )
}
