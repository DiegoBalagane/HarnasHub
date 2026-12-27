import { Select, Textarea } from '../../../components/ui/Input'
import { Button } from '../../../components/ui/Button'
import { useState } from 'react'
import type { MapName } from '../../../services/nadesApi'
import { useNades } from '../../nades/hooks/useNades'
import { grenadeTypeLabels } from '../../nades/labels'
import { useUnsavedWork } from '../../../components/useUnsavedWork'
import { useRoster } from '../../roster/hooks/useRoster'
import { teamRoleLabels } from '../../roster/labels'
import { assigneeLabel, assigneeValue, parseAssignee, type PointAssignee } from '../assignee'

interface TacticPointEditorProps {
  displayNumber: number
  mapName: MapName
  description: string
  nadeEntryId: string | null
  assignee: PointAssignee
  canEdit: boolean
  onChange: (changes: { description: string | null; nadeEntryId: string | null } & PointAssignee) => void
  onRemove: () => void
  onClose: () => void
}

/** Inline editor for one numbered radar point — a short instruction plus an optional link to a saved nade lineup. */
export function TacticPointEditor({
  displayNumber,
  mapName,
  description,
  nadeEntryId,
  assignee,
  canEdit,
  onChange,
  onRemove,
  onClose,
}: TacticPointEditorProps) {
  const [text, setText] = useState(description)
  const [selectedNadeId, setSelectedNadeId] = useState(nadeEntryId ?? '')
  const [selectedAssignee, setSelectedAssignee] = useState(assigneeValue(assignee))
  const { data: roster } = useRoster()
  useUnsavedWork(
    canEdit &&
      (text !== description ||
        selectedNadeId !== (nadeEntryId ?? '') ||
        selectedAssignee !== assigneeValue(assignee)),
  )
  const { data: nades } = useNades({ mapName })

  function handleSave() {
    onChange({
      description: text.trim() === '' ? null : text.trim(),
      nadeEntryId: selectedNadeId || null,
      ...parseAssignee(selectedAssignee),
    })
    onClose()
  }

  return (
    <div className="flex flex-col gap-2 rounded-xl bg-surface-card p-3">
      <div className="flex items-center justify-between">
        <p className="text-xs text-text-muted">Punkt {displayNumber}</p>
        <Button variant="ghost" type="button" onClick={onClose}>
          Zamknij
        </Button>
      </div>

      <Textarea
        aria-label="Co robić w tym miejscu…"
        maxLength={300}
        rows={2}
        readOnly={!canEdit}
        placeholder="Co robić w tym miejscu…"
        value={text}
        onChange={(event) => setText(event.target.value)}
      />

      {canEdit ? (
        <Select
          aria-label="Dla kogo"
          value={selectedAssignee}
          onChange={(event) => setSelectedAssignee(event.target.value)}
        >
          <option value="">Dla nikogo konkretnego</option>
          <optgroup label="Role">
            {Object.entries(teamRoleLabels).map(([role, label]) => (
              <option key={role} value={`role:${role}`}>
                {label}
              </option>
            ))}
          </optgroup>
          <optgroup label="Gracze">
            {roster
              ?.filter((member) => member.role !== 'Guest')
              .map((member) => (
                <option key={member.id} value={`user:${member.id}`}>
                  {member.inGameNickname ?? member.displayName}
                </option>
              ))}
          </optgroup>
        </Select>
      ) : (
        assigneeLabel(assignee, roster) && (
          <p className="text-xs text-text-subtle">Dla: {assigneeLabel(assignee, roster)}</p>
        )
      )}

      {canEdit ? (
        <Select
          aria-label="Podpięty granat"
          value={selectedNadeId}
          onChange={(event) => setSelectedNadeId(event.target.value)}
        >
          <option value="">Bez podpiętego granatu</option>
          {nades?.map((nade) => (
            <option key={nade.id} value={nade.id}>
              {grenadeTypeLabels[nade.type]} — {nade.title}
            </option>
          ))}
        </Select>
      ) : (
        nadeEntryId &&
        nades?.find((nade) => nade.id === nadeEntryId) && (
          <p className="text-xs text-text-subtle">
            Granat: {nades.find((nade) => nade.id === nadeEntryId)!.title}
          </p>
        )
      )}

      {canEdit && (
        <div className="flex gap-2">
          <Button type="button" onClick={handleSave}>
            Zapisz punkt
          </Button>
          <Button variant="secondary" type="button" onClick={onRemove}>
            Usuń punkt
          </Button>
        </div>
      )}
    </div>
  )
}
