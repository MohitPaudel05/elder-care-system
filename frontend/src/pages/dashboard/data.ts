import { createContext, useContext } from 'react'
import { useQuery } from '@tanstack/react-query'
import { isAxiosError } from 'axios'
import { authorized, type Session } from '@/api/auth'
import { api } from '@/api/client'

export type Parent = {
  id: string; fullName: string; relation: string | null; dateOfBirth: string; gender: string
  address: string; bloodGroup: string | null; medicalConditions: string | null
  allergies: string | null; medications: string | null; isPrimary: boolean
}
export type Reading = {
  recordedAt: string; systolicBp: number | null; diastolicBp: number | null; heartRate: number | null
  bloodSugar: number | null; bloodSugarContext: string | null; spO2: number | null
  temperatureCelsius: number | null; weightKg: number | null
}
export type Visit = {
  id: string; elderlyId: string; nurseName: string; scheduledDate: string; visitedAt: string | null; elderlyName: string
  status: 'Scheduled' | 'Completed' | 'Missed' | 'Cancelled'; requiresAttention: boolean
  generalCondition: string | null; observations: string | null; attentionDetails: string | null
  vitals: Reading | null
}
export type Page<T> = { items: T[]; totalCount: number }
export type Alert = { id: string; visitId: string; eventType: string; createdAt: string; readAt: string | null }
export type DashboardProps = { session: Session; end: () => void }
export const DashboardContext = createContext<DashboardProps | null>(null)

export function useRequest() {
  const { session, end } = useContext(DashboardContext)!
  return async function request<T>(path: string, signal?: AbortSignal, body?: object): Promise<T> {
    try {
      const response = await api.request<T>({ url: path, signal, ...authorized(session.token),
        method: body ? 'POST' : 'GET', data: body })
      if (typeof response.data === 'string' && response.status !== 204) throw new Error('Unexpected response')
      return response.data
    } catch (error) {
      if (isAxiosError(error) && error.response?.status === 401) end()
      throw error
    }
  }
}

export function useData<T>(path: string, refetchInterval?: number) {
  const request = useRequest()
  const { session } = useContext(DashboardContext)!
  return useQuery({
    queryKey: [session.user.role.toLowerCase(), path],
    refetchInterval,
    queryFn: ({ signal }) => request<T>(path, signal),
  })
}

export function useParents() {
  const request = useRequest()
  return useQuery({
    queryKey: ['family', 'parents'],
    queryFn: async ({ signal }) => {
      const parents: Parent[] = []
      for (let page = 1; ; page++) {
        const result = await request<Page<Parent>>('/elderly?pageSize=100&page=' + page, signal)
        parents.push(...result.items)
        if (!result.items.length || parents.length >= result.totalCount) return parents
      }
    },
  })
}

export function formatDate(value: string, options: Intl.DateTimeFormatOptions = { dateStyle: 'long' }) {
  return new Date(value).toLocaleString('en-GB', { timeZone: 'Asia/Kathmandu', ...options })
}
export function dayKey(date: Date) {
  return date.toLocaleDateString('sv-SE', { timeZone: 'Asia/Kathmandu' })
}
export function age(birth: string, today: string) {
  return Number(today.slice(0, 4)) - Number(birth.slice(0, 4)) - Number(today.slice(5) < birth.slice(5))
}
export function upcoming(visits: Visit[], today: string) {
  return visits.filter(v => v.status === 'Scheduled' && v.scheduledDate >= today)
    .sort((a, b) => a.scheduledDate.localeCompare(b.scheduledDate))
}
export function initials(name: string) {
  return name.trim().split(/\s+/).slice(0, 2).map(word => word[0]).join('').toUpperCase()
}
export function pressure(v: Reading) {
  return v.systolicBp == null && v.diastolicBp == null ? null : (v.systolicBp ?? '–') + '/' + (v.diastolicBp ?? '–')
}
