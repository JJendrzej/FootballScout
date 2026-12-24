import type { ReactNode } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import { useAuth } from './AuthContext'

/**niezalogowany -> /login (zapamiętuje skąd przyszedł); admin -> tylko dla administratora*/
export function RequireAuth({ admin = false, children }: { admin?: boolean; children: ReactNode }) {
  const { user, isAdmin } = useAuth()
  const location = useLocation()

  if (!user) return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />
  if (admin && !isAdmin) return <Navigate to="/players" replace />
  return children
}