import { useEffect, useRef, useState, type ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { Bell, Calendar, CalendarDays, Check, ChevronLeft, ChevronRight, MapPin, Phone, UserRound, Users, X } from 'lucide-react'
import { Brand } from '@/components/Brand'
import { Button } from '@/components/ui/button'
import { DashboardContext, age, dayKey, formatDate, initials, useData, type DashboardProps, type Visit } from '../dashboard/data'
import { Notifications, Result, VisitDetails } from '../family/Details'
import { RecordVisit } from './RecordVisit'
import { offset, progress, visitsPath, week, type Assignment, type Home } from './visits'
import './nurse.css'

type Panel = { mode: 'details' | 'record' | 'summary'; visit: Visit } | { mode: 'parent'; assignment: Assignment }
type Open = (panel: Panel) => void
type Tab = 'Today' | 'Schedule' | 'Parents' | 'Notifications'

function Modal({ title, close, children }: { title: string; close: () => void; children: ReactNode }) {
  const ref = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    const dialog = ref.current!
    dialog.showModal()
    return () => dialog.close()
  }, [])
  function dismiss() {
    if (!ref.current?.querySelector('form[aria-busy="true"]')) close()
  }
  return <dialog className="nd-modal" ref={ref} aria-labelledby="visit-title"
    onCancel={e => { e.preventDefault(); dismiss() }}>
    <div className="nd-row"><h2 id="visit-title">{title}</h2>
      <button aria-label="Close" onClick={dismiss}><X /></button></div>
    {children}
  </dialog>
}

function homePath(id: string) {
  return '/nurse/parents/' + id
}

function ParentInfo({ id, today }: { id: string; today: string }) {
  const home = useData<Home>(homePath(id))
  return <Result query={home}>{p => <>
    <p>{age(p.dateOfBirth, today)} years · {p.address}</p>
    <dl className="nd-info">
      {Object.entries({ 'Weekly visits': p.recurringDays.join(', '), 'Assignment notes': p.notes, 'Blood group': p.bloodGroup,
        'Medical conditions': p.medicalConditions, Allergies: p.allergies, Medications: p.medications }).map(([key, value]) =>
        <div key={key}><dt>{key}</dt><dd>{value || 'Not recorded'}</dd></div>)}
    </dl>
    <h3>Emergency contacts</h3>
    {!p.emergencyContacts.length && <p>No emergency contacts recorded.</p>}
    {p.emergencyContacts.map(c => <div className="my-3" key={c.id}>
      {c.name} · {c.relationship}
      <a href={'tel:' + c.phoneNumber} className="flex min-h-11 items-center gap-2 font-semibold text-primary">
        <Phone size={18} />{c.phoneNumber}</a>
    </div>)}
  </>}</Result>
}

function Scheduled({ visit, open, today }: { visit: Visit; open: Open; today: string }) {
  const home = useData<Home>(homePath(visit.elderlyId))
  return <article className="nd-card">
    <div className="nd-person">
      <span className="nd-avatar">{initials(visit.elderlyName)}</span>
      <div><h3>{visit.elderlyName}</h3>
        <Result query={home}>{p => <>
          <span className="nd-age">{age(p.dateOfBirth, today)} years</span>
          <p className="flex items-start gap-1.5"><MapPin size={18} className="mt-0.5 shrink-0 text-primary" />{p.address}</p>
        </>}</Result>
      </div>
    </div>
    <div className="nd-actions">
      <Button variant="outline" onClick={() => open({ mode: 'details', visit })}>View details</Button>
      {visit.scheduledDate <= today && <Button disabled={!home.isSuccess} onClick={() => open({ mode: 'record', visit })}>Record visit</Button>}
    </div>
  </article>
}

function Daily({ day, today, open }: { day: string; today: string; open: Open }) {
  const visits = useData<Visit[]>(visitsPath(day), 60_000)
  return <Result query={visits}>{rows => {
    const { total, done } = progress(rows)
    if (!rows.length) return <div className="nd-card">No visits scheduled for this day.</div>
    return <>
      {!!total && <section className="nd-progress"><h3>{done} of {total} {total === 1 ? 'visit' : 'visits'} completed</h3>
        <progress aria-label="Visits completed" value={done} max={total} /></section>}
      {(['Scheduled', 'Completed', 'Missed', 'Cancelled'] as const).map(status => {
        const group = rows.filter(row => row.status === status)
        return group.length > 0 && <section key={status}>
          <h2>{status}</h2>
          <div className="nd-cards">{group.map(visit => status === 'Scheduled'
            ? <Scheduled key={visit.id} visit={visit} today={today} open={open} />
            : <button key={visit.id} className="nd-card nd-person nd-compact" onClick={() => open({ mode: 'summary', visit })}>
              <span className="nd-avatar">{initials(visit.elderlyName)}</span>
              <span><strong>{visit.elderlyName}</strong>
                {visit.visitedAt && <span className="block text-muted-foreground">{formatDate(visit.visitedAt,
                  { hour: 'numeric', minute: '2-digit', hour12: true }).toUpperCase()}{visit.requiresAttention && ' · Flagged'}</span>}
              </span>
              {status === 'Completed' ? <Check className="ml-auto shrink-0 rounded-full bg-primary p-1 text-white" /> : <ChevronRight className="ml-auto" />}
            </button>)}</div>
        </section>
      })}
    </>
  }}</Result>
}

function Parents({ open }: { open: Open }) {
  const assignments = useData<Assignment[]>('/nurse/my-assignments')
  return <Result query={assignments}>{rows => <div className="nd-cards mt-5">
    {!rows.length && <p>No active assignments.</p>}
    {rows.map(a => <button key={a.id} className="nd-card nd-person nd-compact" onClick={() => open({ mode: 'parent', assignment: a })}>
      <span className="nd-avatar">{initials(a.elderlyName)}</span>
      <span><strong>{a.elderlyName}</strong><span className="block">{a.recurringDays.join(', ')}</span></span>
      <ChevronRight className="ml-auto shrink-0" />
    </button>)}
  </div>}</Result>
}

function Dashboard({ session }: DashboardProps) {
  const [today, setToday] = useState(() => dayKey(new Date()))
  const [selection, select] = useState(today)
  const [tab, setTab] = useState<Tab>('Today')
  const [panel, open] = useState<Panel | null>(null)
  const [notice, announce] = useState('')
  const unread = useData<{ count: number }>('/notifications/unread-count', 60_000)
  useEffect(() => {
    const timer = window.setInterval(() => setToday(dayKey(new Date())), 30_000)
    return () => window.clearInterval(timer)
  }, [])
  const day = tab === 'Today' ? today : selection
  function go(next: Tab, date = day) {
    select(date)
    setTab(next)
    announce('')
    window.scrollTo(0, 0)
  }
  const person = panel?.mode === 'parent' ? panel.assignment : panel?.visit
  return <div className="nd">
    <header><div className="nd-row nd-wrap">
      <Brand />
      <button aria-label="Notifications" className="nd-bell" onClick={() => go('Notifications')}>
        <Bell />{!!unread.data?.count && <span aria-hidden />}</button>
      <Link to="/nurse/account" aria-label="Nurse account" className="nd-avatar">{initials(session.user.fullName)}</Link>
    </div></header>
    <main className="nd-wrap">
      {tab === 'Notifications' ? <div className="fd"><Notifications /></div> : <>
        <h1>{tab === 'Today' ? 'Today’s visits' : tab === 'Parents' ? 'Assigned parents' : 'Schedule'}</h1>
        {tab === 'Parents' ? <Parents open={open} /> : <>
          <p className="nd-date">{formatDate(day, { dateStyle: 'full' })}</p>
          {tab === 'Schedule' && <div className="nd-row nd-picker">
            <button aria-label="Previous week" disabled={day < '1900-01-08'} onClick={() => go('Schedule', offset(day, -7))}><ChevronLeft /></button>
            <input aria-label="Choose date" type="date" value={day} min="1900-01-01" max="9999-12-24"
              onChange={e => { if (e.target.value && e.target.validity.valid) go('Schedule', e.target.value) }} />
            <button aria-label="Next week" disabled={day > '9999-12-17'} onClick={() => go('Schedule', offset(day, 7))}><ChevronRight /></button>
          </div>}
          <div className="nd-week">{week(day).map(date => <button key={date} aria-pressed={date === day}
            aria-label={formatDate(date, { dateStyle: 'full' })} onClick={() => go(date === today ? 'Today' : 'Schedule', date)}>
            {formatDate(date, { weekday: 'short' })}<strong>{Number(date.slice(-2))}</strong></button>)}</div>
          {notice && <p className="mt-4 text-success" role="status">{notice}</p>}
          <Daily day={day} today={today} open={open} />
        </>}
      </>}
    </main>
    <nav aria-label="Nurse navigation"><div className="nd-wrap">
      {([['Today', Calendar], ['Schedule', CalendarDays], ['Parents', Users]] as const).map(([name, Icon]) =>
        <button key={name} aria-current={tab === name ? 'page' : undefined} onClick={() => go(name, name === 'Today' ? today : day)}>
          <Icon />{name}</button>)}
      <Link to="/nurse/account"><UserRound />Profile</Link>
    </div></nav>
    {panel && person && <Modal key={panel.mode} title={panel.mode === 'record' ? 'Record visit · ' + person.elderlyName : person.elderlyName}
      close={() => open(null)}>
      {panel.mode === 'record' ? <RecordVisit visit={panel.visit} today={today} saved={() => {
        open(null)
        announce('Visit saved for ' + person.elderlyName + '.')
      }} /> : panel.mode === 'summary' ? <div className="fd"><VisitDetails visit={panel.visit} /></div> :
        <ParentInfo id={person.elderlyId} today={today} />}
    </Modal>}
  </div>
}

export function NurseDashboard(props: DashboardProps) {
  return <DashboardContext.Provider value={props}><Dashboard {...props} /></DashboardContext.Provider>
}
