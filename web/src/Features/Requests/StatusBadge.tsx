import type { RequestStatus } from '../../libs/Request/types'

export function StatusBadge({ status }: { status: RequestStatus }) {
    return <span className={`status status-${status.toLowerCase()}`}>{status}</span>
}