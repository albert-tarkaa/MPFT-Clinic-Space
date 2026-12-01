import { Navigate, Route, Routes } from 'react-router'
import { AuthProvider } from './Features/Auth/AuthProvider'
import { useAuth } from './Features/Auth/Auth-context'
import { Layout } from './Components/Layout'
import { RequireRole } from './Features/Auth/RequireRole'
import { LoginPage } from './Features/Auth/Login'
import { RequestDetailPage } from './Features/Requests/RequestDetailPage'
import { NewRequestPage } from './Features/Requests/NewRequestPage'
import { MyRequestsPage } from './Features/Requests/MyRequestsPage'
import { AdminRequestsPage } from './Features/Requests/AdminRequestsPage'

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
            <Route path="/requests/new" element={<NewRequestPage />} />
            <Route path="/requests/:id" element={<RequestDetailPage backTo="/requests" />} />
          </Route>
          <Route element={<RequireRole role="Admin" />}>
            <Route path="/admin" element={<AdminRequestsPage />} />
            <Route path="/admin/requests/:id" element={<RequestDetailPage backTo="/admin" canDecide />} />
          </Route>
          <Route path="*" element={<Navigate to="/" replace />} />
        </Route>
      </Routes>
    </AuthProvider>
  )
}