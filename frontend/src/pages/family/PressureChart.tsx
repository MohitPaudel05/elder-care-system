import { useState } from 'react'
import { formatDate, pressure, type Reading } from '../dashboard/data'

export function PressureChart({ history }: { history: Reading[] }) {
  const [count, setCount] = useState(6)
  const rows = history.slice(0, count).reverse()
  const values = rows.flatMap(r => [r.systolicBp, r.diastolicBp]).filter(v => v != null)
  const low = values.length ? Math.floor((Math.min(...values) - 5) / 20) * 20 : 0
  const step = Math.max(10, Math.ceil((Math.max(0, ...values) + 5 - low) / 40) * 10)
  const x = (i: number) => rows.length === 1 ? 52 : 12 + 82 * i / (rows.length - 1)
  const y = (value: number) => 100 - (value - low) * 25 / step
  const ticks = (n: number) => Array.from({ length: n }, (_, i) => Math.round(i * (rows.length - 1) / (n - 1)))
  const series = [['systolicBp', 'Systolic', '#008c77'], ['diastolicBp', 'Diastolic', '#5a79ed']] as const

  return <section className="fd-card fd-chart">
    <div className="fd-row">
      <h2>Blood pressure</h2>
      <select aria-label="Blood pressure history" value={count} onChange={e => setCount(Number(e.target.value))}>
        {[3, 6, 12].map(n => <option key={n} value={n}>Last {n} visits</option>)}
      </select>
    </div>
    {values.length === 0 ? <p>No blood pressure readings for these visits.</p> : <>
      <div className="fd-plot" role="img" aria-label="Blood pressure in mmHg. Values listed below.">
        {[0, 1, 2, 3, 4].map(i => <div className="fd-gridline" style={{ bottom: i * 25 + '%' }} key={i}>
          <span>{low + i * step}</span>
        </div>)}
        <svg width="100%" height="100%" aria-hidden>
          {series.map(([key, , color]) => <g key={key} stroke={color} strokeWidth="3" fill="white">
            {rows.map((r, i) => {
              const v = r[key], prev = rows[i - 1]?.[key]
              if (v == null) return null
              return <g key={i}>
                {prev != null && <line x1={x(i - 1) + '%'} y1={y(prev) + '%'} x2={x(i) + '%'} y2={y(v) + '%'} />}
                <circle cx={x(i) + '%'} cy={y(v) + '%'} r="4"><title>{formatDate(r.recordedAt)} · {pressure(r)} mmHg</title></circle>
              </g>
            })}
          </g>)}
        </svg>
        {rows.map((r, i) => <span key={i} className={ticks(3).includes(i) ? 'fd-tick' : 'fd-tick fd-minor'}
          style={{ left: x(i) + '%' }} hidden={!ticks(5).includes(i) && rows.length > 6}>
          {formatDate(r.recordedAt, { day: 'numeric', month: 'short' })}
        </span>)}
      </div>
      <div className="fd-legend">{series.map(([key, name, color]) =>
        <span key={key}><i style={{ background: color }} />{name}</span>)}</div>
      <ul className="sr-only">{rows.map((r, i) => <li key={i}>{formatDate(r.recordedAt)} {pressure(r) ?? 'Not measured'} mmHg</li>)}</ul>
    </>}
  </section>
}
