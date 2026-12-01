// Mirrors the API's JSON. Enums arrive as their names ("Requester"), because the API uses JsonStringEnumConverter.
export type Role = 'Requester' | 'Admin'

export interface User {
    id: number
    name: string
    email: string
    role: Role
}

export interface Session {
    expiresAtUtc: string
    user: User
}