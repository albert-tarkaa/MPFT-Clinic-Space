import { Navigate, Route, Routes } from 'react-router'
import { AuthProvider } from './Features/Auth/AuthProvider'
import { useAuth } from './Features/Auth/Auth-context'
import { Layout } from './Components/Layout'
import { RequireRole } from './Features/Auth/RequireRole'
import { LoginPage } from './Features/Auth/Login'
import { AdminRequestsPage, MyRequestsPage } from './Pages/PlaceHolders'

// "/" sends each person to their own area.
function Home() {
  const { user, loading } = useAuth()
  if (loading) return <p className="muted">Loading...</p>
  if (!user) return <Navigate to="/login" replace />
  return <Navigate to={user.role === 'Admin' ? '/admin' : '/requests'} replace />
}

export default function App() {
  return (
    <AuthProvider>
      <Routes>
        <Route element={<Layout />}>
          <Route path="/" element={<Home />} />
          <Route path="/login" element={<LoginPage />} />
          <Route element={<RequireRole role="Requester" />}>
            <Route path="/requests" element={<MyRequestsPage />} />
          </Route>
          <Route element={<RequireRole role="Admin" />}>
            <Route path="/admin" element={<AdminRequestsPage />} />
          </Route>
          <Route path="*" element={<Navigate to="/" replace />} />
        </Route>
      </Routes>
    </AuthProvider>
  )
}