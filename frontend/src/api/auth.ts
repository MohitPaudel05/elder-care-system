import { isAxiosError } from 'axios'
import { api } from './client'

export const homes = { Family: '/family', Nurse: '/nurse', Admin: '/admin' } as const
export type Role = keyof typeof homes
type Profile = { fullName: string; email: string; role: Role; emailConfirmed: boolean }
type Ticket = { accessToken: string; expiresAt: string }
export type Session = { user: Profile; token: string; expires: number }
type Credentials = { email: string; password: string }
type Registration = Credentials & { fullName: string; phoneNumber: string | null }

export function authorized(token: string) {
  return { headers: { Authorization: 'Bearer ' + token } }
}

export async function authenticate(input: Credentials | Registration, signal: AbortSignal): Promise<Session> {
  const endpoint = 'fullName' in input ? 'register' : 'login'
  const { data } = await api.post<Ticket>('/auth/' + endpoint, input, { signal })
  const expires = Date.parse(data?.expiresAt)
  if (typeof data?.accessToken !== 'string' || !data.accessToken || !(expires > Date.now()))
    throw new Error('Invalid sign-in response')

  const { data: user } = await api.get<Profile>('/auth/me', { ...authorized(data.accessToken), signal })
  if (!Object.hasOwn(homes, user?.role) || typeof user.emailConfirmed !== 'boolean'
    || typeof user.fullName !== 'string' || typeof user.email !== 'string')
    throw new Error('Invalid profile')
  return { user, token: data.accessToken, expires }
}

export function authError(error: unknown, action: string) {
  if (!isAxiosError(error)) return 'Could not confirm your account. Please sign in again.'
  const status = error.response?.status
  if (!status || status >= 500) return 'WeCare is unavailable right now. Please try again shortly.'
  if (status === 429) return 'Too many requests. Wait a few minutes and try again.'
  if (status === 401) return action === 'login'
    ? 'Check your email and password. After repeated attempts, wait a few minutes before trying again.'
    : 'Your session has ended. Please sign in again.'
  if (status === 409 && action === 'register') return 'This email or phone number is already in use.'
  if (status === 400 && action === 'verify-email') return 'The token is invalid, expired or already used. Request a new one.'
  if (status === 400 && action === 'reset-password') return 'Check the email, reset token and password. Request a new token if yours expired.'
  if (status === 403) return 'Your account does not have access. Contact your administrator.'
  return 'Check your details and try again.'
}
