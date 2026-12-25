import { ConfirmDialog } from './ConfirmDialog'
import { useConfirmStore } from './confirmAction'

/** Renders the dialog requested through `confirmAction`. */
export function ConfirmHost() {
  const request = useConfirmStore((state) => state.request)
  if (!request) return null

  function answer(confirmed: boolean) {
    useConfirmStore.setState({ request: null })
    request?.resolve(confirmed)
  }

  return (
    <ConfirmDialog
      title={request.title}
      message={request.message}
      confirmLabel={request.confirmLabel ?? 'Usuń'}
      onConfirm={() => answer(true)}
      onCancel={() => answer(false)}
    />
  )
}
