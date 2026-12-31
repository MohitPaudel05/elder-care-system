import { useState, type FormEvent, type ReactNode } from 'react'
import { useMutation, useQueryClient, type UseQueryResult } from '@tanstack/react-query'
import { ArrowRight, CalendarDays, UserRound } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { formatDate, pressure, useData, useRequest, type Alert, type Page, type Parent, type Reading, type Visit } from './data'

export function Result<T>({ query, children }: { query: UseQueryResult<T>; children: (value: T) => ReactNode }) {
  if (query.isError) return <div role="alert">Could not load this information. <button className="fd-link" onClick={() => query.refetch()}>Retry</button></div>
  if (query.isPending) return <p role="status">Loading…</p>
  return children(query.data)
}

function Fields({ values }: { values: Record<string, string | null> }) {
  return <dl className="fd-fields">{Object.entries(values).map(([name, value]) =>
    <div key={name}><dt>{name}</dt><dd>{value || 'Not recorded'}</dd></div>)}</dl>
}

export function Profile({ parent }: { parent: Parent }) {
  return <section className="fd-card"><h2>Parent profile</h2>
    <Fields values={{ 'Date of birth': formatDate(parent.dateOfBirth), Gender: parent.gender, Address: parent.address,
      'Blood group': parent.bloodGroup, 'Medical conditions': parent.medicalConditions, Allergies: parent.allergies,
      Medications: parent.medications, Access: parent.isPrimary ? 'Primary family member' : 'Shared access' }} />
  </section>
}

export function AddParent({ added }: { added: (parent: Parent) => void }) {
  const request = useRequest()
  const create = useMutation({ mutationFn: (body: object) => request<Parent>('/elderly', undefined, body) })
  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const data = new FormData(event.currentTarget)
    const body = Object.fromEntries([...data].map(([key, value]) => [key, String(value).trim() || null]))
    create.mutate(body, { onSuccess: added })
  }
  return <section className="fd-card"><h2>Add a parent</h2>
    <form onSubmit={submit} className="fd-form">
      <label>Full name<input name="fullName" maxLength={100} required pattern=".*\S.*" /></label>
      <label>Relationship<input name="relation" maxLength={50} required placeholder="Mother, father…" pattern=".*\S.*" /></label>
      <label>Date of birth<input name="dateOfBirth" type="date" max={new Date().toISOString().slice(0, 10)} required /></label>
      <label>Gender<select name="gender" required defaultValue=""><option value="">Select</option>
        <option>Female</option><option>Male</option><option>Other</option></select></label>
      <label>Home address<input name="address" required maxLength={300} pattern=".*\S.*" /></label>
      <label>Blood group (optional)<select name="bloodGroup"><option value="">Unknown</option>
        {['A+', 'A-', 'B+', 'B-', 'AB+', 'AB-', 'O+', 'O-'].map(g => <option key={g}>{g}</option>)}</select></label>
      <label>Medical conditions (optional)<textarea name="medicalConditions" maxLength={2000} /></label>
      <label>Allergies (optional)<textarea name="allergies" maxLength={1000} /></label>
      <label>Medications (optional)<textarea name="medications" maxLength={2000} /></label>
      {create.isError && <p role="alert">Unable to add this parent. Check the details and try again.</p>}
      <Button disabled={create.isPending} className="self-end">Save parent</Button>
    </form>
  </section>
}

function Measurements({ reading: r }: { reading: Reading }) {
  const unit = (v: number | string | null, suffix: string) => v == null ? null : v + ' ' + suffix
  return <Fields values={{ 'Blood pressure': unit(pressure(r), 'mmHg'), 'Heart rate': unit(r.heartRate, 'bpm'),
    'Blood sugar': unit(r.bloodSugar, 'mg/dL ' + (r.bloodSugarContext ?? '')), Oxygen: unit(r.spO2, '%'),
    Temperature: unit(r.temperatureCelsius, '°C'), Weight: unit(r.weightKg, 'kg') }} />
}

export function Records({ readings }: { readings: Reading[] }) {
  return <section className="fd-card"><h2>Health records</h2>
    {!readings.length && <p>No measurements recorded yet.</p>}
    {readings.map((r, i) => <details key={i} open={i === 0}>
      <summary>{formatDate(r.recordedAt, { dateStyle: 'long', timeStyle: 'short' })}</summary>
      <Measurements reading={r} />
    </details>)}
    {readings.length === 100 && <p>Showing the latest 100 records. Open visit history for older visits.</p>}
  </section>
}

function VisitDetails({ visit }: { visit: Visit }) {
  return <div className="fd-detail">
    <h3>{visit.elderlyName} · {formatDate(visit.scheduledDate)} · {visit.status}</h3>
    <p>Nurse: {visit.nurseName}</p>
    {visit.visitedAt && <p>Visited {formatDate(visit.visitedAt, { dateStyle: 'long', timeStyle: 'short' })}</p>}
    {visit.requiresAttention && <strong className="text-warning">Flagged for attention</strong>}
    {visit.attentionDetails && <p>{visit.attentionDetails}</p>}
    {visit.generalCondition && <p>General condition: {visit.generalCondition}</p>}
    {visit.observations && <p>Observations: {visit.observations}</p>}
    {visit.vitals && <Measurements reading={visit.vitals} />}
  </div>
}

export function VisitList({ visits }: { visits: Visit[] }) {
  if (!visits.length) return <p>No visits to show.</p>
  return <div className="fd-visits">
    <div className="fd-columns fd-head"><span>Date</span><span>Nurse</span><span>Status</span></div>
    {visits.map(v => <details key={v.id}>
      <summary className="fd-columns">
        <span><CalendarDays />{formatDate(v.scheduledDate)}</span><span><UserRound />{v.nurseName}</span>
        <span className={'fd-status ' + v.status}>{v.status}{v.requiresAttention && ' · Flagged'}</span>
        <span className="fd-link"><span className="fd-view">View details</span><span className="fd-hide">Hide details</span><ArrowRight /></span>
      </summary>
      <VisitDetails visit={v} />
    </details>)}
  </div>
}

export function History({ path }: { path: string }) {
  const [page, setPage] = useState(1)
  const query = useData<Visit[]>(path + '/visits?pageSize=10&page=' + page)
  return <section className="fd-card"><h2>Visit history</h2>
    <Result query={query}>{visits => <VisitList visits={visits} />}</Result>
    <Pager page={page} change={setPage} more={query.data?.length === 10} />
  </section>
}

function Pager({ page, change, more }: { page: number; change: (n: number) => void; more: boolean }) {
  return <div className="fd-row mt-4">
    <Button variant="outline" disabled={page === 1} onClick={() => change(page - 1)}>Previous</Button>
    Page {page}
    <Button variant="outline" disabled={!more} onClick={() => change(page + 1)}>Next</Button>
  </div>
}

export function Members({ path }: { path: string }) {
  const query = useData<{ userId: string; name: string; relation: string; isPrimary: boolean }[]>(path + '/family')
  return <section className="fd-card"><h2>Family access</h2>
    <Result query={query}>{members => members.map(m =>
      <p key={m.userId}>{m.name} · {m.relation}{m.isPrimary && ' · Primary'}</p>)}</Result>
  </section>
}

function AlertDetails({ id }: { id: string }) {
  const query = useData<Visit>('/visits/' + id)
  return <Result query={query}>{visit => <VisitDetails visit={visit} />}</Result>
}

export function Notifications() {
  const [page, setPage] = useState(1)
  const [opened, setOpened] = useState('')
  const query = useData<Page<Alert>>('/notifications?pageSize=10&page=' + page, 60_000)
  const cache = useQueryClient()
  const request = useRequest()
  const read = useMutation({
    mutationFn: (id: string) => request('/notifications/' + id + '/read', undefined, {}),
    onSuccess: () => cache.invalidateQueries({ predicate: q => q.queryKey[0] === 'family' && String(q.queryKey[1]).startsWith('/notifications') }),
  })
  return <section className="fd-card"><h2>Notifications</h2>
    {read.isError && <p role="alert">Unable to mark as read. Please try again.</p>}
    <Result query={query}>{data => <>
      {!data.items.length && <p>No notifications yet.</p>}
      {data.items.map(a => <div key={a.id} className="border-b py-4">
        <div className="fd-row flex-wrap">
          <button className="fd-link" aria-expanded={opened === a.id} onClick={() => setOpened(opened === a.id ? '' : a.id)}>
            {a.eventType} visit · {formatDate(a.createdAt, { dateStyle: 'medium', timeStyle: 'short' })}
          </button>
          {!a.readAt && <Button variant="outline" disabled={read.isPending} onClick={() => read.mutate(a.id)}>Mark as read</Button>}
        </div>
        {opened === a.id && <AlertDetails id={a.visitId} />}
      </div>)}
      <Pager page={page} change={setPage} more={data.totalCount > page * 10} />
    </>}</Result>
  </section>
}
