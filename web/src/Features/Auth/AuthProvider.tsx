import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { api } from '../../api'
import { AuthContext, type AuthState } from './Auth-context'
import type { Session, User } from '../../libs/User/types'

export function AuthProvider({ children }: { children: ReactNode }) {
    const [user, setUser] = useState<User | null>(null)
    const [loading, setLoading] = useState(true)

    useEffect(() => {
        let cancelled = false
        api<User>('/api/auth/me')
            .then((me) => !cancelled && setUser(me))
            .catch(() => !cancelled && setUser(null))
            .finally(() => !cancelled && setLoading(false))
        return () => {
            cancelled = true
        }
    }, [])

    const login = useCallback(async (email: string, password: string) => {
        const session = await api<Session>('/api/auth/login',
            { method: 'POST', body: { email, password } })
        setUser(session.user) 
    }, [])

    const logout = useCallback(async () => {
        await api('/api/auth/logout', { method: 'POST' }) 
        setUser(null)
    }, [])

    const value = useMemo<AuthState>(() => ({ user, loading, login, logout }), [user, loading, login, logout])
    
    return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}