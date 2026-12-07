import { useState, type MouseEvent } from 'react'
import { api } from '../api'
import { percentileClass, formatNumber } from '../format'

const AVATAR_COLORS = ['#1f7a4d', '#2d6cdf', '#8a4fff', '#d9480f', '#0b7285', '#c2255c', '#5c940d']

/**Zdjęcie zawodnika albo domyślny awatar z inicjałami*/
export function Avatar({ name, photoUrl, size = 40 }: { name: string; photoUrl?: string | null; size?: number }) {
  const [broken, setBroken] = useState(false)
  const initials = name.split(' ').map((s) => s[0]).join('').slice(0, 2).toUpperCase()
  const color = AVATAR_COLORS[[...name].reduce((a, c) => a + c.charCodeAt(0), 0) % AVATAR_COLORS.length]

  if (photoUrl && !broken) {
    return (
      <img className="avatar" src={photoUrl} alt={name} width={size} height={size}
        style={{ width: size, height: size }} onError={() => setBroken(true)} />
    )
  }
  return (
    <span className="avatar" aria-hidden
      style={{ width: size, height: size, background: color, fontSize: size * 0.38 }}>
      {initials}
    </span>
  )
}

/**Gwiazdka "obserwuj"*/
export function WatchButton({ playerId, watched, onChange, withLabel = false }: {
  playerId: number
  watched: boolean
  onChange?: (watched: boolean) => void
  withLabel?: boolean
}) {
  const [state, setState] = useState(watched)
  const [busy, setBusy] = useState(false)

  async function toggle(e: MouseEvent) {
    e.preventDefault()
    e.stopPropagation()
    if (busy) return
    const next = !state
    setState(next)
    setBusy(true)
    try {
      await (next ? api.watch(playerId) : api.unwatch(playerId))
      onChange?.(next)
    } catch {
      setState(!next)
    } finally {
      setBusy(false)
    }
  }

  return (
    <button type="button" className={`watch-btn ${state ? 'on' : ''} ${withLabel ? 'with-label' : ''}`}
      onClick={toggle} aria-pressed={state}
      title={state ? 'Usuń z obserwowanych' : 'Dodaj do obserwowanych'}>
      <span aria-hidden>{state ? '★' : '☆'}</span>
      {withLabel && <span>{state ? 'Obserwowany' : 'Obserwuj'}</span>}
    </button>
  )
}

export function PercentileBar({ percentile }: { percentile: number | null }) {
  return (
    <div className="pct">
      <div className="pct-track">
        <div className={`pct-fill ${percentileClass(percentile)}`} style={{ width: `${percentile ?? 0}%` }} />
      </div>
      <span className="pct-num">{percentile == null ? '—' : formatNumber(percentile, 0)}</span>
    </div>
  )
}

export function Loading() {
  return <div className="state">Ładowanie…</div>
}

export function ErrorBox({ message }: { message: string }) {
  return <div className="state error">Błąd: {message}</div>
}
