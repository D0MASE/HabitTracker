import { ChevronLeft, ChevronRight } from 'lucide-react'

export default function Pagination({ page, totalPages, totalCount, onChange }) {
  if (!totalCount) return null

  return (
    <nav className="pagination" aria-label="Puslapiai">
      <button type="button" className="btn btn--ghost" disabled={page <= 1} onClick={() => onChange(page - 1)}>
        <ChevronLeft size={18} /> Atgal
      </button>
      <span>
        {page} / {Math.max(totalPages, 1)} <small>({totalCount} įr.)</small>
      </span>
      <button type="button" className="btn btn--ghost" disabled={page >= totalPages} onClick={() => onChange(page + 1)}>
        Pirmyn <ChevronRight size={18} />
      </button>
    </nav>
  )
}
