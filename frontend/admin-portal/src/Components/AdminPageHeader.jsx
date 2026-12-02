import './AdminPageHeader.css';

export default function AdminPageHeader({
  title,
  description,
  meta,
  children,
}) {
  const isTitleOnly = !description;

  return (
    <header
      className={`admin-page-header${
        isTitleOnly ? ' admin-page-header--title-only' : ''
      }`}
    >
      <div className="admin-page-header__content">
        <h1 className="admin-page-header__title">{title}</h1>
        {description && (
          <p className="admin-page-header__description">{description}</p>
        )}
      </div>

      {meta && <div className="admin-page-header__meta">{meta}</div>}
      {children && <div className="admin-page-header__actions">{children}</div>}
    </header>
  );
}
