import { useSearchParams } from 'react-router-dom'
import { Modal } from '../../../components/Modal'
import type { MapName } from '../../../services/nadesApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { mapNames } from '../../nades/labels'
import { useAnalysisBoards } from '../hooks/useAnalysisBoards'
import { BoardEditor } from './BoardEditor'
import { BoardGallery } from './BoardGallery'

interface AnalysisBoardsSectionProps {
  /** Map picked on the Playbook page; undefined shows boards of every map. */
  mapName?: MapName
}

/** Saved analysis boards; the `board` query parameter (an id, or `new`) opens the editor. */
export function AnalysisBoardsSection({ mapName }: AnalysisBoardsSectionProps) {
  const canManage = useIsCoachOrManager()
  const [searchParams, setSearchParams] = useSearchParams()
  const openId = searchParams.get('board')
  const { data: allBoards } = useAnalysisBoards()
  const board = openId ? allBoards?.find((candidate) => candidate.id === openId) : undefined
  const isNew = openId === 'new' && canManage

  function setOpen(boardId: string | null) {
    const next = new URLSearchParams(searchParams)
    if (boardId) next.set('board', boardId)
    else next.delete('board')
    setSearchParams(next, { replace: boardId === null })
  }

  return (
    <>
      <BoardGallery mapFilter={mapName} onEdit={(picked) => setOpen(picked.id)} />

      {(board || isNew) && (
        <Modal title={board?.title ?? 'Nowa tablica'} onClose={() => setOpen(null)} wide>
          <BoardEditor
            key={board?.id ?? 'new'}
            board={board}
            defaultMapName={board?.mapName ?? mapName ?? mapNames[0]}
            onClose={() => setOpen(null)}
          />
        </Modal>
      )}
    </>
  )
}
