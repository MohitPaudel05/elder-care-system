import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Activity, ArrowLeft, ArrowRight, CalendarDays, CircleCheck, Droplet, HeartPulse, Wind } from 'lucide-react'
import { checkHealth } from '@/api/client'
import { Brand } from '@/components/Brand'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'

const examples = [
  { date: '23 Dec 2026', time: '9:15 AM', pressure: '120/78', pulse: 76, sugar: 104, oxygen: 98 },
  { date: '30 Dec 2026', time: '10:30 AM', pressure: '122/78', pulse: 72, sugar: 108, oxygen: 97 },
]

function ConnectionCheck() {
  const health = useQuery({
    queryKey: ['health'],
    queryFn: ({ signal }) => checkHealth(signal),
    enabled: false,
  })

  return (
    <div className="flex flex-wrap items-center gap-3">
      <Button variant="outline" className="h-11 bg-white" disabled={health.isFetching}
        onClick={() => void health.refetch()}>
        <Activity aria-hidden />
        {health.isFetching ? 'Checking…' : 'Check API connection'}
      </Button>
      <span role="status" className="text-sm text-muted-foreground">
        {!health.isFetching && (health.isError ? 'API unavailable. Check the local server.'
          : health.isSuccess ? 'API connected' : null)}
      </span>
    </div>
  )
}

// Fictional examples for checking the shared styles before connecting user accounts.
export function FoundationPreview() {
  const [index, setIndex] = useState(examples.length - 1)
  const visit = examples[index]
  const readings = [
    { label: 'Blood pressure', value: visit.pressure, unit: 'mmHg', icon: Activity },
    { label: 'Heart rate', value: visit.pulse, unit: 'bpm', icon: HeartPulse },
    { label: 'Blood sugar', value: visit.sugar, unit: 'mg/dL', icon: Droplet },
    { label: 'Oxygen', value: visit.oxygen, unit: '%', icon: Wind },
  ]
  const container = 'mx-auto w-full max-w-6xl px-4 sm:px-8'

  return (
    <>
      <header className="border-b bg-white">
        <div className={container + ' flex h-20 items-center justify-between'}>
          <Brand />
          <Badge variant="secondary" className="px-3 py-1.5">Design preview</Badge>
        </div>
      </header>
      <main className={container + ' py-10 sm:py-16'}>
        <h1 className="text-3xl font-bold tracking-tight sm:text-4xl">Home visit summary</h1>
        <p className="mt-2 text-muted-foreground">Explore the sample readings from two fictional visits.</p>

        <section aria-label="Visit details" className="mt-8">
          <div className="flex flex-wrap items-center justify-between gap-4 rounded-2xl border border-teal-100 bg-secondary p-5 sm:p-7">
            <div className="flex items-center gap-4" aria-live="polite">
              <CalendarDays className="hidden size-9 text-primary sm:block" aria-hidden />
              <div>
                <h2 className="text-xl font-bold">{visit.date}</h2>
                <p className="mt-1 flex items-center gap-1.5 text-sm text-secondary-foreground">
                  <CircleCheck className="size-4" aria-hidden /> Completed at {visit.time}
                </p>
              </div>
            </div>
            <div className="flex gap-2">
              <Button className="size-11 rounded-full bg-white text-primary hover:bg-white/70" aria-label="Previous visit"
                disabled={index === 0} onClick={() => setIndex(index - 1)}><ArrowLeft /></Button>
              <Button className="size-11 rounded-full" aria-label="Next visit"
                disabled={index === examples.length - 1} onClick={() => setIndex(index + 1)}><ArrowRight /></Button>
            </div>
          </div>
          <div className="mt-5 grid gap-4 min-[390px]:grid-cols-2 lg:grid-cols-4">
            {readings.map(({ label, value, unit, icon: Icon }) => (
              <Card key={label} className="gap-4 p-4 shadow-xs sm:p-6">
                <Icon className="size-7 text-primary" aria-hidden />
                <div>
                  <h3 className="text-sm font-medium text-muted-foreground">{label}</h3>
                  <p className="mt-1 flex flex-wrap items-baseline gap-1.5">
                    <strong className="text-2xl tracking-tight tabular-nums sm:text-3xl">{value}</strong>
                    <span className="text-sm text-muted-foreground">{unit}</span>
                  </p>
                </div>
              </Card>
            ))}
          </div>
        </section>
        <footer className="mt-10 border-t pt-6"><ConnectionCheck /></footer>
      </main>
    </>
  )
}
