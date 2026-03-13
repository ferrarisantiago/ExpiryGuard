import { Link } from 'react-router-dom'

type NotFoundPageProps = {
  title: string
  message: string
}

export function NotFoundPage({ title, message }: NotFoundPageProps) {
  return (
    <main className="auth-shell">
      <section className="surface" style={{ width: 'min(560px, 100%)', textAlign: 'center' }}>
        <span className="eyebrow">Navigation</span>
        <h2 className="page-title">{title}</h2>
        <p className="page-copy" style={{ margin: '16px auto 24px' }}>
          {message}
        </p>
        <Link to="/" className="button-primary" style={{ textDecoration: 'none' }}>
          Return to dashboard
        </Link>
      </section>
    </main>
  )
}
