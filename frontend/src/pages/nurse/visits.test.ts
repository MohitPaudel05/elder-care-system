import { expect, it } from 'vitest'
import type { Visit } from '../dashboard/data'
import { completion, progress, week } from './visits'

it('keeps Monday and Sunday together across the new year', () => {
  expect(week('2027-01-03')).toEqual(['2026-12-28', '2026-12-29', '2026-12-30', '2026-12-31',
    '2027-01-01', '2027-01-02', '2027-01-03'])
})

it('excludes cancelled visits from daily progress', () => {
  const rows = ['Scheduled', 'Completed', 'Missed', 'Cancelled'].map(status => ({ status })) as Visit[]
  expect(progress(rows)).toEqual({ total: 3, done: 1 })
  expect(progress([])).toEqual({ total: 0, done: 0 })
})

it('submits only recorded measurements and keeps Nepal time independent of browser locale', () => {
  const form = new FormData()
  form.set('time', '00:15')
  form.set('bloodSugar', '105.5')
  form.set('bloodSugarContext', 'PostPrandial')
  form.set('heartRate', '')
  form.set('weightKg', '61.2')
  const result = completion('2027-01-01', form)
  expect(new Date(result.visitedAt!).toISOString()).toEqual('2026-12-31T18:30:00.000Z')
  expect(result.vitals).toEqual({ bloodSugar: 105.5, bloodSugarContext: 'PostPrandial', weightKg: 61.2 })
})

it('omits empty vitals and discarded flag details on a notes-only visit', () => {
  const form = new FormData()
  form.set('observations', '  Sample observation  ')
  form.set('attentionDetails', 'discarded')
  expect(completion('2026-12-30', form)).toEqual({ visitedAt: null, observations: 'Sample observation',
    generalCondition: null, requiresAttention: false, attentionDetails: null, vitals: null })
})
