import {
  PolarAngleAxis, PolarGrid, PolarRadiusAxis, Radar, RadarChart, ResponsiveContainer, Tooltip,
} from 'recharts'

export interface RatingItem {
  label: string
  value: number | null
}

/**Radar ocen skauta w skali 1–5 (brak oceny rysowany jako 0)*/
export function RatingRadar({ items, height = 300 }: { items: RatingItem[]; height?: number }) {
  const data = items.map((i) => ({ label: i.label, value: i.value ?? 0, given: i.value != null }))

  return (
    <div className="radar">
      <ResponsiveContainer width="100%" height={height}>
        <RadarChart data={data} outerRadius="72%">
          <PolarGrid />
          <PolarAngleAxis dataKey="label" tick={{ fontSize: 12, fill: '#475467' }} />
          <PolarRadiusAxis domain={[0, 5]} tickCount={6} tick={false} axisLine={false} />
          <Radar name="Ocena" dataKey="value" stroke="#1f7a4d" fill="#1f7a4d" fillOpacity={0.35} />
          <Tooltip
            content={({ active, payload }) => {
              if (!active || !payload?.length) return null
              const d = payload[0].payload as (typeof data)[number]
              return (
                <div className="tooltip">
                  <strong>{d.label}</strong>
                  <div>{d.given ? `Ocena: ${d.value}/5` : 'Brak oceny'}</div>
                </div>
              )
            }}
          />
        </RadarChart>
      </ResponsiveContainer>
    </div>
  )
}