import { useState } from 'react'
import { confirmAction } from '../../../components/confirmAction'
import { Modal } from '../../../components/Modal'
import { Button } from '../../../components/ui/Button'
import type { NadeEntry } from '../../../services/nadesApi'
import { useDeleteNadeVideo } from '../hooks/useNades'
import { NadeVideoForm } from './NadeVideoForm'

/** Buttons that add, replace and remove the film of a grenade; shown to those who may edit it. */
export function NadeVideoActions({ nade }: { nade: NadeEntry }) {
  const [isOpen, setIsOpen] = useState(false)
  const deleteVideo = useDeleteNadeVideo()

  async function handleDelete() {
    const confirmed = await confirmAction({
      title: 'Usunąć film?',
      message: `Film granatu „${nade.title}” zniknie na stałe. Sam wpis zostanie.`,
    })
    if (confirmed) deleteVideo.mutate(nade.id)
  }

  return (
    <>
      <Button variant="ghost" size="sm" onClick={() => setIsOpen(true)}>
        {nade.videoId ? 'Zmień film' : 'Dodaj film'}
      </Button>
      {nade.videoId && (
        <Button variant="ghost" size="sm" disabled={deleteVideo.isPending} onClick={handleDelete}>
          Usuń film
        </Button>
      )}
      {deleteVideo.isError && (
        <p role="alert" className="w-full text-right text-sm text-danger-400">
          Nie udało się usunąć filmu.
        </p>
      )}
      {isOpen && (
        <Modal title={`Film: ${nade.title}`} onClose={() => setIsOpen(false)}>
          <NadeVideoForm nadeId={nade.id} onDone={() => setIsOpen(false)} />
        </Modal>
      )}
    </>
  )
}
