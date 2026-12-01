import { useState } from 'react'
import { ApiError, api } from '../../api'
import type { RequestDetail } from '../../libs/Request/types'

type Decision = 'Accepted' | 'Rejected'

export function DecisionPanel({ id, onDecided }: { id: number; onDecided: (updated: RequestDetail) => void }) {
    const [busy, setBusy] = useState(false)
    const [error, setError] = useState<string | null>(null)

    async function decide(decision: Decision) {
        setBusy(true)
        setError(null)
        try {
            onDecided(await api<RequestDetail>(`/api/requests/${id}/decision`, { method: 'POST', body: { decision } }))
        } catch (err) {
            // 409 = someone else decided it first; the API's message says so.
            setError(err instanceof ApiError ? err.message : 'Could not reach the service. Please try again.')
        } finally {
            setBusy(false)
        }
    }

    return (
        <div className="decision">
            {error && (
                <p role="alert" className="error">
                    {error}
                </p>
            )}
            <button type="button" disabled={busy} onClick={() => decide('Accepted')}>
                Accept
            </button>
            <button type="button" className="reject" disabled={busy} onClick={() => decide('Rejected')}>
                Reject
            </button>
        </div>
    )
}