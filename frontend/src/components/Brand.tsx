import { Link } from 'react-router-dom'

export function Brand() {
  return (
    <Link to="/" className="inline-flex items-center gap-2 text-2xl font-extrabold tracking-tight sm:text-3xl">
      <img src="/wecare.svg" width="36" height="36" alt="" />
      WeCare
    </Link>
  )
}
