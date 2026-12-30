import type { AnalysisBoard } from '../../../services/analysisBoardsApi'
import type { MapName } from '../../../services/nadesApi'
import { EmptyState } from '../../../components/ui/EmptyState'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { BoardCanvas } from '../canvas/BoardCanvas'
import type { Stroke } from '../canvas/types'
import { useAnalysisBoards, useDeleteBoard } from '../hooks/useAnalysisBoards'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'
import { confirmAction } from '../../../components/confirmAction'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium', timeStyle: 'short' })

function groupByMap(boards: AnalysisBoard[]) {
  const groups = new Map<MapName, AnalysisBoard[]>()

  for (const board of boards) {
    const group = groups.get(board.mapName)
    if (group) {
      group.push(board)
    } else {
      groups.set(board.mapName, [board])
    }
  }

  return [...groups.entries()]
}

interface BoardGalleryProps {
  mapFilter?: MapName
  onEdit: (board: AnalysisBoard) => void
}

/** Saved analysis boards grouped by map, each shown as a small clickable preview that opens the full editor. */
export function BoardGallery({ mapFilter, onEdit }: BoardGalleryProps) {
  const { data: boards, isLoading, isError } = useAnalysisBoards(mapFilter)
  const deleteBoard = useDeleteBoard()
  const canManage = useIsCoachOrManager()

  if (isLoading) {
    return <SectionLoading label="Ładowanie tablic…" />
  }

  if (isError) {
    return <SectionError message="Nie udało się pobrać tablic." />
  }

  if (boards?.length === 0) {
    return (
      <div className="w-full">
        <EmptyState
          title="Brak zapisanych tablic."
          description={`Tablica to radar mapy, na którym rysuje się ustawienia i ruchy. ${
            canManage ? 'Dodaj pierwszą przyciskiem „+ Nowa tablica”.' : 'Tworzy je trener lub manager.'
          }`}
        />
      </div>
    )
  }

  return (
    <div className="flex w-full flex-col gap-6">
      {groupByMap(boards ?? []).map(([mapName, group]) => (
        <section key={mapName} className="flex flex-col gap-2">
          <h3 className="text-sm font-semibold text-text-muted">{mapName}</h3>
          <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 md:grid-cols-4">
            {group.map((board) => (
              <div key={board.id} className="flex flex-col gap-1">
                <button
                  type="button"
                  onClick={() => onEdit(board)}
                  aria-label={`Otwórz tablicę: ${board.title}`}
                  className="overflow-hidden rounded-xl border border-surface-border hover:border-control-border"
                >
                  <BoardCanvas
                    backgroundSrc={board.backgroundImageUrl ?? `/maps/${board.mapName.toLowerCase()}.webp`}
                    strokes={JSON.parse(board.strokesJson) as Stroke[]}
                    className="block h-auto w-full"
                  />
                </button>
                <p className="truncate text-xs font-medium">{board.title}</p>
                <p className="text-xs text-text-subtle">
                  {dateFormatter.format(new Date(board.updatedAtUtc))}
                </p>
                {canManage && (
                  <button
                    type="button"
                    onClick={async () => {
                      if (
                        await confirmAction({
                          title: 'Usunąć tablicę?',
                          message: `Tablica „${board.title}” zniknie na stałe.`,
                        })
                      ) {
                        deleteBoard.mutate(board.id)
                      }
                    }}
                    disabled={deleteBoard.isPending}
                    className="min-h-11 self-start text-xs text-text-muted hover:text-danger-400 disabled:opacity-50"
                  >
                    Usuń
                  </button>
                )}
              </div>
            ))}
          </div>
        </section>
      ))}
    </div>
  )
}
