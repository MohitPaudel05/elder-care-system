import { afterEach, expect, it, vi } from 'vitest'
import { authenticate } from './auth'
import { api } from './client'

afterEach(() => vi.restoreAllMocks())

const credentials = { email: 'test@example.test', password: 'example' }
const signal = new AbortController().signal

it.each(['invalid', new Date(0).toISOString()])('rejects unusable expiry %s before loading a profile', async expiresAt => {
  vi.spyOn(api, 'post').mockResolvedValue({ data: { accessToken: 'example', expiresAt } })
  const get = vi.spyOn(api, 'get')
  await expect(authenticate(credentials, signal)).rejects.toThrow('Invalid sign-in response')
  expect(get).not.toHaveBeenCalled()
})

it.each(['unknown', 'constructor', '__proto__'])('rejects unsupported role %s', async role => {
  vi.spyOn(api, 'post').mockResolvedValue({
    data: { accessToken: 'example', expiresAt: new Date(Date.now() + 60000).toISOString() },
  })
  vi.spyOn(api, 'get').mockResolvedValue({
    data: { role, email: credentials.email, fullName: 'Test User', emailConfirmed: true },
  })
  await expect(authenticate(credentials, signal)).rejects.toThrow('Invalid profile')
})
