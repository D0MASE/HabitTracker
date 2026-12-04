import { useEffect, useRef } from 'react'
import { createPortal } from 'react-dom'
import { X } from 'lucide-react'

/**
 * Modal window used for create / edit / delete forms.
 * Rendered into document.body (portal), closes with Esc or a click on the dark background.
 */
export default function Modal({ title, icon: Icon, onClose, children, footer, size = 'md' }) {
  const panelRef = useRef(null)

  useEffect(() => {
    const onKeyDown = (event) => {
      if (event.key === 'Escape') onClose()
    }
    document.addEventListener('keydown', onKeyDown)
    document.body.classList.add('no-scroll')

    // Put the cursor into the first field of the form.
    panelRef.current?.querySelector('input, textarea, select, button.btn')?.focus()

    return () => {
      document.removeEventListener('keydown', onKeyDown)
      document.body.classList.remove('no-scroll')
    }
  }, [onClose])

  return createPortal(
    <div className="modal-backdrop" onMouseDown={(event) => event.target === event.currentTarget && onClose()}>
      <div className={`modal modal--${size}`} role="dialog" aria-modal="true" aria-labelledby="modal-title" ref={panelRef}>
        <div className="modal__header">
          <h2 id="modal-title">
            {Icon && <Icon size={22} aria-hidden="true" />}
            {title}
          </h2>
          <button type="button" className="icon-button" onClick={onClose} aria-label="Uždaryti">
            <X size={20} />
          </button>
        </div>
        <div className="modal__body">{children}</div>
        {footer && <div className="modal__footer">{footer}</div>}
      </div>
    </div>,
    document.body,
  )
}
