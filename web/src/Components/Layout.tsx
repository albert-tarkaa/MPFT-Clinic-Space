import { Outlet, useNavigate } from 'react-router'
import { useAuth } from '../Features/Auth/Auth-context'

export function Layout() {
    const { user, logout } = useAuth()
    const navigate = useNavigate()

    async function handleLogout() {
        await logout()
        navigate('/login', { replace: true })
    }

    return (
        <>
            <header className="topbar">
                <strong>MPFT Clinic Space</strong>
                {user && (
                    <div className="who">
                        <span className="user">
                            {user.name} <span className="badge">{user.role}</span>
                        </span>
                        <button type="button" className="link" onClick={handleLogout}>
                            Sign out
                        </button>
                    </div>
                )}
            </header>
            <main>
                <Outlet />
            </main>
        </>
    )
}