import { useEffect, useState } from 'react'
import { Link, Navigate, Route, Routes } from 'react-router-dom'
import { useQueryClient } from '@tanstack/react-query'
import { homes, type Session } from '@/api/auth'
import { AuthPage } from '@/pages/AuthPage'
import { AccountPage } from '@/pages/AccountPage'
import { FamilyDashboard } from '@/pages/family/FamilyDashboard'
import { NurseDashboard } from '@/pages/nurse/NurseDashboard'
import { Button } from '@/components/ui/button'
import { Brand } from '@/components/Brand'
import { FoundationPreview } from '@/pages/FoundationPreview'
import { LandingPage } from '@/pages/LandingPage'

export default function App() {
  const [session, setSession] = useState<Session | null>(null)
  const cache = useQueryClient()
  useEffect(() => {
    if (!session) {
      cache.clear()
      return
    }
    const expire = () => {
      if (Date.now() >= session.expires) setSession(null)
    }
    const timer = window.setTimeout(expire, session.expires - Date.now())
    document.addEventListener('visibilitychange', expire)
    return () => {
      window.clearTimeout(timer)
      document.removeEventListener('visibilitychange', expire)
    }
  }, [session, cache])

  const home = session ? homes[session.user.role] : '/login'
  function account(path: string) {
    const verifying = path === '/verify-email'
    const settings = path === home + '/account'
    if (!session || (verifying ? session.user.emailConfirmed : !settings && path !== home))
      return <Navigate replace to={home} />
    const token = session.token
    const end = () => setSession(current => current?.token === token ? null : current)
    if (path === '/family') return <FamilyDashboard session={session} end={end} />
    if (path === '/nurse') return <NurseDashboard session={session} end={end} />
    return <AccountPage key={path} session={session} verifying={verifying}
      end={end}
      confirm={() => setSession(current => current?.token === token
        ? { ...current, user: { ...current.user, emailConfirmed: true } } : current)} />
  }
  return (
    <Routes>
      <Route path="/" element={<LandingPage signedIn={!!session} />} />
      {(['login', 'register', 'forgot-password', 'reset-password'] as const).map(mode =>
        <Route key={mode} path={'/' + mode} element={session
          ? <Navigate replace to={mode === 'register' && !session.user.emailConfirmed ? '/verify-email' : home} />
          : <AuthPage key={mode} mode={mode} onSession={setSession} />} />
      )}
      <Route path="/account" element={<Navigate replace to={home} />} />
      {['/verify-email', '/family/account', '/nurse/account', ...Object.values(homes)].map(path =>
        <Route key={path} path={path} element={account(path)} />
      )}
      <Route path="/preview" element={<FoundationPreview />} />
      <Route path="*" element={
        <main className="mx-auto grid max-w-lg justify-items-center gap-6 px-6 py-24">
          <Brand />
          <h1 className="text-2xl font-bold">Page not found</h1>
          <Button asChild><Link to="/">Back to WeCare</Link></Button>
        </main>
      } />
    </Routes>
  )
}
