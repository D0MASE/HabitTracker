import { FolderGit2, Heart } from 'lucide-react'

const YEAR = new Date().getFullYear()

export default function Footer() {
  return (
    <footer className="site-footer">
      <div className="container site-footer__inner">
        <p>
          © {YEAR} Self Improvement Tracker · KTU T120B165
        </p>
        <p className="site-footer__links">
          <span><Heart size={16} aria-hidden="true" /> Mažais žingsniais į didelius tikslus</span>
          <a href="https://github.com/D0MASE/HabitTracker" target="_blank" rel="noreferrer">
            <FolderGit2 size={16} aria-hidden="true" /> GitHub
          </a>
        </p>
      </div>
    </footer>
  )
}
