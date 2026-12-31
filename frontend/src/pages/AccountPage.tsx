import { useState, type FormEvent } from 'react'
import { isAxiosError } from 'axios'
import { Link } from 'react-router-dom'
import { BadgeCheck, Mail } from 'lucide-react'
import { authError, authorized, homes, type Session } from '@/api/auth'
import { api } from '@/api/client'
import { Button } from '@/components/ui/button'
import { AccountLayout } from './AccountLayout'

export function AccountPage({ session, verifying, end, confirm }: {
  session: Session; verifying: boolean; end: () => void; confirm: () => void
}) {
  const { user, token } = session
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  async function run(action: 'logout' | 'verify-email' | 'resend-verification-email', code?: string) {
    if (busy) return
    setBusy(true)
    setNotice('')
    setError('')
    try {
      const response = await api.post('/auth/' + action, code ? { token: code } : null, authorized(token))
      if (response.status !== (action === 'resend-verification-email' ? 202 : 204))
        throw new Error('Unexpected response')
      if (action === 'verify-email') confirm()
      else if (action === 'resend-verification-email') setNotice('Verification requested. Check your inbox and spam folder.')
    } catch (err) {
      if (isAxiosError(err) && err.response?.status === 401) end()
      else if (action === 'logout') {
        window.alert('Signed out here. We could not confirm sign-out on other devices.')
      } else setError(authError(err, action))
    } finally {
      if (action === 'logout') end()
      setBusy(false)
    }
  }

  function verify(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const code = String(new FormData(event.currentTarget).get('token') ?? '').trim()
    if (!code) return setError('Paste the verification token from your email.')
    void run('verify-email', code)
  }

  return (
    <AccountLayout title={verifying ? 'Verify your email' : user.role + ' account'}
      description={verifying ? 'Paste the token sent to your email to enable email alerts.' : 'Welcome, ' + user.fullName}>
      <p className="mb-5 flex items-center gap-3 rounded-xl bg-secondary p-4 text-secondary-foreground">
        {user.emailConfirmed ? <BadgeCheck className="shrink-0" /> : <Mail className="shrink-0" />}
        <span className="min-w-0 break-all">{user.email}{user.emailConfirmed && <strong className="block text-sm">Email verified</strong>}</span>
      </p>
      {verifying ? (
        <form className="grid gap-4" onSubmit={verify}>
          <label className="font-medium">Verification token
            <input className="mt-2 h-12 w-full rounded-xl border border-input px-3 font-normal"
              name="token" required maxLength={2048} autoComplete="one-time-code" autoCapitalize="none" spellCheck={false} />
          </label>
          <Button disabled={busy} className="h-12 rounded-xl text-base">Verify email</Button>
          <Button type="button" disabled={busy} variant="outline" className="h-12 rounded-xl"
            onClick={() => run('resend-verification-email')}>Resend token</Button>
          <Link className="text-center font-medium text-primary" to={homes[user.role]}>Back to account</Link>
        </form>
      ) : !user.emailConfirmed && (
        <Button asChild className="h-12 w-full rounded-xl"><Link to="/verify-email">Verify email</Link></Button>
      )}
      {notice && <p role="status" className="mt-4 text-success">{notice}</p>}
      {!verifying && user.role !== 'Admin' && <Link className="mt-4 block text-center text-primary" to={homes[user.role]}>Back to dashboard</Link>}
      {error && <p role="alert" className="mt-4 text-destructive">{error}</p>}
      <Button disabled={busy} variant="ghost" className="mt-5 h-11 w-full" onClick={() => run('logout')}>
        Sign out on all devices
      </Button>
    </AccountLayout>
  )
}
