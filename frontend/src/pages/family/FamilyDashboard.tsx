import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { useQueryClient } from '@tanstack/react-query'
import { Activity, Bell, CalendarDays, CalendarPlus, ChevronRight, Droplet, FilePlus,
  HeartPulse, House, Menu, Settings, Stethoscope, Users, UsersRound, X } from 'lucide-react'
import { Brand } from '@/components/Brand'
import { Button } from '@/components/ui/button'
import { DashboardContext, age, dayKey, formatDate, initials, pressure, upcoming, useData, useParents,
  type DashboardProps, type Parent, type Reading, type Visit } from '../dashboard/data'
import { AddParent, History, Members, Notifications, Profile, Records, Result, VisitList } from './Details'
import { PressureChart } from './PressureChart'
import './dashboard.css'

const navigation = {
  Overview: House, 'My parents': Users, 'Visit history': CalendarDays,
  'Health records': FilePlus, 'Family access': UsersRound, Notifications: Bell,
}
type View = keyof typeof navigation | 'Profile' | 'Schedule' | 'Add parent'

function Readings({ latest, today }: { latest?: Reading; today: string }) {
  if (!latest) return <section className="fd-card"><h2>Latest readings</h2><p>No measurements recorded yet.</p></section>
  const date = dayKey(new Date(latest.recordedAt)) === today ? 'today' : formatDate(latest.recordedAt)
  const time = formatDate(latest.recordedAt, { hour: 'numeric', minute: '2-digit', hour12: true }).toUpperCase()
  const metrics = [
    [Stethoscope, 'Blood pressure', pressure(latest), 'mmHg'],
    [HeartPulse, 'Heart rate', latest.heartRate, 'bpm'],
    [Droplet, 'Blood sugar', latest.bloodSugar, 'mg/dL'],
    [Activity, 'Oxygen', latest.spO2, '%'],
  ] as const
  return <section>
    <h2 className="fd-title">Latest readings</h2>
    <p>Recorded {date} at {time} (Nepal time)</p>
    <div className="fd-metrics">{metrics.map(([Icon, name, value, unit]) =>
      <article key={name} className="fd-card">
        <Icon aria-hidden strokeWidth={1.5} />
        <div><h3>{name}</h3>{value == null ? <p>Not recorded</p> :
          <div className="fd-value"><strong>{value}</strong> {unit}</div>}</div>
      </article>)}</div>
  </section>
}

function NextVisit({ visits, open }: { visits: Visit[]; open: () => void }) {
  const next = visits[0]
  return <>
    <h2 className="flex items-center gap-3"><CalendarPlus className="size-7 text-primary" />Next home visit</h2>
    {next ? <>
      <h2>{formatDate(next.scheduledDate, { weekday: 'long', day: 'numeric', month: 'long' })}</h2>
      <div className="flex items-center gap-4"><span className="fd-avatar">{initials(next.nurseName)}</span>
        <div><h3>{next.nurseName}</h3><p>Assigned nurse</p></div></div>
      <Button onClick={open}>View schedule</Button>
    </> : <p>No upcoming visits scheduled.</p>}
  </>
}

function Overview({ path, today, schedule }: { path: string; today: string; schedule: () => void }) {
  const readings = useData<Reading[]>(path + '/vitals/history?count=12')
  const planned = useData<Visit[]>(path + '/visits?status=Scheduled')
  const completed = useData<Visit[]>(path + '/visits?status=Completed&pageSize=3')
  const missed = useData<Visit[]>(path + '/visits?status=Missed&pageSize=3')
  return <>
    <Result query={readings}>{rows => <Readings latest={rows[0]} today={today} />}</Result>
    <div className="fd-split">
      {readings.isSuccess && <PressureChart history={readings.data} />}
      <section className="fd-card fd-next"><Result query={planned}>{visits =>
        <NextVisit visits={upcoming(visits, today)} open={schedule} />}</Result></section>
    </div>
    <section className="fd-card"><h2>Recent visits</h2>
      <Result query={completed}>{done => <Result query={missed}>{absent =>
        <VisitList visits={[...done, ...absent].sort((a, b) => b.scheduledDate.localeCompare(a.scheduledDate)).slice(0, 3)} />
      }</Result>}</Result>
    </section>
  </>
}

function Schedule({ path, today }: { path: string; today: string }) {
  const planned = useData<Visit[]>(path + '/visits?status=Scheduled')
  return <section className="fd-card"><h2>Upcoming visits</h2>
    <Result query={planned}>{visits => <VisitList visits={upcoming(visits, today)} />}</Result>
  </section>
}

function HealthRecords({ path }: { path: string }) {
  const history = useData<Reading[]>(path + '/vitals/history?count=100')
  return <Result query={history}>{rows => <Records readings={rows} />}</Result>
}

function Care({ parent, view, go, today }: { parent: Parent; view: View; go: (view: View) => void; today: string }) {
  const path = '/elderly/' + parent.id
  switch (view) {
    case 'Profile': return <Profile parent={parent} />
    case 'Schedule': return <Schedule path={path} today={today} />
    case 'Health records': return <HealthRecords path={path} />
    case 'Visit history': return <History path={path} />
    case 'Family access': return parent.isPrimary ? <Members path={path} /> :
      <p className="fd-card">Only the primary family member can view the access list.</p>
    default: return <Overview path={path} today={today} schedule={() => go('Schedule')} />
  }
}

function Dashboard({ session: { user } }: DashboardProps) {
  const [view, setView] = useState<View>('Overview')
  const [selected, select] = useState('')
  const [expanded, expand] = useState(false)
  const [now, tick] = useState(() => new Date())
  useEffect(() => {
    const timer = window.setInterval(() => tick(new Date()), 60000)
    return () => window.clearInterval(timer)
  }, [])
  const today = dayKey(now)
  const hour = Number(formatDate(now.toISOString(), { hour: '2-digit', hourCycle: 'h23' }))
  const greeting = hour < 12 ? 'Good morning' : hour < 18 ? 'Good afternoon' : 'Good evening'
  const cache = useQueryClient()
  const parents = useParents()
  const unread = useData<{ count: number }>('/notifications/unread-count', 60_000)
  const parent = parents.data?.find(p => p.id === selected) ?? parents.data?.[0]

  function go(next: View) {
    setView(next)
    expand(false)
    window.scrollTo(0, 0)
  }
  function choose(id: string, next: View) {
    select(id)
    go(next)
  }
  function added(p: Parent) {
    cache.setQueryData<Parent[]>(['family', 'parents'], rows => [p, ...(rows ?? []).filter(row => row.id !== p.id)])
    choose(p.id, 'Overview')
  }
  const active = view === 'Profile' || view === 'Add parent' ? 'My parents' : view === 'Schedule' ? 'Visit history' : view
  return <div className="fd" onKeyDown={e => { if (e.key === 'Escape') expand(false) }}>
    <aside className={expanded ? 'fd-side expanded' : 'fd-side'}>
      <div className="fd-brand"><div><Brand /><div>Family</div></div>
        <button aria-label="Toggle family navigation" aria-expanded={expanded} onClick={() => expand(!expanded)}>
          {expanded ? <X /> : <Menu />}</button>
      </div>
      <nav aria-label="Family navigation">
        {(Object.keys(navigation) as (keyof typeof navigation)[]).map(name => {
          const Icon = navigation[name]
          return <button key={name} aria-current={active === name ? 'page' : undefined} onClick={() => go(name)}>
            <Icon />{name}</button>
        })}
        <Link to="/family/account" className="fd-settings"><Settings />Settings</Link>
        <Link to="/family/account" className="fd-user"><span className="fd-avatar">{initials(user.fullName)}</span>
          <strong>{user.fullName}</strong><ChevronRight /></Link>
      </nav>
    </aside>
    <main>
      <header className="fd-row">
        <div><h1>{view === 'Overview' ? greeting + ', ' + user.fullName.trim().split(/\s+/)[0] : view}</h1>
          <p>{formatDate(today, { dateStyle: 'full' })}</p></div>
        <button className="fd-bell" aria-label="Open notifications" onClick={() => go('Notifications')}>
          <Bell />{!!unread.data?.count && <span>{unread.data.count}</span>}</button>
      </header>
      {!user.emailConfirmed && <p className="fd-card"><Link to="/verify-email" className="fd-link">Verify email</Link> to receive email alerts.</p>}
      {view === 'Notifications' ? <Notifications /> : view === 'Add parent' ? <AddParent added={added} /> :
        <Result query={parents}>{rows => {
          if (!parent || view === 'My parents') return <section className="fd-card">
            <div className="fd-row"><h2>{parent ? 'Parent profiles' : 'Add your first parent'}</h2>
              <Button onClick={() => go('Add parent')}>Add parent</Button></div>
            {!parent && <p>Register a parent to see their readings and home visits here.</p>}
            {rows.map(p => <button key={p.id} className="fd-row w-full border-t py-4 text-left" onClick={() => choose(p.id, 'Profile')}>
              <strong>{p.fullName}</strong> {p.relation} <ChevronRight /></button>)}
          </section>
          return <>
            <section className="fd-card fd-parent">
              <span className="fd-avatar">{initials(parent.fullName)}</span>
              <div className="min-w-0">
                <select aria-label="Selected parent" value={parent.id} onChange={e => choose(e.target.value, view)}>
                  {rows.map(p => <option key={p.id} value={p.id}>{p.fullName}</option>)}</select>
                <p>Age {age(parent.dateOfBirth, today)}{parent.relation && '  •  ' + parent.relation}</p>
              </div>
              <Button variant="outline" onClick={() => go(view === 'Profile' ? 'Overview' : 'Profile')}>
                {view === 'Profile' ? 'Overview' : 'View profile'}</Button>
            </section>
            <Care key={parent.id} parent={parent} view={view} go={go} today={today} />
          </>
        }}</Result>}
    </main>
  </div>
}

export function FamilyDashboard(props: DashboardProps) {
  return <DashboardContext.Provider value={props}><Dashboard {...props} /></DashboardContext.Provider>
}
