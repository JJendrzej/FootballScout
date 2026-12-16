import { BrowserRouter, Link, NavLink, Navigate, Route, Routes } from 'react-router-dom'
import { PlayersPage } from './pages/PlayersPage'
import { PlayerDetailPage } from './pages/PlayerDetailPage'
import { PlayerFormPage } from './pages/PlayerFormPage'

export default function App() {
  return (
    <BrowserRouter>
      <header className="topbar">
        <div className="topbar-inner">
          <Link to="/players" className="brand">
            <span className="brand-mark" aria-hidden></span> ScoutApp
          </Link>
          <nav>
            <NavLink to="/players" end>Baza</NavLink>
            <NavLink to="/my-players">Moi zawodnicy</NavLink>
            <NavLink to="/watchlist">Obserwowani</NavLink>
          </nav>
        </div>
      </header>

      <main className="container">
        <Routes>
          <Route path="/" element={<Navigate to="/players" replace />} />
          <Route path="/players" element={<PlayersPage key="base" mode="base" />} />
          <Route path="/my-players" element={<PlayersPage key="manual" mode="manual" />} />
          <Route path="/watchlist" element={<PlayersPage key="watched" mode="watched" />} />
          <Route path="/players/new" element={<PlayerFormPage key="new" />} />
          <Route path="/players/:id" element={<PlayerDetailPage />} />
          <Route path="/players/:id/edit" element={<PlayerFormPage key="edit" />} />
          <Route path="*" element={<div className="state">Nie znaleziono strony. <Link to="/players">Wróć do listy</Link></div>} />
        </Routes>
      </main>

      <footer className="footer container">
      </footer>
    </BrowserRouter>
  )
}
