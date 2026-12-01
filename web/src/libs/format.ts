// The API sends UTC; people read their own local time.
export function formatDateTime(utc: string): string {
    return new Date(utc).toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' })
}