import type { Parent, Visit } from '../dashboard/data'

export type Assignment = { id: string; elderlyId: string; elderlyName: string; recurringDays: string[] }
export type Home = Omit<Parent, 'id' | 'gender' | 'relation' | 'isPrimary'> & {
  elderlyId: string; notes: string | null; recurringDays: string[]
  emergencyContacts: { id: string; name: string; relationship: string; phoneNumber: string }[]
}

export function offset(day: string, days: number) {
  const date = new Date(day)
  date.setUTCDate(date.getUTCDate() + days)
  return date.toISOString().slice(0, 10)
}

export function week(day: string) {
  const monday = offset(day, -((new Date(day).getUTCDay() + 6) % 7))
  return Array.from({ length: 7 }, (_, i) => offset(monday, i))
}

export function progress(rows: Visit[]) {
  const total = rows.filter(v => v.status !== 'Cancelled').length
  const done = rows.filter(v => v.status === 'Completed').length
  return { total, done }
}

export function visitsPath(day: string) {
  return '/nurse/visits?fromDate=' + day + '&toDate=' + day
}

// Match HealthVitalsDtoValidator input limits. These are not clinical thresholds.
export const measures = [
  ['systolicBp', 'Systolic', 'mmHg', 40, 300, 1],
  ['diastolicBp', 'Diastolic', 'mmHg', 30, 200, 1],
  ['heartRate', 'Heart rate', 'bpm', 30, 250, 1],
  ['spO2', 'Oxygen', '%', 50, 100, 1],
  ['temperatureCelsius', 'Temperature', '°C', 30, 45, 'any'],
  ['weightKg', 'Weight', 'kg', 20, 300, 'any'],
  ['bloodSugar', 'Blood sugar', 'mg/dL', 20, 1000, 'any'],
] as const

export function completion(day: string, form: FormData) {
  const text = (key: string) => String(form.get(key) ?? '').trim() || null
  const values = measures.flatMap(([key]) => text(key) ? [[key, Number(text(key))]] : [])
  const bloodSugarContext = text('bloodSugarContext')
  const time = text('time')
  return {
    visitedAt: time ? day + 'T' + time + ':00+05:45' : null,
    generalCondition: text('generalCondition'),
    observations: text('observations'),
    requiresAttention: form.has('flag'),
    attentionDetails: form.has('flag') ? text('attentionDetails') : null,
    vitals: values.length ? { ...Object.fromEntries(values), bloodSugarContext } : null,
  }
}
