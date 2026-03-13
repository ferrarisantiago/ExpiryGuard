type PlaceholderPageProps = {
  title: string
  eyebrow: string
  description: string
}

const readinessChecklist = [
  'Route is protected behind the shared auth guard.',
  'Navigation automatically reflects the signed-in role.',
  'Layout and page framing are ready for future business components.',
]

export function PlaceholderPage({ title, eyebrow, description }: PlaceholderPageProps) {
  return (
    <>
      <header className="topbar">
        <div>
          <span className="eyebrow">{eyebrow}</span>
          <h2 className="page-title">{title}</h2>
          <p className="page-copy">{description}</p>
        </div>

        <div className="status-chip">
          <span className="status-dot" aria-hidden="true" />
          Placeholder ready
        </div>
      </header>

      <section className="surface placeholder-body">
        <h3>What is already in place</h3>
        <ul className="placeholder-list">
          {readinessChecklist.map((item) => (
            <li key={item}>{item}</li>
          ))}
        </ul>
      </section>
    </>
  )
}
