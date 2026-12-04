import { useState } from 'react'
import { Trash2 } from 'lucide-react'
import Modal from './Modal'

/** "Are you sure?" modal for delete actions. onConfirm may be async; the button shows progress. */
export default function ConfirmDialog({ title, message, confirmLabel = 'Ištrinti', onConfirm, onClose }) {
  const [busy, setBusy] = useState(false)

  const confirm = async () => {
    setBusy(true)
    try {
      await onConfirm()
      onClose()
    } catch {
      setBusy(false)
    }
  }

  return (
    <Modal
      title={title}
      icon={Trash2}
      onClose={onClose}
      size="sm"
      footer={
        <>
          <button type="button" className="btn btn--ghost" onClick={onClose} disabled={busy}>Atšaukti</button>
          <button type="button" className="btn btn--danger" onClick={confirm} disabled={busy}>
            {busy ? 'Trinama...' : confirmLabel}
          </button>
        </>
      }
    >
      <p>{message}</p>
    </Modal>
  )
}
