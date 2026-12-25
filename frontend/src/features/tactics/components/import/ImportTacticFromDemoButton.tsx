import { useCallback, useState } from 'react'
import { Button } from '../../../../components/ui/Button'
import { Modal } from '../../../../components/Modal'
import { DemoImportWizard } from './DemoImportWizard'

interface ImportTacticFromDemoButtonProps {
  /** Called with the imported tactic's id, e.g. to open it in the editor. */
  onImported: (tacticId: string) => void
}

/** "Importuj z demki" button opening the import wizard in a wide modal. */
export function ImportTacticFromDemoButton({ onImported }: ImportTacticFromDemoButtonProps) {
  const [isOpen, setIsOpen] = useState(false)
  const close = useCallback(() => setIsOpen(false), [])

  return (
    <>
      <Button variant="secondary" onClick={() => setIsOpen(true)}>
        Importuj z demki
      </Button>

      {isOpen && (
        <Modal title="Import taktyki z demki" onClose={close} wide>
          <DemoImportWizard
            onImported={(tacticId) => {
              close()
              onImported(tacticId)
            }}
          />
        </Modal>
      )}
    </>
  )
}
