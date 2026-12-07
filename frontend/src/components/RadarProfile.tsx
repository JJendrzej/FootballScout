import {
  PolarAngleAxis, PolarGrid, PolarRadiusAxis, Radar, RadarChart, ResponsiveContainer, Tooltip,
} from 'recharts'
import type { MetricValue } from '../types'
import { formatNumber } from '../format'

interface Props {
  metrics: MetricValue[]
  keys: string[]
}

/**Radar percentyli (0–100) dla metryk dobranych do pozycji zawodnika*/
export function RadarProfile({ metrics, keys }: Props) {
  const data = keys
    .map((k) => metrics.find((m) => m.key === k))
    .filter((m): m is MetricValue => m !== undefined)
    .map((m) => ({
      metric: m.label,
      percentile: m.percentile ?? 0,
      raw: m.value == null ? 'brak danych' : `${formatNumber(m.value, m.decimals)} ${m.unit}`,
    }))

  return (
    <div className="radar">
      <ResponsiveContainer width="100%" height={360}>
        <RadarChart data={data} outerRadius="72%">
          <PolarGrid />
          <PolarAngleAxis dataKey="metric" tick={{ fontSize: 12, fill: '#475467' }} />
          <PolarRadiusAxis domain={[0, 100]} tickCount={5} tick={false} axisLine={false} />
          <Radar name="Percentyl" dataKey="percentile" stroke="#1f7a4d" fill="#1f7a4d" fillOpacity={0.35} />
          <Tooltip
            content={({ active, payload }) => {
              if (!active || !payload?.length) return null
              const d = payload[0].payload as (typeof data)[number]
              return (
                <div className="tooltip">
                  <strong>{d.metric}</strong>
                  <div>Wartość: {d.raw}</div>
                  <div>Percentyl: {formatNumber(d.percentile, 0)}</div>
                </div>
              )
            }}
          />
        </RadarChart>
      </ResponsiveContainer>
    </div>
  )
}
