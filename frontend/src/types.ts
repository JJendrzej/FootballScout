export type Position =
  | 'Goalkeeper'
  | 'CentreBack'
  | 'FullBack'
  | 'DefensiveMidfielder'
  | 'CentralMidfielder'
  | 'AttackingMidfielder'
  | 'Winger'
  | 'Forward'

export type DataSource = 'Import' | 'Manual'
export type PreferredFoot = 'Right' | 'Left' | 'Both'

export interface MetricDef {
  key: string
  label: string
  unit: string
  group: string
  decimals: number
  higherIsBetter: boolean
}

export interface Meta {
  currentSeason: string
  minMinutesForPercentiles: number
  showPersonalData: boolean
  positions: { value: Position; label: string; short: string }[]
  detailedPositions: { label: string; short: string; group: Position }[]
  feet: { value: PreferredFoot; label: string }[]
  metrics: MetricDef[]
}

export interface Team {
  id: number
  name: string
  shortName: string
}

export interface PagedResult<T> {
  items: T[]
  total: number
  page: number
  pageSize: number
}

export interface PlayerListItem {
  id: number
  firstName: string
  lastName: string
  position: Position
  detailedPosition: string | null
  teamId: number | null
  teamName: string | null
  nationality: string | null
  source: DataSource
  isWatched: boolean
  matches: number | null
  minutes: number | null
  goals: number | null
  assists: number | null
  reportScore: number | null
}

export interface MetricValue {
  key: string
  label: string
  unit: string
  group: string
  decimals: number
  value: number | null
  percentile: number | null
}

export interface SeasonStats {
  season: string
  competition: string
  matches: number
  minutes: number
  goals: number
  assists: number
  cleanSheets: number
  goalsConceded: number
  yellowCards: number
  redCards: number
  belowMinimumMinutes: boolean
  comparisonGroupSize: number
  minMinutes: number
  metrics: MetricValue[]
}

export interface PlayerDetail {
  id: number
  firstName: string
  lastName: string
  position: Position
  detailedPosition: string | null
  foot: PreferredFoot | null
  birthDate: string | null
  nationality: string | null
  heightCm: number | null
  teamId: number | null
  teamName: string | null
  clubName: string | null
  marketValueEur: number | null
  photoUrl: string | null
  source: DataSource
  externalId: string | null
  isWatched: boolean
  createdAt: string
  updatedAt: string
  createdByUserId: number | null
  createdByName: string | null
  stats: SeasonStats | null
  radarKeys: string[]
  report: ScoutReport | null
}

export type ReportRatingKey = 'technique' | 'speed' | 'physical' | 'decisionMaking' | 'potential'

export interface ScoutReportUpsert {
  observedMatch: string | null
  observedOn: string | null
  technique: number | null
  speed: number | null
  physical: number | null
  decisionMaking: number | null
  potential: number | null
  strengths: string | null
  weaknesses: string | null
  summary: string | null
}

export interface ScoutReport extends ScoutReportUpsert {
  updatedAt: string
}

export interface PlayerUpsert {
  firstName: string
  lastName: string
  position: Position | null
  detailedPosition: string | null
  foot: PreferredFoot | null
  birthDate: string | null
  nationality: string | null
  heightCm: number | null
  teamId: number | null
  clubName: string | null
  marketValueEur: number | null
  photoUrl: string | null
}

export interface Note {
  id: number
  playerId: number
  content: string
  rating: number | null
  createdAt: string
  updatedAt: string
  authorId: number | null
  authorName: string | null
}

export interface NoteUpsert {
  content: string
  rating: number | null
}

export type Role = 'Admin' | 'Scout'
 
export interface User {
  id: number
  userName: string
  displayName: string
  roles: Role[]
  createdAt: string
  isBlocked: boolean
}
 
export interface AuthResponse {
  token: string
  expiresAt: string
  user: User
}
 
export interface UserCreate {
  displayName: string
  userName: string
  password: string
}


export type MatchResult = 'Win' | 'Draw' | 'Loss'

export interface MatchStat {
  key: string
  label: string
  short: string
  group: string | null
  value: number | null
  decimals: number
  unit: string
}

export interface PlayerMatch {
  matchId: number
  date: string
  matchWeek: number | null
  teamName: string
  opponentName: string
  isHome: boolean
  teamScore: number
  opponentScore: number
  result: MatchResult
  minutes: number
  started: boolean
  position: string | null
  goals: number
  assists: number
  yellowCards: number
  redCards: number
  cleanSheet: boolean
  highlights: MatchStat[]
  details: MatchStat[]
}