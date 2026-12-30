import axios from 'axios'
import { afterEach, expect, it, vi } from 'vitest'
import { api, checkHealth } from './client'

afterEach(() => vi.restoreAllMocks())

it('uses the backend route prefix for API requests', () => {
  expect(api.getUri({ url: '/auth/me' })).toBe('/api/v1/auth/me')
})

it('checks health outside the versioned API', async () => {
  const get = vi.spyOn(axios, 'get').mockResolvedValue({ data: 'Healthy' })
  await expect(checkHealth()).resolves.toBe('Healthy')
  expect(get).toHaveBeenCalledWith('/health', expect.any(Object))
})

it('does not mistake an HTML fallback for a healthy backend', async () => {
  vi.spyOn(axios, 'get').mockResolvedValue({ data: '<html></html>' })
  await expect(checkHealth()).rejects.toThrow('Unexpected health response')
})
