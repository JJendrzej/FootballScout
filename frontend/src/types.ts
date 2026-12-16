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
  teamId: number | null
  teamName: string | null
  nationality: string | null
  source: DataSource
  isWatched: boolean
  matches: number | null
  minutes: number | null
  goals: number | null
  assists: number | null
  xgP90: number | null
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
  marketValueEur: number | null
  photoUrl: string | null
  source: DataSource
  externalId: string | null
  isWatched: boolean
  createdAt: string
  updatedAt: string
  stats: SeasonStats | null
  radarKeys: string[]
}

export interface PlayerUpsert {
  firstName: string
  lastName: string
  position: Position | null
  foot: PreferredFoot | null
  birthDate: string | null
  nationality: string | null
  heightCm: number | null
  teamId: number | null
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
}

export interface NoteUpsert {
  content: string
  rating: number | null
}
