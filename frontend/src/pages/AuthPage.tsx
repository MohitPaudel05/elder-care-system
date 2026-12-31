import { useEffect, useRef, useState, type FormEvent } from 'react'
import { Eye, EyeOff } from 'lucide-react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { authenticate, authError, type Session } from '@/api/auth'
import { api } from '@/api/client'
import { Button } from '@/components/ui/button'
import { AccountLayout } from './AccountLayout'

const screens = {
  login: ['Welcome back', 'Sign in to your WeCare account.', 'Sign in'],
  register: ['Create family account', 'Use your own contact details to manage care for your parents.', 'Create account'],
  'forgot-password': ['Forgot your password?', 'Enter your account email to request a reset token.', 'Send reset token'],
  'reset-password': ['Reset your password', 'Enter the email and reset token from your WeCare message.', 'Reset password'],
}

const link = 'font-semibold text-primary hover:underline'
const input = 'mt-2 h-12 w-full rounded-xl border border-input px-3 font-normal text-base'
const rules = 'Use 8–128 characters with uppercase and lowercase letters, a number and a symbol.'

function Password({ create }: { create: boolean }) {
  const [shown, setShown] = useState(false)
  const label = create ? 'New password' : 'Password'
  return (
    <div>
      <label className="font-medium" htmlFor="password">{label}</label>
      <div className="relative">
        <input id="password" required name="password" type={shown ? 'text' : 'password'}
          autoComplete={create ? 'new-password' : 'current-password'} maxLength={128}
          minLength={create ? 8 : 1} aria-describedby={create ? 'rules' : undefined}
          className={input + ' pr-14'} />
        <button type="button" className="absolute right-0 bottom-0 grid size-12 place-items-center text-muted-foreground"
          aria-label={shown ? 'Hide password' : 'Show password'} onClick={() => setShown(!shown)}>
          {shown ? <EyeOff size={20} /> : <Eye size={20} />}
        </button>
      </div>
      {create && <p id="rules" className="mt-2 text-sm text-muted-foreground">{rules}</p>}
    </div>
  )
}

export function AuthPage({ mode, onSession }: {
  mode: keyof typeof screens; onSession: (session: Session) => void
}) {
  const [title, description, submitText] = screens[mode]
  const register = mode === 'register'
  const reset = mode === 'reset-password'
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const [sent, setSent] = useState('')
  const [done, setDone] = useState(false)
  const request = useRef<AbortController | null>(null)
  const navigate = useNavigate()
  const resetEmail = useLocation().state?.email ?? ''
  useEffect(() => () => request.current?.abort(), [])

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy) return
    const form = new FormData(event.currentTarget)
    const value = (name: string) => String(form.get(name) ?? '').trim()
    const email = value('email')
    const password = String(form.get('password') ?? '')
    if (register && !value('fullName')) return setError('Enter your full name.')
    if (reset && !value('token')) return setError('Paste the token from your email.')
    if (register || reset) {
      if (password.length < 8 || ![/[A-Z]/, /[a-z]/, /[0-9]/, /[^A-Za-z0-9]/].every(pattern => pattern.test(password)))
        return setError(rules)
      if (password !== form.get('confirm')) return setError('Passwords must match.')
    }
    setBusy(true)
    setError('')
    const controller = new AbortController()
    request.current = controller
    const { signal } = controller
    try {
      if (mode === 'forgot-password') {
        const response = await api.post('/auth/forgot-password', { email }, { signal })
        if (response.status !== 202) throw new Error('Unexpected response')
        setSent(email)
      } else if (reset) {
        const response = await api.post('/auth/reset-password', { email, token: value('token'), newPassword: password }, { signal })
        if (response.status !== 204) throw new Error('Unexpected response')
        setDone(true)
      } else {
        const credentials = { email, password }
        const session = await authenticate(register
          ? { ...credentials, fullName: value('fullName'), phoneNumber: value('phoneNumber') || null }
          : credentials, signal)
        if (signal.aborted) return
        onSession(session)
      }
    } catch (err) {
      if (!signal.aborted) setError(authError(err, mode))
    } finally {
      if (!signal.aborted) setBusy(false)
    }
  }

  if (done) return (
    <AccountLayout title="Password updated" description="Your previous sessions have ended. Sign in with your new password.">
      <Link className={link} to="/login" replace>Back to sign in</Link>
    </AccountLayout>
  )

  if (sent) return (
    <AccountLayout title="Check your email" description="If your account is eligible, you’ll receive a password reset token. Check your spam folder too.">
      <Button className="h-12 w-full rounded-xl" onClick={() => navigate('/reset-password', { state: { email: sent } })}>
        Enter reset token
      </Button>
      <button className={link + ' mt-5'} onClick={() => setSent('')}>Try another email</button>
    </AccountLayout>
  )

  return (
    <AccountLayout title={title} description={description}>
      <form className="grid gap-4" onSubmit={submit}>
        {register && <label className="font-medium">Full name
          <input className={input} name="fullName" autoComplete="name" required maxLength={100} />
        </label>}
        <label className="font-medium">Email address
          <input type="email" name="email" className={input} required maxLength={256}
            autoComplete="username" defaultValue={reset ? resetEmail : ''} />
        </label>
        {register && <label className="font-medium">Phone number (optional)
          <input className={input} type="tel" name="phoneNumber" autoComplete="tel" placeholder="+977…"
            pattern="\+[1-9][0-9]{7,14}" title="Include + and country code, then digits without spaces." />
        </label>}
        {reset && <label className="font-medium">Reset token
          <input className={input} name="token" required maxLength={2048} autoComplete="one-time-code" spellCheck={false} autoCapitalize="none" />
        </label>}
        {mode !== 'forgot-password' && <Password create={register || reset} />}
        {(register || reset) && <label className="font-medium">Confirm password
          <input className={input} type="password" name="confirm" autoComplete="new-password" required maxLength={128} />
        </label>}
        {mode === 'login' && <Link className={link + ' justify-self-end'} to="/forgot-password">Forgot password?</Link>}
        {error && <p role="alert" className="text-destructive">{error}</p>}
        <Button disabled={busy} className="mt-1 h-12 rounded-xl text-base">{busy ? 'Please wait…' : submitText}</Button>
      </form>
      <div className="mt-6 grid gap-3 text-center text-muted-foreground">
        {mode === 'login'
          ? <p>New to WeCare? <Link className={link} to="/register">Create family account</Link></p>
          : <Link className={link} to="/login">Back to sign in</Link>}
        {mode === 'forgot-password' && <Link className={link} to="/reset-password">I already have a token</Link>}
        {reset && <Link className={link} to="/forgot-password">Request a new token</Link>}
      </div>
    </AccountLayout>
  )
}
