import { useEffect, useRef, useState } from 'react'
import { ArrowRight, Bell, CalendarDays, Check, Folder, Menu, X } from 'lucide-react'
import { Link } from 'react-router-dom'
import { Brand } from '@/components/Brand'
import { Button } from '@/components/ui/button'
import './landing.css'

const features = [
  { icon: CalendarDays, title: 'Weekly nurse visits', text: 'Regular, in-person care at home from a trusted nurse.' },
  { icon: Folder, title: 'Shared health records', text: 'Visit notes, vital readings and care updates, all in one place.' },
  { icon: Bell, title: 'Timely alerts', text: 'Get notified when a nurse flags a concern or a visit is missed.' },
]

const guides = {
  'How it works': [
    'Create a family account and add your parent’s home address, health details and emergency contacts.',
    'A WeCare administrator assigns a nurse and schedules one or two home visits each week.',
    'After each visit, check the readings and notes. If a visit is missed or flagged, you’ll receive an alert.',
  ],
  'For families': [
    'See when your parent’s nurse is due and review the notes from each visit.',
    'Compare the latest readings with earlier visits. Each record shows when it was taken.',
    'Invite another family member to view care updates. You control who has access.',
  ],
  'For nurses': [
    'Your administrator creates your nurse account and assigns your visits.',
    'Open your schedule to find the home address, care information and emergency contacts for each assigned parent.',
    'Record readings and observations after the visit. Flag any concerns for the family to review.',
  ],
}

type Guide = keyof typeof guides
type Panel = Guide | 'Sign in' | 'Create family account'

function EntryDialog({ panel, close }: { panel: Panel; close: () => void }) {
  const ref = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    const dialog = ref.current!
    dialog.showModal()
    return () => dialog.close()
  }, [])

  return (
    <dialog ref={ref} aria-labelledby="guide-title" onCancel={close}
      onClick={event => { if (event.target === event.currentTarget) close() }}
      className="m-auto w-[min(92vw,32rem)] rounded-3xl text-foreground shadow-xl backdrop:bg-slate-950/40">
      <div className="p-6 sm:p-8">
        <div className="mb-6 flex items-center justify-between gap-3">
          <h2 id="guide-title" className="text-2xl font-bold tracking-tight">{panel}</h2>
          <Button variant="ghost" size="icon" aria-label="Close" onClick={close}><X /></Button>
        </div>
        {panel === 'Sign in' || panel === 'Create family account' ? (
          <p className="leading-relaxed text-muted-foreground">
            {panel === 'Sign in' ? 'Sign-in' : 'Family registration'} isn’t available in this preview yet.
            You can explore two sample visits without an account.
          </p>
        ) : (
          <ol className="space-y-5">
            {guides[panel].map((step, i) => (
              <li key={step} className="flex gap-3 leading-relaxed">
                <span className="grid size-8 shrink-0 place-items-center rounded-full bg-secondary font-bold text-primary">{i + 1}</span>
                {step}
              </li>
            ))}
          </ol>
        )}
        <Button asChild className="mt-7 h-12 rounded-xl">
          <Link to="/preview">View sample readings <ArrowRight aria-hidden /></Link>
        </Button>
      </div>
    </dialog>
  )
}

export function LandingPage() {
  const [panel, setPanel] = useState<Panel | null>(null)
  const [expanded, setExpanded] = useState(false)
  const menu = useRef<HTMLButtonElement>(null)

  function open(topic: Panel) {
    if (expanded) menu.current?.focus()
    setExpanded(false)
    setPanel(topic)
  }

  return (
    <div className="landing">
      <header className="border-b" onKeyDown={event => {
        if (event.key === 'Escape' && expanded) {
          setExpanded(false)
          menu.current?.focus()
        }
      }}>
        <div className="landing-wrap landing-header">
          <Brand className="landing-brand" />
          <nav id="guide-menu" aria-label="Learn about WeCare" className={expanded ? 'expanded' : ''}>
            {(Object.keys(guides) as Guide[]).map(topic => (
              <button key={topic} onClick={() => open(topic)}>{topic}</button>
            ))}
          </nav>
          <div className="landing-actions">
            <button onClick={() => open('Sign in')}>Sign in</button>
            <Button className="landing-action" onClick={() => open('Create family account')}>Get started</Button>
            <button ref={menu} aria-expanded={expanded} aria-controls="guide-menu"
              aria-label={expanded ? 'Close menu' : 'Open menu'}
              onClick={() => setExpanded(!expanded)} className="landing-menu">
              {expanded ? <X /> : <Menu />}
            </button>
          </div>
        </div>
      </header>

      <main>
        <section aria-labelledby="landing-title" className="landing-wrap landing-hero">
          <div className="landing-copy">
            <p className="landing-label">Home nursing in Nepal</p>
            <h1 id="landing-title">Stay close to<br />your parents’<br /><span className="text-primary">care.</span></h1>
            <p className="landing-intro">Follow home visits, see the latest readings and hear from your family’s nurse, wherever you are.</p>
            <div className="landing-buttons">
              <Button className="landing-action" onClick={() => open('Create family account')}>Create family account</Button>
              <button className="inline-flex items-center gap-2 font-semibold text-primary" onClick={() => open('How it works')}>
                How it works <ArrowRight aria-hidden />
              </button>
            </div>
          </div>
          <figure className="landing-photo">
            <img src="/home-visit.jpg" width="1536" height="1024" fetchPriority="high"
              alt="A nurse checking an older woman’s blood pressure during a home visit in Nepal" />
            <figcaption>
              <span className="sr-only">Example update: </span>
              <span className="landing-check"><Check aria-hidden strokeWidth={3.5} /></span>
              <div><strong className="block">Home visit completed</strong>
                <span className="text-muted-foreground">Today, 10:30 AM</span>
              </div>
            </figcaption>
          </figure>
        </section>
        <section className="landing-benefits" aria-label="Care services">
          <div className="landing-wrap">
            {features.map(({ icon: Icon, title, text }) => (
              <article key={title}>
                <Icon aria-hidden strokeWidth={1.75} className="shrink-0 text-primary" />
                <div><h2>{title}</h2><p>{text}</p></div>
              </article>
            ))}
          </div>
        </section>
      </main>
      {panel && <EntryDialog panel={panel} close={() => setPanel(null)} />}
    </div>
  )
}
