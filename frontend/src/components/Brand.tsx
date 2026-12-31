import { Link } from 'react-router-dom'

export function Brand({ className = '' }: { className?: string }) {
  return (
    <Link to="/" className={`inline-flex items-center gap-2 text-2xl font-extrabold tracking-tight sm:text-3xl ${className}`}>
      <img src="/wecare.svg" width="36" height="36" alt="" />
      WeCare
    </Link>
  )
}
