import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { useApi } from '../../libs/useApi'
import { formatDateTime } from '../../libs/format'
import { DecisionPanel } from './DecisionPanel'
import { StatusBadge } from './StatusBadge'
import type { RequestDetail } from '../../libs/Request/types'

const yesNo = (v: boolean) => (v ? 'Yes' : 'No')

export function RequestDetailPage({ backTo, canDecide = false }: { backTo: string; canDecide?: boolean }) {
    const { id } = useParams()
    const { data, error, loading } = useApi<RequestDetail>(`/api/requests/${id}`)
    // After a decision the API returns the updated request; show that instead of the copy we loaded.
    const [decided, setDecided] = useState<RequestDetail | null>(null)
    const r = decided ?? data

    return (
        <>
            <p>
                <Link to={backTo}>&larr; Back to requests</Link>
            </p>

            {loading && <p className="muted">Loading...</p>}
            {error && (
                <p role="alert" className="error">
                    {error}
                </p>
            )}

            {r && (
                <div className="card">
                    <div className="page-head">
                        <h1>Request #{r.id}</h1>
                        <StatusBadge status={r.status} />
                    </div>

                    <table className="detail"><tbody>
                        <tr><th scope="row">Requested by</th><td>
                            {r.requesterName} ({r.requesterEmail})
                        </td></tr>
                        <tr><th scope="row">Location</th><td>
                            {r.building}, {r.site}, {r.region}
                        </td></tr>
                        <tr><th scope="row">Start</th><td>{formatDateTime(r.startUtc)}</td></tr>
                        <tr><th scope="row">End</th><td>{formatDateTime(r.endUtc)}</td></tr>
                        <tr><th scope="row">Cost code</th><td>{r.costCode}</td></tr>
                        <tr><th scope="row">Budget holder</th><td>
                            {r.budgetHolderName} ({r.budgetHolderEmail})
                        </td></tr>
                        <tr><th scope="row">Sink required</th><td>{yesNo(r.sinkRequired)}</td></tr>
                        <tr><th scope="row">Clinical couch required</th><td>{yesNo(r.clinicalCouchRequired)}</td></tr>
                        <tr><th scope="row">Additional requirements</th><td>{r.additionalRequirements || 'None'}</td></tr>
                        <tr><th scope="row">Terms accepted</th><td>{formatDateTime(r.termsAcceptedAtUtc)}</td></tr>
                        <tr><th scope="row">Submitted</th><td>{formatDateTime(r.createdAtUtc)}</td></tr>
                        {r.reviewedByName && (
                            <>
                                <tr><th scope="row">Reviewed by</th><td>
                                    {r.reviewedByName}
                                    {r.reviewedAtUtc && ` on ${formatDateTime(r.reviewedAtUtc)}`}
                                </td></tr>
                            </>
                        )}
                    </tbody></table>

                    {canDecide && r.status === 'Submitted' && <DecisionPanel id={r.id} onDecided={setDecided} />}
                </div>
            )}
        </>
    )
}