import { useState, type FormEvent } from 'react'
import { isAxiosError } from 'axios'
import { useQueryClient } from '@tanstack/react-query'
import { Button } from '@/components/ui/button'
import { formatDate, useRequest, type Visit } from '../dashboard/data'
import { completion, measures, visitsPath } from './visits'

export function RecordVisit({ visit, today, saved }: { visit: Visit; today: string; saved: () => void }) {
  const [flag, setFlag] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [blocked, block] = useState(false)
  const request = useRequest()
  const cache = useQueryClient()

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy || blocked) return
    const form = new FormData(event.currentTarget)
    const body = completion(visit.scheduledDate, form)
    if (!body.vitals && !body.generalCondition && !body.observations && !body.requiresAttention)
      return setError('Enter a reading, condition, note or concern before saving.')
    if (body.requiresAttention && !body.attentionDetails) return setError('Describe the concern for the family.')
    if (form.get('bloodSugarContext') && !form.get('bloodSugar')) return setError('Enter blood sugar or clear its context.')
    if (body.visitedAt && Date.parse(body.visitedAt) > Date.now()) return setError('Visit time cannot be in the future.')
    setBusy(true)
    setError('')
    const key = ['nurse', visitsPath(visit.scheduledDate)]
    try {
      const result = await request<Visit>('/visits/' + visit.id + '/complete', undefined, body)
      if (result.id !== visit.id || result.status !== 'Completed') throw new Error('Unconfirmed completion')
      await cache.cancelQueries({ queryKey: key })
      cache.setQueryData<Visit[]>(key, rows => rows?.map(row => row.id === result.id ? result : row))
      saved()
    } catch (err) {
      const status = isAxiosError(err) ? err.response?.status : undefined
      if (status === 400) setError('Check the readings and visit time. The time must be on the scheduled day in Nepal.')
      else {
        block(true)
        setError(status === 409 ? 'This visit is no longer scheduled. Close this form to see the updated list.'
          : status === 403 || status === 404 ? 'This visit is no longer available to you.'
          : 'Could not confirm the save. Close this form and check the schedule before trying again.')
        void cache.invalidateQueries({ queryKey: ['nurse'] })
      }
    } finally {
      setBusy(false)
    }
  }

  return <form onSubmit={submit} aria-busy={busy} className="nd-form">
    <p>{formatDate(visit.scheduledDate)} · Nepal time</p>
    <fieldset disabled={busy || blocked} className="grid gap-4">
      <label>Visit time<input name="time" type="time" required={visit.scheduledDate !== today} />
        {visit.scheduledDate === today && <small>Leave blank to use the time you save.</small>}</label>
      <h3>Measurements</h3>
      <div className="grid grid-cols-2 gap-3">
        {measures.map(([key, label, unit, min, max, step]) => <label key={key}>{label} <small>{unit}</small>
          <input name={key} type="number" inputMode={step === 1 ? 'numeric' : 'decimal'} min={min} max={max} step={step} />
        </label>)}
        <label>Sugar context<select name="bloodSugarContext">
          <option value="">Unspecified</option><option>Fasting</option>
          <option value="PostPrandial">After a meal</option><option>Random</option>
        </select></label>
      </div>
      <label>General condition<input name="generalCondition" maxLength={500} /></label>
      <label>Observations and notes<textarea name="observations" maxLength={2000} /></label>
      <label className="flex items-center gap-3"><input type="checkbox" name="flag" checked={flag}
        onChange={e => setFlag(e.target.checked)} />Flag for attention</label>
      {flag && <label>Reason for flagging<textarea name="attentionDetails" required maxLength={1000} /></label>}
      <p>Check your entries before saving. Completed visits cannot be edited here.</p>
      <Button>{busy ? 'Saving…' : 'Complete visit'}</Button>
    </fieldset>
    {error && <p role="alert" className="mt-3 text-destructive">{error}</p>}
  </form>
}
