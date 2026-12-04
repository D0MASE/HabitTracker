export default function PageHeader({ icon: Icon, title, subtitle, actions, children }) {
  return (
    <div className="page-header">
      <div>
        {children}
        <h1>
          {Icon && <Icon size={30} aria-hidden="true" className="page-header__icon" />}
          {title}
        </h1>
        {subtitle && <p className="muted">{subtitle}</p>}
      </div>
      {actions && <div className="page-header__actions">{actions}</div>}
    </div>
  )
}
