import { useEffect, useState } from 'react'
import { ApiError, api } from '../api'

interface Result<T> {
    data: T | null
    error: string | null
    loading: boolean
}

export function useApi<T>(path: string): Result<T> {
    const [state, setState] = useState<{ path: string; data: T | null; error: string | null }>({
        path: '',
        data: null,
        error: null,
    })

    useEffect(() => {
        let cancelled = false
        api<T>(path)
            .then((data) => !cancelled && setState({ path, data, error: null }))
            .catch(
                (err) =>
                    !cancelled &&
                    setState({ path, data: null, error: err instanceof ApiError ? err.message : 'Could not reach the service.' }),
            )
        return () => {
            cancelled = true
        }
    }, [path])

    const loading = state.path !== path
    return { data: loading ? null : state.data, error: loading ? null : state.error, loading }
}