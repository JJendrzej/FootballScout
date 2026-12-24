import { BrowserRouter, Link, NavLink, Navigate, Outlet, Route, Routes } from 'react-router-dom'
import { AuthProvider, useAuth } from './auth/AuthContext'
import { RequireAuth } from './auth/RequireAuth'
import { LoginPage } from './pages/LoginPage'
import { PlayersPage } from './pages/PlayersPage'
import { PlayerDetailPage } from './pages/PlayerDetailPage'
import { PlayerFormPage } from './pages/PlayerFormPage'
import { UsersPage } from './pages/UsersPage'

export default function App() {
  return (
    <BrowserRouter>
      <AuthProvider>
        <Routes>
          <Route path="/login" element={<LoginPage />} />
 
          <Route element={<RequireAuth><Layout /></RequireAuth>}>
            <Route path="/" element={<Navigate to="/players" replace />} />
            <Route path="/players" element={<PlayersPage key="base" mode="base" />} />
            <Route path="/my-players" element={<PlayersPage key="manual" mode="manual" />} />
            <Route path="/watchlist" element={<PlayersPage key="watched" mode="watched" />} />
            <Route path="/players/new" element={<PlayerFormPage key="new" />} />
            <Route path="/players/:id" element={<PlayerDetailPage />} />
            <Route path="/players/:id/edit" element={<PlayerFormPage key="edit" />} />
            <Route path="/users" element={<RequireAuth admin><UsersPage /></RequireAuth>} />
            <Route path="*" element={<div className="state">Nie znaleziono strony. <Link to="/players">Wróć do listy</Link></div>} />
          </Route>
        </Routes>
      </AuthProvider>
    </BrowserRouter>
  )
}
 
/**układ stron po zalogowaniu*/
function Layout() {
  const { user, isAdmin, logout } = useAuth()
 
  return (
    <>
      <header className="topbar">
        <div className="topbar-inner">
          <Link to="/players" className="brand">
            <span className="brand-mark" aria-hidden></span> ScoutApp
          </Link>
          <nav>
            <NavLink to="/players" end>Baza</NavLink>
            <NavLink to="/my-players">Dodani</NavLink>
            <NavLink to="/watchlist">Obserwowani</NavLink>
            {isAdmin && <NavLink to="/users">Użytkownicy</NavLink>}
          </nav>
          <div className="user-menu">
            <span className="user-name">{user?.displayName}</span>
            <button type="button" className="btn logout" onClick={logout}>Wyloguj</button>
          </div>
        </div>
      </header>

      <main className="container">
        <Outlet />
      </main>

      <footer className="footer container">
      </footer>
    </>
  )
}
