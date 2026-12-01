// Mirrors the API's JSON (Contracts/RequestDtos.cs and LocationDtos.cs).
export type RequestStatus = 'Submitted' | 'Accepted' | 'Rejected'

export interface Building {
    id: number
    name: string
}
export interface Site {
    id: number
    name: string
    buildings: Building[]
}
export interface Region {
    id: number
    name: string
    sites: Site[]
}

export interface RequestSummary {
    id: number
    status: RequestStatus
    requesterName: string
    region: string
    site: string
    building: string
    startUtc: string
    endUtc: string
    createdAtUtc: string
}

export interface RequestDetail {
    id: number
    status: RequestStatus
    requesterName: string
    requesterEmail: string
    costCode: string
    budgetHolderName: string
    budgetHolderEmail: string
    region: string
    site: string
    building: string
    startUtc: string
    endUtc: string
    sinkRequired: boolean
    clinicalCouchRequired: boolean
    additionalRequirements: string | null
    termsAcceptedAtUtc: string
    reviewedByName: string | null
    reviewedAtUtc: string | null
    createdAtUtc: string
}

export interface PagedResult<T> {
    items: T[]
    total: number
    page: number
    pageSize: number
}

export interface CreateRequest {
    costCode: string
    budgetHolderName: string
    budgetHolderEmail: string
    buildingId: number
    startTime: string
    endTime: string
    sinkRequired: boolean
    clinicalCouchRequired: boolean
    additionalRequirements: string | null
    acceptedTerms: boolean
}