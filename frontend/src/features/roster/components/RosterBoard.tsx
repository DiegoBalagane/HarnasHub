import { DndContext, useDraggable, useDroppable, type DragEndEvent } from '@dnd-kit/core'
import { Card } from '../../../components/ui/Card'
import { Menu } from '../../../components/ui/Menu'
import type { TeamMember } from '../../../services/rosterApi'
import { useRoster } from '../hooks/useRoster'
import { useUpdateRosterSlot } from '../hooks/useRosterOptimistic'
import { playsMatches } from '../labels'

type ColumnId = 'Main' | 'Bench'
const maxMainRosterSize = 5

const columns: { id: ColumnId; title: string; moveLabel: string }[] = [
  { id: 'Main', title: `Główny skład (max ${maxMainRosterSize})`, moveLabel: 'Przenieś do głównego składu' },
  { id: 'Bench', title: 'Ławka', moveLabel: 'Przenieś na ławkę' },
]

function columnFor(member: TeamMember): ColumnId {
  return member.rosterSlot === 'Main' ? 'Main' : 'Bench'
}

/** Draggable name plus a "…" menu that moves the member without dragging. */
function MemberCard({
  member,
  isMainFull,
  onMove,
}: {
  member: TeamMember
  isMainFull: boolean
  onMove: (column: ColumnId) => void
}) {
  const { attributes, listeners, setNodeRef, transform, isDragging } = useDraggable({ id: member.id })
  const name = member.inGameNickname ?? member.displayName

  return (
    <div
      ref={setNodeRef}
      style={
        transform ? { transform: `translate(${transform.x}px, ${transform.y}px)`, zIndex: 10 } : undefined
      }
      className={`flex items-center gap-1 rounded-lg bg-surface-raised pl-3 ${isDragging ? 'opacity-50' : ''}`}
    >
      <div
        {...listeners}
        {...attributes}
        className="flex min-h-11 min-w-0 flex-1 cursor-grab touch-none items-center text-sm active:cursor-grabbing"
      >
        <span className="truncate">{name}</span>
        {member.isCoach && <span className="ml-2 text-xs text-text-muted">(trener)</span>}
      </div>
      <Menu
        label={`Przenieś: ${name}`}
        items={columns
          .filter((column) => column.id !== columnFor(member))
          .map((column) => ({
            // A coach leaving the five does not go to the bench but back to the coach block.
            label: member.isCoach && column.id === 'Bench' ? 'Usuń z głównego składu' : column.moveLabel,
            disabled: column.id === 'Main' && isMainFull,
            onSelect: () => onMove(column.id),
          }))}
      />
    </div>
  )
}

/** Column drop target; the Main column stops accepting drops once it is full. */
function Column({
  id,
  title,
  isFull,
  children,
}: {
  id: ColumnId
  title: string
  isFull: boolean
  children: React.ReactNode[]
}) {
  const { setNodeRef, isOver } = useDroppable({ id, disabled: isFull })

  return (
    <div
      ref={setNodeRef}
      className={`flex min-h-30 min-w-0 flex-1 flex-col gap-2 rounded-lg border p-2 transition-colors ${
        isOver ? 'border-primary-500' : 'border-surface-border'
      }`}
    >
      <h3 className="text-sm font-medium text-text-muted">
        {title}
        {isFull && ' — pełny'}
      </h3>
      {children}
      {children.length === 0 && <p className="text-sm text-text-muted">Nikogo tu nie ma</p>}
    </div>
  )
}

/** Coach/Manager board picking the main five (every other player is bench), by dragging or from each card's menu.
 * A coach outside the five is listed below the columns, so they can still be moved in. */
export function RosterBoard() {
  const { data: roster } = useRoster()
  const updateRosterSlot = useUpdateRosterSlot()

  const members = (roster ?? []).filter((member) => member.role !== 'Guest')
  const isMainFull = members.filter((member) => member.rosterSlot === 'Main').length >= maxMainRosterSize
  const players = members.filter(playsMatches)
  const coaches = members.filter((member) => !playsMatches(member))

  function move(userId: string, column: ColumnId) {
    const member = members.find((candidate) => candidate.id === userId)
    if (!member || columnFor(member) === column) return

    updateRosterSlot.mutate({ userId, rosterSlot: column === 'Main' ? 'Main' : null })
  }

  function handleDragEnd({ active, over }: DragEndEvent) {
    if (over) move(String(active.id), over.id as ColumnId)
  }

  const renderCard = (member: TeamMember) => (
    <MemberCard
      key={member.id}
      member={member}
      isMainFull={isMainFull}
      onMove={(target) => move(member.id, target)}
    />
  )

  return (
    <Card>
      <DndContext onDragEnd={handleDragEnd}>
        <div className="flex flex-col gap-3 sm:flex-row">
          {columns.map((column) => (
            <Column
              key={column.id}
              id={column.id}
              title={column.title}
              isFull={column.id === 'Main' && isMainFull}
            >
              {players.filter((member) => columnFor(member) === column.id).map(renderCard)}
            </Column>
          ))}
        </div>
        {coaches.length > 0 && (
          <div className="mt-3 flex flex-col gap-2">
            <h3 className="text-sm font-medium text-text-muted">Trener (nie gra w meczach)</h3>
            {coaches.map(renderCard)}
          </div>
        )}
      </DndContext>
    </Card>
  )
}
