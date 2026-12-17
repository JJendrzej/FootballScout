import { useEffect, useState } from 'react'
import { api } from '../api'
import { useMeta } from '../hooks'
import { formatNumber } from '../format'
import type { MatchResult, MatchStat, PlayerMatch } from '../types'

const RESULT_LABEL: Record<MatchResult, string> = { Win: 'Zwycięstwo', Draw: 'Remis', Loss: 'Porażka' }
const shortDate = new Intl.DateTimeFormat('pl-PL', { day: 'numeric', month: 'short', year: 'numeric' })

const statValue = (s: MatchStat) => (s.value == null ? '—' : `${formatNumber(s.value, s.decimals)}${s.unit}`)

/**przewijana lista meczów zawodnika od najnowszego – karta obok radaru w profilu*/
export function MatchHistory({ playerId }: { playerId: number }) {
  const [matches, setMatches] = useState<PlayerMatch[] | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [openId, setOpenId] = useState<number | null>(null)

  useEffect(() => {
    setMatches(null)
    api.playerMatches(playerId).then(setMatches).catch((e: Error) => setError(e.message))
  }, [playerId])

  const count = (r: MatchResult) => matches?.filter((m) => m.result === r).length ?? 0

  return (
    <section className="card match-history">
      <div className="match-history-head">
        <h2>Historia meczów</h2>
        {matches && matches.length > 0 && (
          <span className="muted small">
            {matches.length}M · {count('Win')}Z {count('Draw')}R {count('Loss')}P
          </span>
        )}
      </div>
      {error && <p className="field-error">{error}</p>}
      {!matches && !error && <p className="muted small">Wczytywanie…</p>}
      {matches && matches.length === 0 && <p className="muted small">Brak meczów w bazie.</p>}
      {matches && matches.length > 0 && (
        <div className="match-scroll">
          <ul className="match-list">
            {matches.map((m) => (
              <MatchRow
                key={m.matchId}
                match={m}
                open={openId === m.matchId}
                onToggle={() => setOpenId(openId === m.matchId ? null : m.matchId)}
              />
            ))}
          </ul>
        </div>
      )}
    </section>
  )
}

function MatchRow({ match: m, open, onToggle }: { match: PlayerMatch; open: boolean; onToggle: () => void }) {
  const meta = useMeta()
  const short = m.position ? meta?.detailedPositions.find((d) => d.label === m.position)?.short : undefined

  return (
    <li className={open ? 'match-row open' : 'match-row'}>
      <button type="button" className="match-summary" onClick={onToggle} aria-expanded={open}>
        <span className={`result-badge ${m.result.toLowerCase()}`} title={RESULT_LABEL[m.result]}>
          {m.teamScore}:{m.opponentScore}
        </span>

        <span className="match-main">
          <span className="match-opponent">
            <span className="venue" title={m.isHome ? 'u siebie' : 'na wyjeździe'}>{m.isHome ? 'D' : 'W'}</span>
            <span className="match-opponent-name" title={m.opponentName}>{m.opponentName}</span>
          </span>
          <span className="match-meta">
            {shortDate.format(new Date(m.date))}
            {m.matchWeek != null && <> · {m.matchWeek}. kolejka</>}
          </span>
        </span>

        <span className="match-stats">
          {m.highlights.map((s) => (
            <span key={s.key} className="chip" title={s.label}>{s.short} {statValue(s)}</span>
          ))}
        </span>

        {/*stała kolumna na zdarzenia: gole, asysty, CK i kartki nie zabierają miejsca nazwie rywala*/}
        <span className="match-events">
          {m.goals > 0 && <span className="event" title={`Gole: ${m.goals}`}>⚽{m.goals > 1 && <sub>{m.goals}</sub>}</span>}
          {m.assists > 0 && <span className="event assist" title={`Asysty: ${m.assists}`}>A{m.assists > 1 && <sub>{m.assists}</sub>}</span>}
          {m.cleanSheet && <span className="event assist" title="Czyste konto">CK</span>}
          {m.yellowCards > 0 && <span className="card-marker yellow" title="Żółta kartka" />}
          {m.redCards > 0 && <span className="card-marker red" title="Czerwona kartka" />}
        </span>

        <span className="match-minutes" title={m.started ? 'w pierwszym składzie' : 'wszedł z ławki'}>
          {m.minutes}'
          <span className="match-role">{m.started ? '' : '↑ '}{short ?? ''}</span>
        </span>
      </button>

      {open && <MatchDetails match={m} />}
    </li>
  )
}

/**szczegóły po rozwinięciu: statystyki w grupach, w kolejności grup jak w profilu zawodnika*/
function MatchDetails({ match: m }: { match: PlayerMatch }) {
  const groups = new Map<string, MatchStat[]>()
  for (const s of m.details) {
    const g = s.group ?? ''
    if (!groups.has(g)) groups.set(g, [])
    groups.get(g)!.push(s)
  }
  return (
    <div className="match-details">
      <p className="muted small">
        {m.teamName} · {m.position ?? 'pozycja nieznana'} · {m.started ? 'w pierwszym składzie' : 'wszedł z ławki'}
      </p>
      <div className="match-detail-groups">
        {[...groups.entries()].map(([group, stats]) => (
          <div key={group}>
            <h4>{group}</h4>
            <dl>
              {stats.map((s) => (
                <div key={s.key}><dt>{s.label}</dt><dd>{statValue(s)}</dd></div>
              ))}
            </dl>
          </div>
        ))}
      </div>
    </div>
  )
}