import axios from 'axios'

export const api = axios.create({
  baseURL: '/api/v1',
  timeout: 15_000,
  headers: { Accept: 'application/json' },
})

export async function checkHealth(signal?: AbortSignal) {
  const result = await axios.get<string>('/health', { signal, timeout: 5000 })
  if (result.data !== 'Healthy') throw new Error('Unexpected health response')
  return result.data
}
