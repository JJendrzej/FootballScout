import { useEffect, useState, type FormEvent, type ReactNode } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { api, ApiError } from '../api'
import { ErrorBox, Loading } from '../components/Common'
import { useMeta, useTeams } from '../hooks'
import type { PlayerUpsert, PreferredFoot } from '../types'

const EMPTY: PlayerUpsert = {
  firstName: '', lastName: '', position: null, detailedPosition: null, foot: null, birthDate: null,
  nationality: null, heightCm: null, teamId: null, clubName: null, marketValueEur: null, photoUrl: null,
}

export function PlayerFormPage() {
  const { id } = useParams()
  const isEdit = id !== undefined
  const playerId = Number(id)
  const meta = useMeta()
  const teams = useTeams()
  const navigate = useNavigate()

  const [form, setForm] = useState<PlayerUpsert>(EMPTY)
  const [isImported, setIsImported] = useState(false)
    // nowy zawodnik i edycja ręcznego: pola zawsze widoczne; zawodnik z importu: zależnie od flagi
  const showPersonal = (meta?.showPersonalData ?? false) || !isImported
  const [loading, setLoading] = useState(isEdit)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [fieldErrors, setFieldErrors] = useState<Record<string, string[]>>({})

  useEffect(() => {
    if (!isEdit) return
    api.player(playerId)
      .then((p) => {
        setForm({
          firstName: p.firstName, lastName: p.lastName, position: p.position, detailedPosition: p.detailedPosition, foot: p.foot,
          birthDate: p.birthDate, nationality: p.nationality, heightCm: p.heightCm,
          teamId: p.teamId, clubName: p.clubName, marketValueEur: p.marketValueEur, photoUrl: p.photoUrl,
        })
        setIsImported(p.source === 'Import')
      })
      .catch((e: Error) => setError(e.message))
      .finally(() => setLoading(false))
  }, [isEdit, playerId])

  function set<K extends keyof PlayerUpsert>(key: K, value: PlayerUpsert[K]) {
    setForm((f) => ({ ...f, [key]: value }))
  }

  //szczegółowa pozycja wyznacza grupę do filtrów i porównań
  function setDetailedPosition(label: string) {
    const d = meta?.detailedPositions.find((x) => x.label === label)
    setForm((f) => ({ ...f, detailedPosition: d?.label ?? null, position: d?.group ?? null }))
  }

  const num = (v: string) => (v === '' ? null : Number(v))
  const str = (v: string) => (v.trim() === '' ? null : v)

  //.NET zwraca klucze błędów w PascalCase lub camelCase, sprawdzane oba
  const errorFor = (field: string) =>
    (fieldErrors[field] ?? fieldErrors[field[0].toUpperCase() + field.slice(1)] ?? []).join(' ')

  async function submit(e: FormEvent) {
    e.preventDefault()
    setSaving(true)
    setError(null)
    setFieldErrors({})
    try {
      if (isEdit) {
        await api.updatePlayer(playerId, form)
        navigate(`/players/${playerId}`)
      } else {
        const { id: newId } = await api.createPlayer(form)
        navigate(`/players/${newId}`)
      }
    } catch (err) {
      if (err instanceof ApiError) {
        setError(err.message)
        setFieldErrors(err.fieldErrors)
      } else setError('Nie udało się zapisać')
    } finally {
      setSaving(false)
    }
  }

  if (loading) return <Loading />
  const locked = isImported //dane z importu są tylko do odczytu

  return (
    <div className="form-page">
      <Link to={isEdit ? `/players/${playerId}` : '/my-players'} className="back">← Wróć</Link>
      <h1>{isEdit ? 'Edycja zawodnika' : 'Nowy zawodnik'}</h1>

      {locked && (
        <div className="info">
          Ten zawodnik pochodzi z importu danych – imię, nazwisko, pozycja, narodowość i drużyna
          są tylko do odczytu (ponowny import by je nadpisał).
        </div>
      )}
      {error && <ErrorBox message={error} />}

      <form className="card form" onSubmit={submit}>
        <div className="form-grid">
          <Field label="Imię *" error={errorFor('firstName')}>
            <input value={form.firstName} disabled={locked} required maxLength={100}
              onChange={(e) => set('firstName', e.target.value)} />
          </Field>
          <Field label="Nazwisko *" error={errorFor('lastName')}>
            <input value={form.lastName} disabled={locked} required maxLength={100}
              onChange={(e) => set('lastName', e.target.value)} />
          </Field>
          {locked ? (
            <Field label="Pozycja" error={errorFor('position')}>
              <select value={form.position ?? ''} disabled>
                {meta?.positions.map((p) => <option key={p.value} value={p.value}>{p.label}</option>)}
              </select>
            </Field>
          ) : (
            <Field label="Pozycja *" error={errorFor('detailedPosition') || errorFor('position')}>
              <select value={form.detailedPosition ?? ''} required onChange={(e) => setDetailedPosition(e.target.value)}>
                <option value="">— wybierz —</option>
                {meta?.positions.map((g) => (
                  <optgroup key={g.value} label={g.label}>
                    {meta.detailedPositions.filter((d) => d.group === g.value).map((d) => (
                      <option key={d.label} value={d.label}>{d.label}</option>
                    ))}
                  </optgroup>
                ))}
              </select>
            </Field>
          )}
          {showPersonal && (
          <Field label="Lepsza noga" error={errorFor('foot')}>
            <select value={form.foot ?? ''}
              onChange={(e) => set('foot', (e.target.value || null) as PreferredFoot | null)}>
              <option value="">—</option>
              {meta?.feet.map((f) => <option key={f.value} value={f.value}>{f.label}</option>)}
            </select>
          </Field>
          )}
          {showPersonal && (
          <Field label="Data urodzenia" error={errorFor('birthDate')}>
            <input type="date" value={form.birthDate ?? ''}
              onChange={(e) => set('birthDate', str(e.target.value))} />
          </Field>
          )}
          <Field label="Narodowość" error={errorFor('nationality')}>
            <input value={form.nationality ?? ''} disabled={locked} maxLength={80}
              onChange={(e) => set('nationality', str(e.target.value))} />
          </Field>
          {showPersonal && (
          <Field label="Wzrost (cm)" error={errorFor('heightCm')}>
            <input type="number" min={140} max={220} value={form.heightCm ?? ''}
              onChange={(e) => set('heightCm', num(e.target.value))} />
          </Field>
          )}
          {locked ? (
            <Field label="Drużyna" error={errorFor('teamId')}>
             <select value={form.teamId ?? ''} disabled>
               <option value="">—</option>
               {teams.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}
             </select>
            </Field>
          ) : (
            <Field label="Klub" error={errorFor('clubName')}>
              <input value={form.clubName ?? ''} maxLength={120}
              onChange={(e) => set('clubName', str(e.target.value))} />
            </Field>
          )}
          {showPersonal && (
          <Field label="Wartość rynkowa (EUR)" error={errorFor('marketValueEur')}>
            <input type="number" min={0} step={10000} value={form.marketValueEur ?? ''}
              onChange={(e) => set('marketValueEur', num(e.target.value))} />
          </Field>
          )}
          <Field label="Adres zdjęcia (URL)" error={errorFor('photoUrl')}>
            <input type="url" value={form.photoUrl ?? ''} maxLength={500}
              onChange={(e) => set('photoUrl', str(e.target.value))} />
          </Field>
        </div>

        <div className="form-actions">
          <Link to={isEdit ? `/players/${playerId}` : '/my-players'} className="btn ghost">Anuluj</Link>
          <button type="submit" className="btn primary" disabled={saving}>
            {saving ? 'Zapisywanie…' : isEdit ? 'Zapisz zmiany' : 'Dodaj zawodnika'}
          </button>
        </div>
      </form>
    </div>
  )
}

function Field({ label, error, hint, children }: {
  label: string
  error?: string
  hint?: string
  children: ReactNode
}) {
  return (
    <label className={`field ${error ? 'has-error' : ''}`}>
      <span className="field-label">{label}</span>
      {children}
      {hint && !error && <span className="field-hint">{hint}</span>}
      {error && <span className="field-error">{error}</span>}
    </label>
  )
}
