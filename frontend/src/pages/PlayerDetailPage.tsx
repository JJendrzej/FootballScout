import { useEffect, useState, type ReactNode } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { api } from '../api'
import { useAuth } from '../auth/AuthContext'
import { Avatar, ErrorBox, Loading, PercentileBar, WatchButton } from '../components/Common'
import { NotesPanel } from '../components/NotesPanel'
import { RadarProfile } from '../components/RadarProfile'
import { useMeta } from '../hooks'
import { footLabel, formatDate, formatEur, formatNumber, positionLabel } from '../format'
import type { MetricValue, PlayerDetail } from '../types'
import { ScoutReportPanel } from '../components/ScoutReportPanel'
import { MatchHistory } from '../components/MatchHistory'

export function PlayerDetailPage() {
  const { id } = useParams()
  const playerId = Number(id)
  const meta = useMeta()
  const navigate = useNavigate()
  const [player, setPlayer] = useState<PlayerDetail | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [pdfBusy, setPdfBusy] = useState(false)
  const { canModify } = useAuth()

  useEffect(() => {
    setPlayer(null)
    api.player(playerId).then(setPlayer).catch((e: Error) => setError(e.message))
  }, [playerId])

  if (error) return <ErrorBox message={error} />
  if (!player) return <Loading />

  const fullName = `${player.firstName} ${player.lastName}`
  //zawodnika z importu (pola skauta) edytuje każdy, dodanego ręcznie – autor albo admin
  const canEdit = player.source === 'Import' || canModify(player.createdByUserId)
  const isManual = player.source === 'Manual'
  const club = player.teamName ?? player.clubName
  const showPersonal = (meta?.showPersonalData ?? false) || isManual

  async function handleDelete() {
    if (!window.confirm(`Usunąć zawodnika ${fullName}? Tej operacji nie można cofnąć.`)) return
    try {
      await api.deletePlayer(playerId)
      navigate('/my-players')
    } catch (e) {
      setError((e as Error).message)
    }
  }

  async function handlePdf() {
    setPdfBusy(true)
    try {
      await api.downloadPlayerPdf(playerId)
    } catch (e) {
      setError((e as Error).message)
    } finally {
      setPdfBusy(false)
    }
  }

  return (
    <div className="detail">
      <Link to={isManual ? '/my-players' : '/players'} className="back">
        ← {isManual ? 'Dodani zawodnicy' : 'Baza zawodników'}
      </Link>

      <section className="card profile">
        <Avatar name={fullName} photoUrl={player.photoUrl} size={96} />
        <div className="profile-main">
          <div className="profile-title">
            <h1>{fullName}</h1>
          </div>
          <p className="muted">
            {player.detailedPosition ?? positionLabel(meta, player.position)}
            {club && <> · {club}</>}
            {player.createdByName && <> · dodany przez: {player.createdByName}</>}
          </p>
          <dl className="facts">
            {showPersonal &&<div><dt>Data urodzenia</dt><dd>{formatDate(player.birthDate)}</dd></div>}
            <div><dt>Narodowość</dt><dd>{player.nationality ?? '—'}</dd></div>
            {showPersonal &&<div><dt>Wzrost</dt><dd>{player.heightCm ? `${player.heightCm} cm` : '—'}</dd></div>}
            {showPersonal &&<div><dt>Noga</dt><dd>{footLabel(meta, player.foot)}</dd></div>}
            {showPersonal &&<div><dt>Wartość</dt><dd>{formatEur(player.marketValueEur)}</dd></div>}
          </dl>
        </div>
        <div className="profile-actions">
          <WatchButton playerId={player.id} watched={player.isWatched} withLabel />
          <button className="btn ghost" onClick={handlePdf} disabled={pdfBusy}>
          {pdfBusy ? 'Generuję' : 'Pobierz Raport'}</button>
          {canEdit && <Link to={`/players/${player.id}/edit`} className="btn ghost">Edytuj</Link>}
          {isManual && canEdit && <button className="btn ghost danger" onClick={handleDelete}>Usuń</button>}
        </div>
      </section>

      {isManual ? (
        <ScoutReportPanel playerId={player.id} initial={player.report} readOnly={!canEdit} />
      ) : player.stats ? (
        <StatsSection
          player={player}
          aside={<MatchHistory playerId={player.id} />} />
      ) : (
        <section className="card">
          <h2>Statystyki</h2>
          <p className="muted">Brak statystyk dla tego zawodnika.</p>
        </section>
      )}
      <NotesPanel playerId={player.id} />
    </div>
  )
}

function StatsSection({ player, aside }: { player: PlayerDetail; aside?: ReactNode }) {
  const stats = player.stats!
  const meta = useMeta()
  const groups = new Map<string, MetricValue[]>()
  for (const m of stats.metrics) {
    if (!groups.has(m.group)) groups.set(m.group, [])
    groups.get(m.group)!.push(m)
  }

  return (
    <>
      <section className="tiles">
        <Tile label="Mecze" value={stats.matches} />
        <Tile label="Minuty" value={formatNumber(stats.minutes)} />
        {player.position === 'Goalkeeper' ? (
          <>
            <Tile label="Czyste konta" value={stats.cleanSheets} />
            <Tile label="Stracone gole" value={stats.goalsConceded} />
          </>
        ) : (
          <>
            <Tile label="Gole" value={stats.goals} />
            <Tile label="Asysty" value={stats.assists} />
          </>
        )}
        <Tile label="Żółte kartki" value={stats.yellowCards} marker="yellow" />
        <Tile label="Czerwone kartki" value={stats.redCards} marker="red" />
      </section>

      <section className="card">
        <h2>Statystyki szczegółowe</h2>
        <p className="muted small">
          Percentyl względem {stats.comparisonGroupSize} zawodników z grupy „{positionLabel(meta, player.position)}”
          (sezon {stats.season}, min. {stats.minMinutes} minut).
        </p>
        {stats.belowMinimumMinutes && (
          <div className="warn">
            Zawodnik rozegrał tylko {stats.minutes} minut – poniżej progu {stats.minMinutes}.
            Wartości /90 przy tak małej próbie są mało wiarygodne.
          </div>
        )}
        <div className="metric-groups">
          {[...groups.entries()].map(([group, metrics]) => (
            <div key={group} className="metric-group">
              <h3>{group}</h3>
              <table className="metrics">
                <tbody>
                  {metrics.map((m) => (
                    <tr key={m.key}>
                      <td>{m.label}</td>
                      <td className="num value">
                        {m.value == null ? <span className="muted">brak</span> : formatNumber(m.value, m.decimals)}
                        <span className="unit"> {m.unit}</span>
                      </td>
                      <td className="pct-cell"><PercentileBar percentile={m.percentile} /></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          ))}
        </div>
      </section>

      <div className="stats-grid">
        <section className="card">
          <h2>Profil percentylowy</h2>
          <RadarProfile metrics={stats.metrics} keys={player.radarKeys} />
        </section>
        {aside}
      </div>
    </>
  )
}

function Tile({ label, value, marker }: { label: string; value: string | number; marker?: 'yellow' | 'red' }) {
  return (
    <div className="tile card">
      <div className="tile-value">
       {marker && <span className={`card-marker ${marker}`} aria-hidden="true" />}
       {value}
      </div>
      <div className="tile-label">{label}</div>
    </div>
  )
}
