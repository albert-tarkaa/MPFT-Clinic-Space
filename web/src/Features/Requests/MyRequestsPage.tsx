import { useState } from 'react'
import { Link } from 'react-router'
import { useApi } from '../../libs/useApi'
import { formatDateTime } from '../../libs/format'
import { StatusBadge } from './StatusBadge'
import type { PagedResult, RequestSummary } from '../../libs/Request/types'

const PAGE_SIZE = 20

export function MyRequestsPage() {
    const [page, setPage] = useState(1)
    const { data, error, loading } = useApi<PagedResult<RequestSummary>>(
        `/api/requests/mine?page=${page}&pageSize=${PAGE_SIZE}`,
    )

    const totalPages = data ? Math.max(1, Math.ceil(data.total / data.pageSize)) : 1

    return (
        <>
            <div className="page-head">
                <h1>My requests</h1>
                <Link className="button" to="/requests/new">
                    New request
                </Link>
            </div>

            {loading && <p className="muted">Loading...</p>}
            {error && (
                <p role="alert" className="error">
                    {error}
                </p>
            )}

            {data && data.items.length === 0 && <p>You have not made any requests yet.</p>}

            {data && data.items.length > 0 && (
                <>
                    <table>
                        <thead>
                            <tr>
                                <th>Location</th>
                                <th>Start</th>
                                <th>End</th>
                                <th>Status</th>
                            </tr>
                        </thead>
                        <tbody>
                            {data.items.map((r) => (
                                <tr key={r.id}>
                                    <td>
                                        <Link to={`/requests/${r.id}`}>
                                            {r.building}, {r.site}
                                        </Link>
                                        <div className="muted">{r.region}</div>
                                    </td>
                                    <td>{formatDateTime(r.startUtc)}</td>
                                    <td>{formatDateTime(r.endUtc)}</td>
                                    <td>
                                        <StatusBadge status={r.status} />
                                    </td>
                                </tr>
                            ))}
                        </tbody>
                    </table>

                    <div className="pager">
                        <button type="button" disabled={page <= 1} onClick={() => setPage(page - 1)}>
                            Previous
                        </button>
                        <span>
                            Page {page} of {totalPages}
                        </span>
                        <button type="button" disabled={page >= totalPages} onClick={() => setPage(page + 1)}>
                            Next
                        </button>
                    </div>
                </>
            )}
        </>
    )
}