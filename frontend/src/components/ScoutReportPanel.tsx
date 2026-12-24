import { useState, type FormEvent } from 'react'
import { api, ApiError } from '../api'
import { formatDate, formatDateTime } from '../format'
import type { ReportRatingKey, ScoutReport, ScoutReportUpsert } from '../types'
import { RatingRadar } from './RatingRadar'

/**Kategorie ocen raportu skauta (kolejność = kolejność osi radaru)*/
export const REPORT_RATINGS: { key: ReportRatingKey; label: string; hint: string }[] = [
  { key: 'technique', label: 'Technika', hint: 'przyjęcie, podanie, drybling' },
  { key: 'speed', label: 'Szybkość', hint: 'start, szybkość z piłką i bez' },
  { key: 'physical', label: 'Fizyczność', hint: 'siła, wytrzymałość, gra w powietrzu' },
  { key: 'decisionMaking', label: 'Decyzje', hint: 'decyzje z piłką i ustawienie bez niej' },
  { key: 'potential', label: 'Potencjał', hint: 'na ile może się jeszcze rozwinąć' },
]

const RATING_VALUES = [1, 2, 3, 4, 5]

const EMPTY: ScoutReportUpsert = {
  observedMatch: null, observedOn: null,
  technique: null, speed: null, physical: null, decisionMaking: null, potential: null,
  strengths: null, weaknesses: null, summary: null,
}

const TEXT_FIELDS: { key: 'strengths' | 'weaknesses' | 'summary'; label: string; placeholder: string }[] = [
  { key: 'strengths', label: 'Mocne strony', placeholder: 'np. szybki, dobre dośrodkowania lewą nogą' },
  { key: 'weaknesses', label: 'Słabe strony', placeholder: 'np. przegrywa pojedynki w powietrzu' },
  { key: 'summary', label: 'Podsumowanie / rekomendacja', placeholder: 'np. warto obejrzeć jeszcze 2–3 mecze' },
]

/**Raport skauta dodanego zawodnika: radar ocen 1-5 i opis; edycja w miejscu*/
export function ScoutReportPanel({ playerId, initial, readOnly = false }: {
  playerId: number
  initial: ScoutReport | null
  /**zawodnik innego skauta - uzytkownik nie moze edytowac(edytuje autor albo admin)*/
  readOnly?: boolean
}) {
  const [report, setReport] = useState<ScoutReport | null>(initial)
  const [editing, setEditing] = useState(false)
  const [form, setForm] = useState<ScoutReportUpsert>(initial ?? EMPTY)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [fieldErrors, setFieldErrors] = useState<Record<string, string[]>>({})

  function startEdit() {
    setForm(report ?? EMPTY)
    setError(null)
    setFieldErrors({})
    setEditing(true)
  }

  async function submit(e: FormEvent) {
    e.preventDefault()
    setSaving(true)
    setError(null)
    setFieldErrors({})
    try {
      setReport(await api.saveReport(playerId, form))
      setEditing(false)
    } catch (err) {
      if (err instanceof ApiError) {
        setError(err.message)
        setFieldErrors(err.fieldErrors)
      } else setError('Nie udało się zapisać raportu')
    } finally {
      setSaving(false)
    }
  }

  //.NET zwraca klucze błędów w PascalCase lub camelCase, sprawdzane oba
  const errorFor = (field: string) =>
    (fieldErrors[field] ?? fieldErrors[field[0].toUpperCase() + field.slice(1)] ?? []).join(' ')

  if (editing) {
    return (
      <section className="card">
        <h2>Raport skauta – edycja</h2>
        {error && <div className="state error">{error}</div>}
        <form className="report-form" onSubmit={submit}>
          <div className="report-observation-edit">
            <label className="field">
              <span className="field-label">Obserwowany mecz</span>
              <input value={form.observedMatch ?? ''} maxLength={200} placeholder="np. Lech Poznań – Legia Warszawa"
                onChange={(e) => setForm((f) => ({ ...f, observedMatch: e.target.value || null }))} />
              {errorFor('observedMatch') && <span className="field-error">{errorFor('observedMatch')}</span>}
            </label>
            <label className="field">
              <span className="field-label">Data meczu</span>
              <input type="date" value={form.observedOn ?? ''} max={new Date().toISOString().slice(0, 10)}
                onChange={(e) => setForm((f) => ({ ...f, observedOn: e.target.value || null }))} />
              {errorFor('observedOn') && <span className="field-error">{errorFor('observedOn')}</span>}
            </label>
          </div>
          <div className="report-ratings-edit">
            {REPORT_RATINGS.map((r) => (
              <label key={r.key} className="field">
                <span className="field-label">{r.label}</span>
                <select value={form[r.key] ?? ''}
                  onChange={(e) => setForm((f) => ({ ...f, [r.key]: e.target.value ? Number(e.target.value) : null }))}>
                  <option value="">—</option>
                  {RATING_VALUES.map((v) => <option key={v} value={v}>{v}/5</option>)}
                </select>
                <span className="field-hint">{r.hint}</span>
                {errorFor(r.key) && <span className="field-error">{errorFor(r.key)}</span>}
              </label>
            ))}
          </div>
          {TEXT_FIELDS.map((t) => (
            <label key={t.key} className="field">
              <span className="field-label">{t.label}</span>
              <textarea rows={3} maxLength={2000} placeholder={t.placeholder} value={form[t.key] ?? ''}
                onChange={(e) => setForm((f) => ({ ...f, [t.key]: e.target.value || null }))} />
              {errorFor(t.key) && <span className="field-error">{errorFor(t.key)}</span>}
            </label>
          ))}
          <div className="form-actions">
            <button type="button" className="btn ghost" onClick={() => setEditing(false)}>Anuluj</button>
            <button type="submit" className="btn primary" disabled={saving}>
              {saving ? 'Zapisywanie…' : 'Zapisz raport'}
            </button>
          </div>
        </form>
      </section>
    )
  }

  if (!report) {
    return (
      <section className="card">
        <h2>Raport skauta</h2>
        <p className="muted">
          Raport nie jest jeszcze uzupełniony. Wpisz mecz, na którym obserwowałeś zawodnika,
          oceń go w pięciu kategoriach (1–5) i opisz jego mocne i słabe strony.
        </p>
        {!readOnly && <button className="btn primary" onClick={startEdit}>Uzupełnij raport</button>}
      </section>
    )
  }

  const hasRatings = REPORT_RATINGS.some((r) => report[r.key] != null)

  return (
    <section className="card">
      <div className="report-head">
        <h2>Raport skauta</h2>
        <span className="muted small">Aktualizacja: {formatDateTime(report.updatedAt)}</span>
        <div className="spacer" />
        {!readOnly && <button className="btn ghost" onClick={startEdit}>Edytuj raport</button>}
      </div>
      {(report.observedMatch || report.observedOn) && (
        <p className="report-observation">
          Obserwacja: <strong>{report.observedMatch ?? 'mecz bez nazwy'}</strong>
          {report.observedOn && <> · {formatDate(report.observedOn)}</>}
        </p>
      )}
      <div className="report-grid">
        <div>
          {hasRatings
            ? <RatingRadar items={REPORT_RATINGS.map((r) => ({ label: r.label, value: report[r.key] }))} />
            : <p className="muted">Brak ocen.</p>}
          <ul className="report-ratings">
            {REPORT_RATINGS.map((r) => (
              <li key={r.key}>
                <span>{r.label}</span>
                <strong>{report[r.key] != null ? `${report[r.key]}/5` : '—'}</strong>
              </li>
            ))}
          </ul>
        </div>
        <div className="report-text">
          {TEXT_FIELDS.map((t) => (
            <div key={t.key}>
              <h3>{t.label}</h3>
              {report[t.key] ? <p>{report[t.key]}</p> : <p className="muted">—</p>}
            </div>
          ))}
        </div>
      </div>
    </section>
  )
}