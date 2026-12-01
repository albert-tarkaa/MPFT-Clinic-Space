import { useState } from 'react'
import { Link } from 'react-router'
import { useApi } from '../../libs/useApi'
import { formatDateTime } from '../../libs/format'
import { StatusBadge } from './StatusBadge'
import type { PagedResult, RequestStatus, RequestSummary } from '../../libs/Request/types'

const PAGE_SIZE = 20

// The sort names the API accepts (anything else is a 400).
type SortKey = 'created' | 'start' | 'status' | 'requester'

export function AdminRequestsPage() {
    const [status, setStatus] = useState<RequestStatus | ''>('')
    const [sort, setSort] = useState<SortKey>('created')
    const [desc, setDesc] = useState(true)
    const [page, setPage] = useState(1)

    const query = new URLSearchParams({ sort, desc: String(desc), page: String(page), pageSize: String(PAGE_SIZE) })
    if (status) query.set('status', status)

    const { data, error, loading } = useApi<PagedResult<RequestSummary>>(`/api/requests?${query}`)
    const totalPages = data ? Math.max(1, Math.ceil(data.total / data.pageSize)) : 1

    // Clicking the active column flips the direction; clicking another column sorts by it.
    function sortBy(key: SortKey) {
        if (key === sort) setDesc(!desc)
        else {
            setSort(key)
            setDesc(false)
        }
        setPage(1)
    }

    function header(key: SortKey, label: string) {
        const active = sort === key
        return (
            <th aria-sort={active ? (desc ? 'descending' : 'ascending') : 'none'}>
                <button type="button" className="sort" onClick={() => sortBy(key)}>
                    {label} {active ? (desc ? '\u25BC' : '\u25B2') : ''}
                </button>
            </th>
        )
    }

    return (
        <>
            <div className="page-head">
                <h1>All requests</h1>
                <label className="filter">
                    Status
                    <select
                        value={status}
                        onChange={(e) => {
                            setStatus(e.target.value as RequestStatus | '')
                            setPage(1) // a filter changes the result set, so go back to the first page
                        }}
                    >
                        <option value="">All</option>
                        <option value="Submitted">Submitted</option>
                        <option value="Accepted">Accepted</option>
                        <option value="Rejected">Rejected</option>
                    </select>
                </label>
            </div>

            {loading && <p className="muted">Loading...</p>}
            {error && (
                <p role="alert" className="error">
                    {error}
                </p>
            )}

            {data && data.items.length === 0 && <p>No requests match.</p>}

            {data && data.items.length > 0 && (
                <>
                    <table>
                        <thead>
                            <tr>
                                {header('requester', 'Requester')}
                                <th>Location</th>
                                {header('start', 'Start')}
                                <th>End</th>
                                {header('status', 'Status')}
                                {header('created', 'Submitted')}
                            </tr>
                        </thead>
                        <tbody>
                            {data.items.map((r) => (
                                <tr key={r.id}>
                                    <td>
                                        <Link to={`/admin/requests/${r.id}`}>{r.requesterName}</Link>
                                    </td>
                                    <td>
                                        {r.building}, {r.site}
                                        <div className="muted">{r.region}</div>
                                    </td>
                                    <td>{formatDateTime(r.startUtc)}</td>
                                    <td>{formatDateTime(r.endUtc)}</td>
                                    <td>
                                        <StatusBadge status={r.status} />
                                    </td>
                                    <td>{formatDateTime(r.createdAtUtc)}</td>
                                </tr>
                            ))}
                        </tbody>
                    </table>

                    <div className="pager">
                        <button type="button" disabled={page <= 1} onClick={() => setPage(page - 1)}>
                            Previous
                        </button>
                        <span>
                            Page {page} of {totalPages} ({data.total} requests)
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