import { Navigate, Outlet } from 'react-router'
import { useAuth } from './Auth-context'
import type { Role } from '../../libs/User/types'

export function RequireRole({ role }: { role: Role }) {
    const { user, loading } = useAuth()
    if (loading) return <p className="muted">Loading...</p>
    if (!user) return <Navigate to="/login" replace />
    if (user.role !== role) return <Navigate to="/" replace />
    return <Outlet />
}