import { useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { ApiError, api } from '../../api'
import { useApi } from '../../libs/useApi'
import type { CreateRequest, Region, RequestDetail } from '../../libs/Request/types'

type Answer = 'yes' | 'no' | ''

export function NewRequestPage() {
    const navigate = useNavigate()
    const { data: regions, error: regionsError } = useApi<Region[]>('/api/regions')

    const [costCode, setCostCode] = useState('')
    const [budgetHolderName, setBudgetHolderName] = useState('')
    const [budgetHolderEmail, setBudgetHolderEmail] = useState('')
    const [regionId, setRegionId] = useState('')
    const [siteId, setSiteId] = useState('')
    const [buildingId, setBuildingId] = useState('')
    const [start, setStart] = useState('')
    const [end, setEnd] = useState('')
    const [sink, setSink] = useState<Answer>('')
    const [couch, setCouch] = useState<Answer>('')
    const [extra, setExtra] = useState('')
    const [terms, setTerms] = useState(false)

    const [fieldErrors, setFieldErrors] = useState<Record<string, string[]>>({})
    const [formError, setFormError] = useState<string | null>(null)
    const [submitting, setSubmitting] = useState(false)

    // Each dropdown is filled from the one above it, so a building can never be picked without its site.
    const sites = regions?.find((r) => String(r.id) === regionId)?.sites ?? []
    const buildings = sites.find((s) => String(s.id) === siteId)?.buildings ?? []

    // The API names fields in PascalCase ("CostCode"); compare ignoring case so either style works.
    const errorsFor = (field: string) =>
        Object.entries(fieldErrors).find(([k]) => k.toLowerCase() === field.toLowerCase())?.[1] ?? []

    const fieldError = (field: string) => {
        const messages = errorsFor(field)
        return messages.length === 0 ? null : (
            <span role="alert" className="field-error">
                {messages.join(' ')}
            </span>
        )
    }

    async function handleSubmit(e: FormEvent) {
        e.preventDefault()
        setFieldErrors({})
        setFormError(null)
        setSubmitting(true)

        const body: CreateRequest = {
            costCode: costCode.trim(),
            budgetHolderName: budgetHolderName.trim(),
            budgetHolderEmail: budgetHolderEmail.trim(),
            buildingId: Number(buildingId),
            // <input type="datetime-local"> has no time zone; new Date() reads it as the person's local time.
            startTime: new Date(start).toISOString(),
            endTime: new Date(end).toISOString(),
            sinkRequired: sink === 'yes',
            clinicalCouchRequired: couch === 'yes',
            additionalRequirements: extra.trim() || null,
            acceptedTerms: terms,
        }

        try {
            const created = await api<RequestDetail>('/api/requests', { method: 'POST', body })
            navigate(`/requests/${created.id}`)
        } catch (err) {
            if (err instanceof ApiError && err.status === 400 && err.problem?.errors) {
                setFieldErrors(err.problem.errors)
                setFormError('Please fix the problems below.')
            } else {
                setFormError(err instanceof ApiError ? err.message : 'Could not reach the service. Please try again.')
            }
        } finally {
            setSubmitting(false)
        }
    }

    return (
        <>
            <p>
                <Link to="/requests">&larr; Back to requests</Link>
            </p>
            <form className="card" onSubmit={handleSubmit}>
                <h1>New clinical space request</h1>

                {regionsError && (
                    <p role="alert" className="error">
                        {regionsError}
                    </p>
                )}
                {formError && (
                    <p role="alert" className="error">
                        {formError}
                    </p>
                )}

                <label>
                    Cost code
                    <input required value={costCode} onChange={(e) => setCostCode(e.target.value)} />
                    {fieldError('CostCode')}
                </label>

                <div className="row">
                <label>
                    Budget holder name
                    <input required value={budgetHolderName} onChange={(e) => setBudgetHolderName(e.target.value)} />
                    {fieldError('BudgetHolderName')}
                </label>

                <label>
                    Budget holder email
                    <input
                        type="email"
                        required
                        value={budgetHolderEmail}
                        onChange={(e) => setBudgetHolderEmail(e.target.value)}
                    />
                    {fieldError('BudgetHolderEmail')}
                </label>
                </div>

                <label>
                    Region
                    <select
                        required
                        value={regionId}
                        onChange={(e) => {
                            setRegionId(e.target.value)
                            setSiteId('')
                            setBuildingId('')
                        }}
                    >
                        <option value="">Choose a region</option>
                        {regions?.map((r) => (
                            <option key={r.id} value={r.id}>
                                {r.name}
                            </option>
                        ))}
                    </select>
                </label>

                <label>
                    Site
                    <select
                        required
                        value={siteId}
                        disabled={!regionId}
                        onChange={(e) => {
                            setSiteId(e.target.value)
                            setBuildingId('')
                        }}
                    >
                        <option value="">Choose a site</option>
                        {sites.map((s) => (
                            <option key={s.id} value={s.id}>
                                {s.name}
                            </option>
                        ))}
                    </select>
                </label>

                <label>
                    Building
                    <select required value={buildingId} disabled={!siteId} onChange={(e) => setBuildingId(e.target.value)}>
                        <option value="">Choose a building</option>
                        {buildings.map((b) => (
                            <option key={b.id} value={b.id}>
                                {b.name}
                            </option>
                        ))}
                    </select>
                    {fieldError('BuildingId')}
                </label>

                <div className="row">
                <label>
                    Start
                    <input type="datetime-local" required value={start} onChange={(e) => setStart(e.target.value)} />
                    {fieldError('StartTime')}
                </label>

                <label>
                    End
                    <input type="datetime-local" required value={end} onChange={(e) => setEnd(e.target.value)} />
                    {fieldError('EndTime')}
                </label>
                </div>

                <fieldset>
                    <legend>Sink required?</legend>
                    <label className="inline">
                        <input type="radio" name="sink" required checked={sink === 'yes'} onChange={() => setSink('yes')} /> Yes
                    </label>
                    <label className="inline">
                        <input type="radio" name="sink" required checked={sink === 'no'} onChange={() => setSink('no')} /> No
                    </label>
                    {fieldError('SinkRequired')}
                </fieldset>

                <fieldset>
                    <legend>Clinical couch required?</legend>
                    <label className="inline">
                        <input type="radio" name="couch" required checked={couch === 'yes'} onChange={() => setCouch('yes')} />{' '}
                        Yes
                    </label>
                    <label className="inline">
                        <input type="radio" name="couch" required checked={couch === 'no'} onChange={() => setCouch('no')} /> No
                    </label>
                    {fieldError('ClinicalCouchRequired')}
                </fieldset>

                <label>
                    Additional requirements (optional)
                    <textarea rows={4} maxLength={2000} value={extra} onChange={(e) => setExtra(e.target.value)} />
                    {fieldError('AdditionalRequirements')}
                </label>

                <label className="inline">
                    <input type="checkbox" checked={terms} onChange={(e) => setTerms(e.target.checked)} /> I accept the Terms and
                    Conditions
                </label>
                {fieldError('AcceptedTerms')}

                <div className="actions">
                    <button type="submit" disabled={submitting}>
                        {submitting ? 'Submitting...' : 'Submit request'}
                    </button>
                </div>
            </form>
        </>
    )
}