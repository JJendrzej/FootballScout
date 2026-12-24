import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react'
import { api, onUnauthorized, session as storage } from '../api'
import type { AuthResponse, User } from '../types'

interface AuthState {
  user: User | null
  isAdmin: boolean
  /**czy zalogowany może zmienić wpis tego autora: autor albo admin*/
  canModify: (authorId: number | null) => boolean
  login: (userName: string, password: string) => Promise<void>
  logout: () => void
}

const AuthContext = createContext<AuthState | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<AuthResponse | null>(storage.load)

  const logout = useCallback(() => {
    storage.clear()
    setSession(null)
  }, [])

  //401 z API (zły token lub wygasł) -> wylogowanie
  useEffect(() => {
    onUnauthorized(logout)
    return () => onUnauthorized(null)
  }, [logout])

  //wylogowanie dokładnie w chwili wygaśnięcia tokenu, także gdy użytkownik nic nie klika
  useEffect(() => {
    if (!session) return
    const ms = new Date(session.expiresAt).getTime() - Date.now()
    const timer = setTimeout(logout, Math.max(ms, 0))
    return () => clearTimeout(timer)
  }, [session, logout])

  const login = useCallback(async (userName: string, password: string) => {
    const result = await api.login({ userName, password })
    storage.save(result)
    setSession(result)
  }, [])

  const user = session?.user ?? null
  const isAdmin = user?.roles.includes('Admin') ?? false
  const canModify = (authorId: number | null) => isAdmin || (user !== null && authorId === user.id)
  const value: AuthState = { user, isAdmin, canModify, login, logout }
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth(): AuthState {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth musi być użyty wewnątrz <AuthProvider>')
  return ctx
}