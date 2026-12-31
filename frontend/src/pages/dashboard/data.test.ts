import { expect, it } from 'vitest'
import { age, dayKey, pressure, upcoming, type Reading, type Visit } from './data'

it('changes the dashboard date at midnight in Nepal', () => {
  expect(dayKey(new Date('2026-12-31T18:14:59Z'))).toBe('2026-12-31')
  expect(dayKey(new Date('2026-12-31T18:15:00Z'))).toBe('2027-01-01')
})

it('counts only full years', () => {
  expect(age('1950-03-03', '2026-03-02')).toBe(75)
  expect(age('1950-03-03', '2026-03-03')).toBe(76)
})

it('distinguishes missing readings from partial readings', () => {
  expect(pressure({} as Reading)).toBeNull()
  expect(pressure({ diastolicBp: 78 } as Reading)).toBe('–/78')
  expect(pressure({ systolicBp: 124 } as Reading)).toBe('124/–')
})

it('orders upcoming visits including today, excluding cancelled and overdue visits', () => {
  const visits = [
    { status: 'Scheduled', scheduledDate: '2027-01-02' },
    { status: 'Cancelled', scheduledDate: '2027-01-01' },
    { status: 'Scheduled', scheduledDate: '2027-01-01' },
    { status: 'Scheduled', scheduledDate: '2026-12-31' },
  ] as Visit[]
  expect(upcoming(visits, '2027-01-01')).toEqual([visits[2], visits[0]])
})
