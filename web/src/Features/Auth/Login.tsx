import { useState, type FormEvent } from 'react'
import { Navigate, useNavigate } from 'react-router'
import { ApiError } from '../../api'
import { useAuth } from './Auth-context'

export function LoginPage() {
    const { user, loading, login } = useAuth()
    const navigate = useNavigate()
    const [email, setEmail] = useState('')
    const [password, setPassword] = useState('')
    const [error, setError] = useState<string | null>(null)
    const [submitting, setSubmitting] = useState(false)

    if (!loading && user) return <Navigate to="/" replace />

    async function handleSubmit(e: FormEvent) {
        e.preventDefault()
        setError(null)
        setSubmitting(true)
        try {
            await login(email.trim(), password)
            navigate('/', { replace: true })
        } catch (err) {
            // 401 carries the API's deliberately vague "Incorrect email or password."
            setError(err instanceof ApiError ? err.message : 'Could not reach the service. Please try again.')
        } finally {
            setSubmitting(false)
        }
    }

    return (
        <form className="card narrow" onSubmit={handleSubmit}>
            <h1>Sign in</h1>
            {error && (
                <p role="alert" className="error">
                    {error}
                </p>
            )}
            <label>
                Email
                <input type="email" autoComplete="username" required value={email} onChange={(e) => setEmail(e.target.value)} />
            </label>
            <label>
                Password
                <input
                    type="password"
                    autoComplete="current-password"
                    required
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                />
            </label>
            <button type="submit" disabled={submitting}>
                {submitting ? 'Signing in...' : 'Sign in'}
            </button>
        </form>
    )
}