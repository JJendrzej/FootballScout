import { useEffect, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { api } from '../api'
import { Avatar, ErrorBox, WatchButton } from '../components/Common'
import { useDebounced, useMeta, useTeams } from '../hooks'
import { formatNumber, positionLabel, positionShort } from '../format'
import type { PagedResult, PlayerListItem } from '../types'

const PAGE_SIZE = 25
const MIN_MINUTES_OPTIONS = [0, 450, 900, 1800]

type SortKey = 'name' | 'position' | 'team' | 'matches' | 'minutes' | 'goals' | 'assists'

/**base = zawodnicy z bazy StatsBomb, manual = dodani przez skauta, watched = obserwowani*/
export type ListMode = 'base' | 'manual' | 'watched'

const TITLES: Record<ListMode, string> = {
  base: 'Baza zawodników',
  manual: 'Dodani zawodnicy',
  watched: 'Obserwowani zawodnicy',
}

export function PlayersPage({ mode }: { mode: ListMode }) {
  const isManual = mode === 'manual'
  const meta = useMeta()
  const teams = useTeams()
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()

  //Stan filtrów trzymany w URL – działa wstecz w przeglądarce i można wysłać link
  const position = params.get('position') ?? ''
  const teamId = params.get('teamId') ?? ''
  const minMinutes = Number(params.get('minMinutes') ?? 0)
  const sort = (params.get('sort') ?? 'name') as SortKey
  const dir = params.get('dir') ?? 'asc'
  const page = Number(params.get('page') ?? 1)

  const [searchInput, setSearchInput] = useState(params.get('search') ?? '')
  const search = useDebounced(searchInput, 300)

  const [data, setData] = useState<PagedResult<PlayerListItem> | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  function update(changes: Record<string, string | number | null>, resetPage = true) {
    const next = new URLSearchParams(params)
    for (const [k, v] of Object.entries(changes)) {
      if (v === null || v === '' || v === 0) next.delete(k)
      else next.set(k, String(v))
    }
    if (resetPage) next.delete('page')
    setParams(next, { replace: true })
  }

  //Synchronizacja opóźnionego wyszukiwania z url
  useEffect(() => {
    if ((params.get('search') ?? '') !== search) update({ search })
    //eslint-disable-next-line react-hooks/exhaustive-deps
  }, [search])

  useEffect(() => {
    let cancelled = false
    setLoading(true)
    api.players({
      search: params.get('search'),
      position: position || null,
      teamId: isManual ? null : teamId || null,
      minMinutes: isManual ? null : minMinutes || null,
      source: mode === 'base' ? 'Import' : isManual ? 'Manual' : null,
      watchedOnly: mode === 'watched',
      sort, dir, page, pageSize: PAGE_SIZE,
    })
      .then((d) => { if (!cancelled) { setData(d); setError(null) } })
      .catch((e: Error) => { if (!cancelled) setError(e.message) })
      .finally(() => { if (!cancelled) setLoading(false) })
    return () => { cancelled = true }
  }, [params, mode, isManual, position, teamId, minMinutes, sort, dir, page])

  function toggleSort(key: SortKey) {
    if (sort === key) update({ dir: dir === 'asc' ? 'desc' : 'asc' })
    else update({ sort: key, dir: key === 'name' || key === 'position' || key === 'team' ? 'asc' : 'desc' })
  }

  function SortHeader({ k, children, className }: { k: SortKey; children: string; className?: string }) {
    const active = sort === k
    return (
      <th className={`sortable ${className ?? ''}`} onClick={() => toggleSort(k)}
        aria-sort={active ? (dir === 'asc' ? 'ascending' : 'descending') : 'none'}>
        {children}{active && <span className="sort-ind">{dir === 'asc' ? '▲' : '▼'}</span>}
      </th>
    )
  }

  const totalPages = data ? Math.max(1, Math.ceil(data.total / data.pageSize)) : 1

  return (
    <div>
      <div className="page-head">
        <div>
          <h1>{TITLES[mode]}</h1>
          <p className="muted">
            {data ? `${data.total} ${data.total === 1 ? 'zawodnik' : 'zawodników'}` : ' '}
            {mode === 'base' && meta && ` · StatsBomb, Premier League, sezon ${meta.currentSeason}`}
          </p>
        </div>
        {isManual && <Link to="/players/new" className="btn primary">+ Dodaj zawodnika</Link>}
      </div>

      <div className="filters card">
        <input type="search" placeholder="Szukaj po imieniu lub nazwisku…" value={searchInput}
          onChange={(e) => setSearchInput(e.target.value)} className="search" autoFocus />
        <select value={position} onChange={(e) => update({ position: e.target.value })}>
          <option value="">Wszystkie pozycje</option>
          {meta?.positions.map((p) => <option key={p.value} value={p.value}>{p.label}</option>)}
        </select>
        {!isManual && (
          <>
            <select value={teamId} onChange={(e) => update({ teamId: e.target.value })}>
              <option value="">Wszystkie drużyny</option>
              {teams.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}
            </select>
            <select value={minMinutes} onChange={(e) => update({ minMinutes: Number(e.target.value) })}>
              {MIN_MINUTES_OPTIONS.map((m) => (
                <option key={m} value={m}>{m === 0 ? 'Dowolna liczba minut' : `Min. ${m} minut`}</option>
              ))}
            </select>
          </>
        )}
      </div>

      {error && <ErrorBox message={error} />}

      <div className={`card table-wrap ${loading ? 'is-loading' : ''}`}>
        <table className="players">
                    <thead>
            <tr>
              <SortHeader k="name">Zawodnik</SortHeader>
              <SortHeader k="position">Poz.</SortHeader>
              <SortHeader k="team">{isManual ? 'Klub' : 'Drużyna'}</SortHeader>
              {isManual ? (
                <th className="num" title="Średnia ocen z raportu skauta">Ocena</th>
              ) : (
                <>
                  <SortHeader k="matches" className="num">Mecze</SortHeader>
                  <SortHeader k="minutes" className="num">Minuty</SortHeader>
                  <SortHeader k="goals" className="num">Gole</SortHeader>
                  <SortHeader k="assists" className="num">Asysty</SortHeader>
                </>
              )}
              <th aria-label="Obserwuj" />
            </tr>
          </thead>
          <tbody>
            {data?.items.map((p) => (
              <tr key={p.id} onClick={() => navigate(`/players/${p.id}`)}>
                <td>
                  <div className="player-cell">
                    <Avatar name={`${p.firstName} ${p.lastName}`} size={32} />
                    <div>
                      <Link to={`/players/${p.id}`} onClick={(e) => e.stopPropagation()}>
                        {p.firstName} <strong>{p.lastName}</strong>
                      </Link>
                      <div className="sub">
                        {p.nationality ?? ''}
                        {mode === 'watched' && p.source === 'Manual' && <span className="badge">dodany</span>}
                      </div>
                    </div>
                  </div>
                </td>
                <td>
                  <span className="pos" title={p.detailedPosition ?? positionLabel(meta, p.position)}>
                    {positionShort(meta, p.position, p.detailedPosition)}
                  </span>
                </td>
                <td>{p.teamName ?? <span className="muted">—</span>}</td>
                {isManual ? (
                  <td className="num">{p.reportScore != null ? `${formatNumber(p.reportScore, 1)} / 5` : '—'}</td>
                ) : (
                  <>
                    <td className="num">{p.matches ?? '—'}</td>
                    <td className="num">{formatNumber(p.minutes)}</td>
                    <td className="num">{p.goals ?? '—'}</td>
                    <td className="num">{p.assists ?? '—'}</td>
                  </>
                )}
                <td className="num"><WatchButton playerId={p.id} watched={p.isWatched} /></td>
              </tr>
            ))}
            {data && data.items.length === 0 && (
              <tr className="empty">
                <td colSpan={isManual ? 5 : 8}>
                  {isManual && !params.get('search') && !position
                    ? 'Nie masz jeszcze żadnych dodanych zawodników. Dodaj pierwszego przyciskiem „+ Dodaj zawodnika”.'
                    : 'Brak zawodników spełniających kryteria.'}
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </div>

      {data && totalPages > 1 && (
        <div className="pager">
          <button className="btn ghost" disabled={page <= 1} onClick={() => update({ page: page - 1 }, false)}>Poprzednia</button>
          <span>Strona {page} z {totalPages}</span>
          <button className="btn ghost" disabled={page >= totalPages} onClick={() => update({ page: page + 1 }, false)}>Następna</button>
        </div>
      )}
    </div>
  )
}
