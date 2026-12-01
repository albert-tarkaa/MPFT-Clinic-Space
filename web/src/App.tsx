import { useEffect, useState } from 'react'
import { api, ApiError } from './api'

// Step 1 only: proves the page can reach the API through the proxy. Replaced by the real app in step 2.
export default function App() {
  const [status, setStatus] = useState('checking...')

  useEffect(() => {
    api('/api/auth/me')
      .then(() => setStatus('API reachable, signed in'))
      .catch((e: { status: number }) =>
        setStatus(e instanceof ApiError && e.status === 401 ? 'API reachable, not signed in (401)' : 'API not reachable'),
      )
  }, [])

  return (
    <main>
      <h1>MPFT Clinic Space</h1>
      <p>{status}</p>
    </main>
  )
}