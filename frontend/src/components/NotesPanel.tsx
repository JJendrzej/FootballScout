import { useEffect, useState, type FormEvent } from 'react'
import { api, ApiError } from '../api'
import { useAuth } from '../auth/AuthContext'
import { formatDateTime } from '../format'
import type { Note } from '../types'

const RATINGS = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10]

export function NotesPanel({ playerId }: { playerId: number }) {
  const { canModify } = useAuth()
  const [notes, setNotes] = useState<Note[]>([])
  const [content, setContent] = useState('')
  const [rating, setRating] = useState<number | null>(null)
  const [editingId, setEditingId] = useState<number | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)

  useEffect(() => {
    api.notes(playerId).then(setNotes).catch((e: Error) => setError(e.message))
  }, [playerId])

  function resetForm() {
    setContent('')
    setRating(null)
    setEditingId(null)
  }

  async function submit(e: FormEvent) {
    e.preventDefault()
    if (!content.trim()) return
    setSaving(true)
    setError(null)
    try {
      const dto = { content, rating }
      if (editingId == null) {
        const created = await api.addNote(playerId, dto)
        setNotes((n) => [created, ...n])
      } else {
        const updated = await api.updateNote(editingId, dto)
        setNotes((n) => n.map((x) => (x.id === updated.id ? updated : x)))
      }
      resetForm()
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Nie udało się zapisać notatki')
    } finally {
      setSaving(false)
    }
  }

  function startEdit(note: Note) {
    setEditingId(note.id)
    setContent(note.content)
    setRating(note.rating)
  }

  async function remove(id: number) {
    if (!window.confirm('Usunąć notatkę?')) return
    await api.deleteNote(id)
    setNotes((n) => n.filter((x) => x.id !== id))
    if (editingId === id) resetForm()
  }

  return (
    <section className="card">
      <h2>Notatki skauta</h2>

      <form className="note-form" onSubmit={submit}>
        <textarea value={content} onChange={(e) => setContent(e.target.value)} rows={3}
          placeholder="Obserwacje z meczu: rywal, występ, co zwróciło uwagę..." maxLength={4000} />
        <div className="note-form-row">
          <label>
            Ocena&nbsp;
            <select value={rating ?? ''} onChange={(e) => setRating(e.target.value ? Number(e.target.value) : null)}>
              <option value="">—</option>
              {RATINGS.map((r) => <option key={r} value={r}>{r}/10</option>)}
            </select>
          </label>
          <div className="spacer" />
          {editingId != null && <button type="button" className="btn ghost" onClick={resetForm}>Anuluj</button>}
          <button type="submit" className="btn primary" disabled={saving || !content.trim()}>
            {editingId == null ? 'Dodaj notatkę' : 'Zapisz zmiany'}
          </button>
        </div>
      </form>

      {error && <div className="state error">{error}</div>}

      {notes.length === 0 ? (
        <p className="muted">Brak notatek.</p>
      ) : (
        <ul className="notes">
          {notes.map((n) => (
            <li key={n.id} className={editingId === n.id ? 'editing' : ''}>
              <div className="note-head">
                <span className="muted">
                  {n.authorName && <strong className="note-author">{n.authorName}</strong>}
                  {formatDateTime(n.createdAt)}
                </span>
                {n.rating != null && <span className="rating">{n.rating}/10</span>}
                <div className="spacer" />
                {canModify(n.authorId) && <>
                  <button className="link-btn" onClick={() => startEdit(n)}>Edytuj</button>
                  <button className="link-btn danger" onClick={() => remove(n.id)}>Usuń</button>
                </>}
              </div>
              <p>{n.content}</p>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
