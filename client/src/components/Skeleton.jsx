// Grey placeholder cards with a moving shine while data is loading (see .skeleton in animations.css).
export default function Skeleton({ count = 3, height = 96 }) {
  return (
    <div className="card-grid" aria-busy="true" aria-label="Kraunama">
      {Array.from({ length: count }, (_, index) => (
        <div key={index} className="skeleton" style={{ height }} />
      ))}
    </div>
  )
}
