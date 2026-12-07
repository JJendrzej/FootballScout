import { useEffect, useState } from 'react'
import { api } from './api'
import type { Meta, Team } from './types'

//Słowniki ładowane raz na sesję i współdzielone przez wszystkie strony
let metaPromise: Promise<Meta> | null = null
let teamsPromise: Promise<Team[]> | null = null

export function useMeta(): Meta | null {
  const [meta, setMeta] = useState<Meta | null>(null)
  useEffect(() => {
    metaPromise ??= api.meta()
    metaPromise.then(setMeta).catch(() => { metaPromise = null })
  }, [])
  return meta
}

export function useTeams(): Team[] {
  const [teams, setTeams] = useState<Team[]>([])
  useEffect(() => {
    teamsPromise ??= api.teams()
    teamsPromise.then(setTeams).catch(() => { teamsPromise = null })
  }, [])
  return teams
}

/**Wartość opóźniona – do wyszukiwania w trakcie pisania*/
export function useDebounced<T>(value: T, delayMs = 300): T {
  const [debounced, setDebounced] = useState(value)
  useEffect(() => {
    const t = setTimeout(() => setDebounced(value), delayMs)
    return () => clearTimeout(t)
  }, [value, delayMs])
  return debounced
}
