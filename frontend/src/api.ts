import type {
  Meta, Note, NoteUpsert, PagedResult, PlayerDetail, PlayerListItem, PlayerMatch, PlayerUpsert, Team, ScoutReport, ScoutReportUpsert, AuthResponse, User, UserCreate
} from './types'

const BASE: string = import.meta.env.VITE_API_URL ?? '/api'

//sesja w localStorage, żeby przetrwała odświeżenie
const SESSION_KEY = 'scoutapp.session'
 
export const session = {
  /**sesja albo null, gdy brak lub token wygasł*/
  load(): AuthResponse | null {
    try {
      const s = JSON.parse(localStorage.getItem(SESSION_KEY) ?? 'null') as AuthResponse | null
      if (s && new Date(s.expiresAt).getTime() > Date.now()) return s
    } catch { /* uszkodzony wpis traktowany jako brak sesji*/ }
    localStorage.removeItem(SESSION_KEY)
    return null
  },
  save: (s: AuthResponse) => localStorage.setItem(SESSION_KEY, JSON.stringify(s)),
  clear: () => localStorage.removeItem(SESSION_KEY),
}

export class ApiError extends Error {
  status: number
  fieldErrors: Record<string, string[]>

  constructor(message: string, status: number, fieldErrors: Record<string, string[]> = {}) {
    super(message)
    this.status = status
    this.fieldErrors = fieldErrors
  }
}

/**błąd HTTP jako ApiError z komunikatem z ProblemDetails*/
async function toApiError(res: Response): Promise<ApiError> {
  let message = `${res.status} ${res.statusText}`
  let fieldErrors: Record<string, string[]> = {}
  try {
    //.NET Core zwraca błędy jako ProblemDetails / ValidationProblemDetails
    const body = await res.json()
    message = body.detail ?? body.title ?? message
    if (body.errors) fieldErrors = body.errors
  } catch {
  }
  return new ApiError(message, res.status, fieldErrors)
}

//wywoływane przy 401 na zalogowanym użytkowniku (ustawia AuthProvider -> wylogowanie)
let unauthorizedHandler: (() => void) | null = null

export function onUnauthorized(handler: (() => void) | null): void {
  unauthorizedHandler = handler
}

async function send(path: string, init?: RequestInit): Promise<Response> {
  const token = session.load()?.token
  const res = await fetch(BASE + path, {
    ...init,
    headers: { ...(token ? { Authorization: `Bearer ${token}` } : {}), ...(init?.headers ?? {}) },
  })

  //401 przy logowaniu to zwykły błąd formularza, wylogowuje tylko, gdy był token
  if (res.status === 401 && token) unauthorizedHandler?.()
  if (!res.ok) throw await toApiError(res)
  return res
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const res = await send(path, {
    ...init,
    headers: { 'Content-Type': 'application/json', ...(init?.headers ?? {}) },
  })

  if (res.status === 204) return undefined as T
  return (await res.json()) as T
}

/**nazwa pliku z nagłówka Content-Disposition (np. attachment; filename=raport-kane-harry.pdf)*/
function fileNameFrom(header: string | null): string | null {
  const match = header?.match(/filename\*?=(?:UTF-8'')?"?([^";]+)"?/i)
  return match ? decodeURIComponent(match[1]) : null
}

/** Pobiera plik przez fetch i zapisuje go w przeglądarce*/
async function download(path: string, fallbackName: string): Promise<void> {
  const res = await send(path)

  const url = URL.createObjectURL(await res.blob())
  const link = document.createElement('a')
  link.href = url
  link.download = fileNameFrom(res.headers.get('Content-Disposition')) ?? fallbackName
  document.body.appendChild(link)
  link.click()
  link.remove()
  setTimeout(() => URL.revokeObjectURL(url), 1000)
}
type QueryValue = string | number | boolean | null | undefined

function toQuery(params: Record<string, QueryValue>): string {
  const qs = new URLSearchParams()
  for (const [k, v] of Object.entries(params)) {
    if (v !== undefined && v !== null && v !== '' && v !== false) qs.set(k, String(v))
  }
  const s = qs.toString()
  return s ? `?${s}` : ''
}

export const api = {
    login: (dto: { userName: string; password: string }) =>
    request<AuthResponse>('/auth/login', { method: 'POST', body: JSON.stringify(dto) }),

  users: () => request<User[]>('/users'),
  createUser: (dto: UserCreate) => request<User>('/users', { method: 'POST', body: JSON.stringify(dto) }),
  setUserPassword: (id: number, password: string) =>
    request<void>(`/users/${id}/password`, { method: 'PUT', body: JSON.stringify({ password }) }),
  setUserBlocked: (id: number, blocked: boolean) =>
    request<void>(`/users/${id}/${blocked ? 'block' : 'unblock'}`, { method: 'POST' }),

  meta: () => request<Meta>('/meta'),
  teams: () => request<Team[]>('/teams'),

  players: (params: Record<string, QueryValue>) =>
    request<PagedResult<PlayerListItem>>('/players' + toQuery(params)),
  player: (id: number) => request<PlayerDetail>(`/players/${id}`),
  playerMatches: (id: number) => request<PlayerMatch[]>(`/players/${id}/matches`),
  createPlayer: (dto: PlayerUpsert) =>
    request<{ id: number }>('/players', { method: 'POST', body: JSON.stringify(dto) }),
  updatePlayer: (id: number, dto: PlayerUpsert) =>
    request<void>(`/players/${id}`, { method: 'PUT', body: JSON.stringify(dto) }),
  deletePlayer: (id: number) => request<void>(`/players/${id}`, { method: 'DELETE' }),

  watch: (id: number) => request<void>(`/players/${id}/watchlist`, { method: 'PUT' }),
  unwatch: (id: number) => request<void>(`/players/${id}/watchlist`, { method: 'DELETE' }),

  notes: (playerId: number) => request<Note[]>(`/players/${playerId}/notes`),
  addNote: (playerId: number, dto: NoteUpsert) =>
    request<Note>(`/players/${playerId}/notes`, { method: 'POST', body: JSON.stringify(dto) }),
  updateNote: (id: number, dto: NoteUpsert) =>
    request<Note>(`/notes/${id}`, { method: 'PUT', body: JSON.stringify(dto) }),
  deleteNote: (id: number) => request<void>(`/notes/${id}`, { method: 'DELETE' }),

  saveReport: (playerId: number, dto: ScoutReportUpsert) =>
    request<ScoutReport>(`/players/${playerId}/report`, { method: 'PUT', body: JSON.stringify(dto) }),

  downloadPlayerPdf: (playerId: number) => download(`/players/${playerId}/pdf`, `raport-${playerId}.pdf`),
}
