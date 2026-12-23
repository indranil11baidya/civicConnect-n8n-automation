import {
  Fragment,
  useCallback,
  useEffect,
  useState,
  type FormEvent,
} from 'react'
import Swal from 'sweetalert2'
import StatusBadge from '../../components/common/StatusBadge'
import type { AppPage } from '../../components/layout/Sidebar'
import type { AuthSession } from '../auth/authApi'

interface Complaint {
  id: string
  ticketNumber: string
  title: string
  description: string
  category: string
  priority: string
  status: string
  departmentId: string | null
  assignedStaffId: string | null
  createdAt: string
  location: {
    address: string
    city: string
    state: string
    postalCode: string
  }
}

interface ComplaintPage {
  items: Complaint[]
  totalCount: number
}

interface DashboardCounts {
  total: number
  submitted: number
  inProgress: number
  resolved: number
}

interface StaffMember {
  id: string
  fullName: string
  email: string
  departmentId: string | null
}

interface ManagedUser {
  id: string
  fullName: string
  email: string
  role: string
  departmentId: string | null
  departmentName: string | null
}

type ManagedRole = 'Admin' | 'DepartmentStaff' | 'AutomationService'

interface DepartmentOption {
  id: string
  name: string
}

const apiBaseUrl = (import.meta.env.VITE_API_URL ?? '').replace(/\/$/, '')
const cardClass = 'rounded-xl border border-slate-200 bg-white p-6 shadow-sm'
const fieldClass =
  'w-full rounded-lg border border-slate-300 px-3 py-2 text-sm outline-none focus:ring-2 focus:ring-blue-500'
const buttonClass =
  'rounded-lg bg-blue-700 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-800 disabled:cursor-not-allowed disabled:opacity-50'

async function apiRequest<T>(
  session: AuthSession,
  path: string,
  init: RequestInit = {},
): Promise<T> {
  const headers = new Headers(init.headers)
  headers.set('Authorization', `Bearer ${session.accessToken}`)
  if (init.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json')
  }

  const response = await fetch(`${apiBaseUrl}${path}`, { ...init, headers })
  const body: unknown = await response.json().catch(() => null)
  if (!response.ok) {
    throw new Error(readError(body, response.status))
  }
  return body as T
}

function readError(body: unknown, status: number): string {
  if (typeof body === 'object' && body !== null) {
    if ('title' in body && typeof body.title === 'string') return body.title
    if ('message' in body && typeof body.message === 'string') return body.message
    if ('errors' in body && typeof body.errors === 'object' && body.errors !== null) {
      const messages = Object.values(body.errors)
        .flatMap((value) => (Array.isArray(value) ? value : []))
        .filter((value): value is string => typeof value === 'string')
      if (messages.length > 0) return messages.join('\n')
    }
  }
  return `Request failed with HTTP ${status}.`
}

interface WorkspaceProps {
  page: AppPage
  session: AuthSession
  onNavigate: (page: AppPage) => void
  onNavigateToStatus: (status: string | null) => void
  staffStatusFilter: string | null
}

function ComplaintWorkspace({
  page,
  session,
  onNavigate,
  onNavigateToStatus,
  staffStatusFilter,
}: WorkspaceProps) {
  if (page === 'new') {
    return <NewComplaintForm session={session} onCreated={() => onNavigate('my')} />
  }
  if (page === 'track') return <TrackComplaint session={session} />
  if (page === 'users') {
    return session.role === 'Admin'
      ? <AdminUserManagement session={session} />
      : <p className="text-slate-600">Administrator access is required.</p>
  }
  if (page === 'my') return <ComplaintList key="my" session={session} mode="my" />
  if (page === 'staff') {
    return (
      <ComplaintList
        key={`staff-${staffStatusFilter ?? 'all'}`}
        session={session}
        mode="staff"
        statusFilter={staffStatusFilter}
      />
    )
  }
  if (session.role === 'Admin') {
    return (
      <AdminDashboard
        session={session}
        onNavigateToStatus={onNavigateToStatus}
      />
    )
  }
  if (session.role === 'DepartmentStaff') {
    return <ComplaintList key="dashboard-staff" session={session} mode="staff" />
  }
  return <CitizenDashboard session={session} onNavigate={onNavigate} />
}

function CitizenDashboard({
  session,
  onNavigate,
}: {
  session: AuthSession
  onNavigate: (page: AppPage) => void
}) {
  const [complaintCount, setComplaintCount] = useState<number | null>(null)

  useEffect(() => {
    apiRequest<Complaint[]>(session, '/api/complaints/my')
      .then((complaints) => setComplaintCount(complaints.length))
      .catch((error: unknown) => {
        void Swal.fire(
          'Could not load complaints',
          error instanceof Error ? error.message : 'Please try again.',
          'error',
        )
      })
  }, [session])

  return (
    <section className={cardClass}>
      <h2 className="text-xl font-semibold text-slate-800">
        Welcome, {session.fullName}
      </h2>
      <p className="mt-2 text-slate-600">
        Submit a civic issue and follow its progress from your dashboard.
      </p>
      <p className="mt-4 text-sm text-slate-500">
        {complaintCount === null
          ? 'Loading your complaints…'
          : `You have ${complaintCount} complaint${complaintCount === 1 ? '' : 's'} on record.`}
      </p>
      <div className="mt-6 flex flex-wrap gap-3">
        <button type="button" className={buttonClass} onClick={() => onNavigate('new')}>
          File a complaint
        </button>
        <button
          type="button"
          className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50"
          onClick={() => onNavigate('my')}
        >
          View my complaints
        </button>
      </div>
    </section>
  )
}

function AdminDashboard({
  session,
  onNavigateToStatus,
}: {
  session: AuthSession
  onNavigateToStatus: (status: string | null) => void
}) {
  const [counts, setCounts] = useState<DashboardCounts | null>(null)

  useEffect(() => {
    apiRequest<DashboardCounts>(session, '/api/admin/dashboard')
      .then(setCounts)
      .catch((error: unknown) => {
        void Swal.fire(
          'Could not load dashboard',
          error instanceof Error ? error.message : 'Please try again.',
          'error',
        )
      })
  }, [session])

  if (!counts) {
    return <p className="text-slate-500">Loading dashboard statistics…</p>
  }

  const cards = [
    { title: 'Total complaints', value: counts.total, status: null },
    { title: 'Submitted', value: counts.submitted, status: 'Submitted' },
    { title: 'In progress', value: counts.inProgress, status: 'In Progress' },
    { title: 'Resolved', value: counts.resolved, status: 'Resolved' },
  ]

  return (
    <section>
      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        {cards.map((card) => (
          <button
            type="button"
            className={`${cardClass} text-left transition hover:-translate-y-0.5 hover:border-blue-300 hover:shadow-md focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-500`}
            key={card.title}
            onClick={() => onNavigateToStatus(card.status)}
          >
            <p className="text-sm text-slate-500">{card.title}</p>
            <p className="mt-2 text-3xl font-bold text-slate-800">{card.value}</p>
            <p className="mt-2 text-xs font-semibold text-blue-700">
              View complaints
            </p>
          </button>
        ))}
      </div>
      <button
        type="button"
        className={`${buttonClass} mt-6`}
        onClick={() => onNavigateToStatus(null)}
      >
        Manage complaints
      </button>
    </section>
  )
}

function ComplaintList({
  session,
  mode,
  statusFilter = null,
}: {
  session: AuthSession
  mode: 'my' | 'staff'
  statusFilter?: string | null
}) {
  const [complaints, setComplaints] = useState<Complaint[]>([])
  const [staff, setStaff] = useState<StaffMember[]>([])
  const [loading, setLoading] = useState(true)
  const [staffLoading, setStaffLoading] = useState(mode === 'staff')
  const [staffLoadError, setStaffLoadError] = useState(false)
  const [selectedStatuses, setSelectedStatuses] = useState<Record<string, string>>({})
  const [selectedStaff, setSelectedStaff] = useState<Record<string, string>>({})
  const [selectedComplaint, setSelectedComplaint] = useState<Complaint | null>(null)

  const fetchComplaints = useCallback(async () => {
    if (mode === 'my') {
      return apiRequest<Complaint[]>(session, '/api/complaints/my')
    }
    const page = await apiRequest<ComplaintPage>(
      session,
      `/api/staff/complaints?page=1&pageSize=100${
        statusFilter ? `&status=${encodeURIComponent(statusFilter)}` : ''
      }`,
    )
    return page.items
  }, [mode, session, statusFilter])

  const loadComplaints = useCallback(async () => {
    setLoading(true)
    try {
      setComplaints(await fetchComplaints())
    } catch (error) {
      await Swal.fire(
        'Could not load complaints',
        error instanceof Error ? error.message : 'Please try again.',
        'error',
      )
    } finally {
      setLoading(false)
    }
  }, [fetchComplaints])

  const fetchStaff = useCallback(
    () => apiRequest<StaffMember[]>(session, '/api/staff'),
    [session],
  )

  const refreshStaff = useCallback(async () => {
    setStaffLoading(true)
    setStaffLoadError(false)
    try {
      setStaff(await fetchStaff())
    } catch (error) {
      setStaffLoadError(true)
      await Swal.fire(
        'Could not load staff',
        error instanceof Error ? error.message : 'Please try again.',
        'error',
      )
    } finally {
      setStaffLoading(false)
    }
  }, [fetchStaff])

  useEffect(() => {
    fetchComplaints()
      .then(setComplaints)
      .catch((error: unknown) => {
        void Swal.fire(
          'Could not load complaints',
          error instanceof Error ? error.message : 'Please try again.',
          'error',
        )
      })
      .finally(() => setLoading(false))
    if (mode === 'staff') {
      fetchStaff()
        .then(setStaff)
        .catch((error: unknown) => {
          setStaffLoadError(true)
          void Swal.fire(
            'Could not load staff',
            error instanceof Error ? error.message : 'Please try again.',
            'error',
          )
        })
        .finally(() => setStaffLoading(false))
    }
  }, [fetchComplaints, fetchStaff, session, mode])

  async function updateStatus(complaint: Complaint) {
    try {
      const status = selectedStatuses[complaint.id] ?? complaint.status
      await apiRequest<Complaint>(session, `/api/complaints/${complaint.id}/status`, {
        method: 'PATCH',
        body: JSON.stringify({ status }),
      })
      await loadComplaints()
      await Swal.fire('Status updated', 'The complaint status was saved.', 'success')
    } catch (error) {
      await Swal.fire(
        'Update failed',
        error instanceof Error ? error.message : 'Please try again.',
        'error',
      )
    }
  }

  async function assignStaff(complaint: Complaint) {
    const staffId = selectedStaff[complaint.id] ?? ''
    if (!staffId) {
      const matchingStaff = staff.filter(
        (member) => member.departmentId === complaint.departmentId,
      )
      await Swal.fire(
        matchingStaff.length
          ? 'Select a staff member'
          : staffLoadError
            ? 'Staff list unavailable'
            : 'No staff available',
        matchingStaff.length
          ? 'Choose a department staff member before assigning this complaint.'
          : staffLoadError
            ? 'Refresh the department staff list and try again.'
            : 'Ask an administrator to add staff to this complaint department.',
        'info',
      )
      return
    }
    try {
      await apiRequest<Complaint>(session, `/api/complaints/${complaint.id}/assign`, {
        method: 'PATCH',
        body: JSON.stringify({ staffId }),
      })
      await loadComplaints()
      await Swal.fire('Complaint assigned', 'The staff assignment was saved.', 'success')
    } catch (error) {
      await Swal.fire(
        'Assignment failed',
        error instanceof Error ? error.message : 'Please try again.',
        'error',
      )
    }
  }

  async function resolveComplaint(complaint: Complaint) {
    try {
      await apiRequest<Complaint>(session, `/api/complaints/${complaint.id}/resolve`, {
        method: 'POST',
      })
      await loadComplaints()
      await Swal.fire('Complaint resolved', 'The complaint is now marked resolved.', 'success')
    } catch (error) {
      await Swal.fire(
        'Could not resolve complaint',
        error instanceof Error ? error.message : 'Please try again.',
        'error',
      )
    }
  }

  async function showDetails(complaint: Complaint) {
    try {
      setSelectedComplaint(
        await apiRequest<Complaint>(session, `/api/complaints/${complaint.id}`),
      )
    } catch (error) {
      await Swal.fire(
        'Could not load complaint',
        error instanceof Error ? error.message : 'Please try again.',
        'error',
      )
    }
  }

  return (
    <section className={cardClass}>
      <div className="mb-5 flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="text-lg font-semibold text-slate-800">
            {mode === 'my' ? 'My complaints' : 'Department complaints'}
          </h2>
          <p className="mt-1 text-sm text-slate-500">
            {mode === 'my'
              ? 'Your submitted civic issues and their current status.'
            : statusFilter
              ? `Showing complaints with status: ${statusFilter}.`
              : 'Complaints in your department and the actions available to staff.'}
          </p>
        </div>
        <button
          type="button"
          className="text-sm font-semibold text-blue-700 hover:text-blue-900"
          onClick={() => {
            setLoading(true)
            void loadComplaints()
            if (mode === 'staff') void refreshStaff()
          }}
        >
          Refresh
        </button>
      </div>

      {selectedComplaint && (
        <div className="mb-5 rounded-lg border border-blue-100 bg-blue-50 p-4">
          <div className="flex items-start justify-between gap-3">
            <div>
              <h3 className="font-semibold text-slate-800">{selectedComplaint.title}</h3>
              <p className="mt-1 text-sm text-slate-600">{selectedComplaint.description}</p>
              <p className="mt-2 text-xs text-slate-500">
                {selectedComplaint.location.address}, {selectedComplaint.location.city},{' '}
                {selectedComplaint.location.state} {selectedComplaint.location.postalCode}
              </p>
            </div>
            <button
              type="button"
              className="text-sm text-slate-600 underline"
              onClick={() => setSelectedComplaint(null)}
            >
              Close
            </button>
          </div>
        </div>
      )}

      {loading ? (
        <p className="py-8 text-center text-slate-500">Loading complaints…</p>
      ) : complaints.length === 0 ? (
        <p className="py-8 text-center text-slate-500">No complaints found.</p>
      ) : (
        <div className="overflow-x-auto">
          <table className="w-full min-w-[760px] text-left text-sm">
            <thead className="bg-slate-50 text-xs uppercase text-slate-500">
              <tr>
                <th className="px-4 py-3">Ticket</th>
                <th className="px-4 py-3">Complaint</th>
                <th className="px-4 py-3">Priority</th>
                <th className="px-4 py-3">Status</th>
                <th className="px-4 py-3">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {complaints.map((complaint) => {
                const availableStaff = staff.filter(
                  (member) => member.departmentId === complaint.departmentId,
                )
                return (
                  <tr key={complaint.id} className="align-top hover:bg-slate-50">
                    <td className="px-4 py-4 font-medium text-blue-700">
                      {complaint.ticketNumber}
                    </td>
                    <td className="px-4 py-4 text-slate-700">
                      <p className="font-medium">{complaint.title}</p>
                      <p className="mt-1 text-xs text-slate-500">
                        {new Date(complaint.createdAt).toLocaleDateString()}
                      </p>
                    </td>
                    <td className="px-4 py-4">
                      <StatusBadge status={complaint.priority} />
                    </td>
                    <td className="px-4 py-4">
                      <StatusBadge status={complaint.status} />
                      {mode === 'staff' && (
                        <div className="mt-2 flex gap-2">
                          <select
                            aria-label={`New status for ${complaint.ticketNumber}`}
                            className={`${fieldClass} min-w-32`}
                            value={selectedStatuses[complaint.id] ?? complaint.status}
                            onChange={(event) =>
                              setSelectedStatuses((current) => ({
                                ...current,
                                [complaint.id]: event.target.value,
                              }))
                            }
                          >
                            <option>Submitted</option>
                            <option>In Progress</option>
                            <option>Resolved</option>
                          </select>
                          <button
                            type="button"
                            className="rounded-lg border border-slate-300 px-3 text-xs font-semibold hover:bg-slate-100"
                            onClick={() => void updateStatus(complaint)}
                          >
                            Save
                          </button>
                        </div>
                      )}
                    </td>
                    <td className="px-4 py-4">
                      <button
                        type="button"
                        className="mb-2 block text-sm font-semibold text-blue-700 hover:underline"
                        onClick={() => void showDetails(complaint)}
                      >
                        View details
                      </button>
                      {mode === 'staff' && (
                        <div className="flex flex-col gap-2">
                          <div className="flex gap-2">
                            <select
                              aria-label={`Assign ${complaint.ticketNumber}`}
                              className={`${fieldClass} min-w-40`}
                              value={
                                selectedStaff[complaint.id] ??
                                complaint.assignedStaffId ??
                                ''
                              }
                              onChange={(event) =>
                                setSelectedStaff((current) => ({
                                  ...current,
                                  [complaint.id]: event.target.value,
                                }))
                              }
                            >
                              <option value="">
                                {staffLoading
                                  ? 'Loading staff…'
                                  : staffLoadError
                                    ? 'Staff list unavailable'
                                    : availableStaff.length
                                      ? 'Select staff'
                                      : 'No staff available'}
                              </option>
                              {availableStaff.map((member) => (
                                <option key={member.id} value={member.id}>
                                  {member.fullName} — {member.email}
                                </option>
                              ))}
                            </select>
                            <button
                              type="button"
                              className="rounded-lg border border-slate-300 px-3 text-xs font-semibold hover:bg-slate-100 disabled:opacity-50"
                              disabled={staffLoading}
                              onClick={() => void assignStaff(complaint)}
                            >
                              Assign
                            </button>
                          </div>
                          {!staffLoading && staffLoadError && (
                            <p className="text-xs text-red-700">
                              Staff could not be loaded. Use Refresh to try again.
                            </p>
                          )}
                          {!staffLoading &&
                            !staffLoadError &&
                            availableStaff.length === 0 && (
                            <p className="text-xs text-amber-700">
                              No staff are registered for this department.
                            </p>
                            )}
                          <button
                            type="button"
                            className="text-left text-xs font-semibold text-green-700 hover:underline"
                            onClick={() => void resolveComplaint(complaint)}
                          >
                            Mark resolved
                          </button>
                        </div>
                      )}
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      )}
    </section>
  )
}

function NewComplaintForm({
  session,
  onCreated,
}: {
  session: AuthSession
  onCreated: () => void
}) {
  const [submitting, setSubmitting] = useState(false)

  async function submitComplaint(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const formData = new FormData(event.currentTarget)
    const request = {
      title: String(formData.get('title') ?? ''),
      description: String(formData.get('description') ?? ''),
      category: String(formData.get('category') ?? ''),
      priority: String(formData.get('priority') ?? 'Medium'),
      location: {
        address: String(formData.get('address') ?? ''),
        city: String(formData.get('city') ?? ''),
        state: String(formData.get('state') ?? ''),
        postalCode: String(formData.get('postalCode') ?? ''),
        latitude: Number(formData.get('latitude') ?? 0),
        longitude: Number(formData.get('longitude') ?? 0),
      },
    }

    setSubmitting(true)
    try {
      await apiRequest<Complaint>(session, '/api/complaints', {
        method: 'POST',
        body: JSON.stringify(request),
      })
      await Swal.fire('Complaint submitted', 'Your complaint has been registered.', 'success')
      onCreated()
    } catch (error) {
      await Swal.fire(
        'Submission failed',
        error instanceof Error ? error.message : 'Please check the form and try again.',
        'error',
      )
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <form className={`${cardClass} max-w-3xl space-y-4`} onSubmit={submitComplaint}>
      <div>
        <h2 className="text-lg font-semibold text-slate-800">File a complaint</h2>
        <p className="mt-1 text-sm text-slate-500">
          Provide the issue and location. Your account is linked automatically.
        </p>
      </div>
      <label className="block text-sm font-medium text-slate-700">
        Complaint title
        <input className={`${fieldClass} mt-1`} name="title" maxLength={150} required />
      </label>
      <label className="block text-sm font-medium text-slate-700">
        Description
        <textarea
          className={`${fieldClass} mt-1`}
          name="description"
          rows={4}
          maxLength={2000}
          required
        />
      </label>
      <div className="grid gap-4 sm:grid-cols-2">
        <label className="block text-sm font-medium text-slate-700">
          Category
          <select className={`${fieldClass} mt-1`} name="category" required>
            <option value="">Choose category</option>
            <option>Garbage</option>
            <option>Water</option>
            <option>Road</option>
            <option>Electricity</option>
            <option>Drainage</option>
            <option>Public Safety</option>
          </select>
        </label>
        <label className="block text-sm font-medium text-slate-700">
          Priority
          <select
            className={`${fieldClass} mt-1`}
            name="priority"
            defaultValue="Medium"
          >
            <option>Low</option>
            <option>Medium</option>
            <option>High</option>
          </select>
        </label>
      </div>
      <div className="grid gap-4 sm:grid-cols-2">
        <label className="block text-sm font-medium text-slate-700">
          Street address
          <input className={`${fieldClass} mt-1`} name="address" required />
        </label>
        <label className="block text-sm font-medium text-slate-700">
          City
          <input className={`${fieldClass} mt-1`} name="city" required />
        </label>
        <label className="block text-sm font-medium text-slate-700">
          State
          <input className={`${fieldClass} mt-1`} name="state" required />
        </label>
        <label className="block text-sm font-medium text-slate-700">
          Postal code
          <input className={`${fieldClass} mt-1`} name="postalCode" required />
        </label>
        <label className="block text-sm font-medium text-slate-700">
          Latitude
          <input className={`${fieldClass} mt-1`} name="latitude" type="number" step="any" />
        </label>
        <label className="block text-sm font-medium text-slate-700">
          Longitude
          <input className={`${fieldClass} mt-1`} name="longitude" type="number" step="any" />
        </label>
      </div>
      <button className={buttonClass} type="submit" disabled={submitting}>
        {submitting ? 'Submitting…' : 'Submit complaint'}
      </button>
    </form>
  )
}

function TrackComplaint({ session }: { session: AuthSession }) {
  const [ticket, setTicket] = useState('')
  const [complaint, setComplaint] = useState<Complaint | null>(null)
  const [searching, setSearching] = useState(false)

  async function track(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setSearching(true)
    setComplaint(null)
    try {
      const result = await apiRequest<Complaint>(
        session,
        `/api/complaints/track/${encodeURIComponent(ticket.trim())}`,
      )
      setComplaint(result)
    } catch (error) {
      await Swal.fire(
        'Complaint not found',
        error instanceof Error ? error.message : 'Check the ticket number and try again.',
        'error',
      )
    } finally {
      setSearching(false)
    }
  }

  return (
    <section className={`${cardClass} max-w-2xl`}>
      <h2 className="text-lg font-semibold text-slate-800">Track a complaint</h2>
      <p className="mt-1 text-sm text-slate-500">
        Enter the ticket number for a complaint you are authorized to view.
      </p>
      <form className="mt-5 flex flex-col gap-3 sm:flex-row" onSubmit={track}>
        <input
          className={fieldClass}
          value={ticket}
          onChange={(event) => setTicket(event.target.value)}
          placeholder="CCM-2026-1234ABCD"
          required
        />
        <button className={buttonClass} type="submit" disabled={searching}>
          {searching ? 'Searching…' : 'Track'}
        </button>
      </form>
      {complaint && (
        <div className="mt-6 rounded-lg border border-slate-200 p-4">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <div>
              <p className="text-xs text-slate-500">{complaint.ticketNumber}</p>
              <h3 className="mt-1 font-semibold text-slate-800">{complaint.title}</h3>
            </div>
            <StatusBadge status={complaint.status} />
          </div>
          <p className="mt-3 text-sm text-slate-600">{complaint.description}</p>
        </div>
      )}
    </section>
  )
}

function AdminUserManagement({ session }: { session: AuthSession }) {
  const [users, setUsers] = useState<ManagedUser[]>([])
  const [departments, setDepartments] = useState<DepartmentOption[]>([])
  const [role, setRole] = useState<ManagedRole>('DepartmentStaff')
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [editingStaffId, setEditingStaffId] = useState<string | null>(null)
  const [editFullName, setEditFullName] = useState('')
  const [editDepartmentId, setEditDepartmentId] = useState('')
  const [savingStaffId, setSavingStaffId] = useState<string | null>(null)

  useEffect(() => {
    let active = true
    Promise.all([
      apiRequest<ManagedUser[]>(session, '/api/admin/users'),
      apiRequest<DepartmentOption[]>(session, '/api/admin/departments'),
    ])
      .then(([managedUsers, activeDepartments]) => {
        if (active) {
          setUsers(managedUsers)
          setDepartments(activeDepartments)
        }
      })
      .catch((error: unknown) => {
        void Swal.fire(
          'Could not load user management',
          error instanceof Error ? error.message : 'Please try again.',
          'error',
        )
      })
      .finally(() => {
        if (active) setLoading(false)
      })
    return () => {
      active = false
    }
  }, [session])

  async function createManagedUser(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = event.currentTarget
    const formData = new FormData(form)
    const departmentId =
      role === 'DepartmentStaff'
        ? String(formData.get('departmentId') ?? '')
        : null
    setSaving(true)
    try {
      const created = await apiRequest<ManagedUser>(session, '/api/admin/users', {
        method: 'POST',
        body: JSON.stringify({
          fullName: String(formData.get('fullName') ?? ''),
          email: String(formData.get('email') ?? ''),
          password: String(formData.get('password') ?? ''),
          role,
          departmentId,
        }),
      })
      setUsers((current) => [created, ...current])
      form.reset()
      setRole('DepartmentStaff')
      await Swal.fire(
        'Account created',
        `${created.fullName} can now sign in as ${created.role}.`,
        'success',
      )
    } catch (error) {
      await Swal.fire(
        'Could not create account',
        error instanceof Error ? error.message : 'Check the account details and try again.',
        'error',
      )
    } finally {
      setSaving(false)
    }
  }

  function beginEditStaff(user: ManagedUser) {
    setEditingStaffId(user.id)
    setEditFullName(user.fullName)
    setEditDepartmentId(user.departmentId ?? '')
  }

  async function saveStaffEdit(
    event: FormEvent<HTMLFormElement>,
    user: ManagedUser,
  ) {
    event.preventDefault()
    const departmentChanged = user.departmentId !== editDepartmentId
    if (departmentChanged) {
      const confirmation = await Swal.fire({
        icon: 'warning',
        title: 'Change department?',
        text: 'Existing complaint assignments for this staff member will be cleared.',
        showCancelButton: true,
        confirmButtonText: 'Change department',
        cancelButtonText: 'Keep current department',
        confirmButtonColor: '#1d4ed8',
      })
      if (!confirmation.isConfirmed) return
    }

    setSavingStaffId(user.id)
    try {
      const updated = await apiRequest<ManagedUser>(
        session,
        `/api/admin/users/${user.id}`,
        {
          method: 'PATCH',
          body: JSON.stringify({
            fullName: editFullName,
            departmentId: editDepartmentId,
          }),
        },
      )
      setUsers((current) =>
        current.map((item) => (item.id === updated.id ? updated : item)),
      )
      setEditingStaffId(null)
      await Swal.fire(
        'Staff updated',
        departmentChanged
          ? 'The profile was updated and previous complaint assignments were cleared.'
          : 'The staff profile was updated.',
        'success',
      )
    } catch (error) {
      await Swal.fire(
        'Could not update staff',
        error instanceof Error ? error.message : 'Please try again.',
        'error',
      )
    } finally {
      setSavingStaffId(null)
    }
  }

  async function deleteStaff(user: ManagedUser) {
    const confirmation = await Swal.fire({
      icon: 'warning',
      title: `Delete ${user.fullName}?`,
      text: 'This removes the staff account and clears their complaint assignments.',
      showCancelButton: true,
      confirmButtonText: 'Delete staff',
      cancelButtonText: 'Cancel',
      confirmButtonColor: '#dc2626',
    })
    if (!confirmation.isConfirmed) return

    setSavingStaffId(user.id)
    try {
      await apiRequest<void>(session, `/api/admin/users/${user.id}`, {
        method: 'DELETE',
      })
      setUsers((current) => current.filter((item) => item.id !== user.id))
      if (editingStaffId === user.id) setEditingStaffId(null)
      await Swal.fire(
        'Staff deleted',
        'The account was removed and its complaint assignments were cleared.',
        'success',
      )
    } catch (error) {
      await Swal.fire(
        'Could not delete staff',
        error instanceof Error ? error.message : 'Please try again.',
        'error',
      )
    } finally {
      setSavingStaffId(null)
    }
  }

  return (
    <div className="space-y-6">
      <form className={`${cardClass} max-w-3xl space-y-4`} onSubmit={createManagedUser}>
        <div>
          <h2 className="text-lg font-semibold text-slate-800">Create a privileged account</h2>
          <p className="mt-1 text-sm text-slate-500">
            Create administrator, department staff, or automation service
            accounts. Citizens continue to register through the public sign-up
            page.
          </p>
        </div>
        <div className="grid gap-4 sm:grid-cols-2">
          <label className="text-sm font-medium text-slate-700">
            Full name
            <input
              className={`${fieldClass} mt-1`}
              name="fullName"
              maxLength={120}
              autoComplete="name"
              required
            />
          </label>
          <label className="text-sm font-medium text-slate-700">
            Email
            <input
              className={`${fieldClass} mt-1`}
              name="email"
              type="email"
              maxLength={254}
              autoComplete="email"
              required
            />
          </label>
          <label className="text-sm font-medium text-slate-700">
            Temporary password
            <input
              className={`${fieldClass} mt-1`}
              name="password"
              type="password"
              minLength={8}
              maxLength={128}
              autoComplete="new-password"
              required
            />
          </label>
          <label className="text-sm font-medium text-slate-700">
            Role
            <select
              className={`${fieldClass} mt-1`}
              value={role}
              onChange={(event) => {
                const selectedRole = event.target.value
                setRole(
                  selectedRole === 'Admin' ||
                    selectedRole === 'AutomationService'
                    ? selectedRole
                    : 'DepartmentStaff',
                )
              }}
            >
              <option value="DepartmentStaff">Department staff</option>
              <option value="Admin">Administrator</option>
              <option value="AutomationService">Automation service</option>
            </select>
          </label>
        </div>
        {role === 'DepartmentStaff' && (
          <label className="block text-sm font-medium text-slate-700">
            Department
            <select className={`${fieldClass} mt-1`} name="departmentId" required>
              <option value="">Select a department</option>
              {departments.map((department) => (
                <option key={department.id} value={department.id}>
                  {department.name}
                </option>
              ))}
            </select>
            {departments.length === 0 && (
              <span className="mt-1 block text-xs text-amber-700">
                No active departments are configured yet.
              </span>
            )}
          </label>
        )}
        <button className={buttonClass} type="submit" disabled={saving}>
          {saving ? 'Creating account…' : 'Create account'}
        </button>
      </form>

      <section className={cardClass}>
        <h2 className="text-lg font-semibold text-slate-800">
          Administrators, staff, and automation accounts
        </h2>
        {loading ? (
          <p className="py-6 text-slate-500">Loading accounts…</p>
        ) : users.length === 0 ? (
          <p className="py-6 text-slate-500">No managed accounts have been created.</p>
        ) : (
          <div className="mt-4 overflow-x-auto">
            <table className="w-full min-w-[560px] text-left text-sm">
              <thead className="bg-slate-50 text-xs uppercase text-slate-500">
                <tr>
                  <th className="px-4 py-3">Name</th>
                  <th className="px-4 py-3">Email</th>
                  <th className="px-4 py-3">Role</th>
                  <th className="px-4 py-3">Department</th>
                  <th className="px-4 py-3">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {users.map((user) => (
                  <Fragment key={user.id}>
                    <tr>
                      <td className="px-4 py-3 font-medium text-slate-800">
                        {user.fullName}
                      </td>
                      <td className="px-4 py-3 text-slate-600">{user.email}</td>
                      <td className="px-4 py-3">{user.role}</td>
                      <td className="px-4 py-3 text-slate-600">
                        {user.departmentName ?? '—'}
                      </td>
                      <td className="px-4 py-3">
                        {user.role === 'DepartmentStaff' ? (
                          <div className="flex gap-2">
                            <button
                              type="button"
                              className="rounded-md border border-blue-200 px-3 py-1.5 text-xs font-semibold text-blue-700 hover:bg-blue-50 disabled:opacity-50"
                              disabled={savingStaffId === user.id}
                              onClick={() =>
                                editingStaffId === user.id
                                  ? setEditingStaffId(null)
                                  : beginEditStaff(user)
                              }
                            >
                              {editingStaffId === user.id ? 'Cancel' : 'Edit'}
                            </button>
                            <button
                              type="button"
                              className="rounded-md border border-red-200 px-3 py-1.5 text-xs font-semibold text-red-700 hover:bg-red-50 disabled:opacity-50"
                              disabled={savingStaffId === user.id}
                              onClick={() => void deleteStaff(user)}
                            >
                              Delete
                            </button>
                          </div>
                        ) : (
                          <span className="text-slate-400">—</span>
                        )}
                      </td>
                    </tr>
                    {editingStaffId === user.id && (
                      <tr>
                        <td colSpan={5} className="bg-blue-50/60 px-4 py-4">
                          <form
                            className="flex flex-wrap items-end gap-3"
                            onSubmit={(event) => void saveStaffEdit(event, user)}
                          >
                            <label className="min-w-52 flex-1 text-xs font-semibold text-slate-600">
                              Full name
                              <input
                                className={`${fieldClass} mt-1`}
                                value={editFullName}
                                maxLength={120}
                                onChange={(event) =>
                                  setEditFullName(event.target.value)
                                }
                                required
                              />
                            </label>
                            <label className="min-w-52 flex-1 text-xs font-semibold text-slate-600">
                              Department
                              <select
                                className={`${fieldClass} mt-1`}
                                value={editDepartmentId}
                                onChange={(event) =>
                                  setEditDepartmentId(event.target.value)
                                }
                                required
                              >
                                {departments.map((department) => (
                                  <option key={department.id} value={department.id}>
                                    {department.name}
                                  </option>
                                ))}
                              </select>
                            </label>
                            <button
                              className={buttonClass}
                              type="submit"
                              disabled={savingStaffId === user.id}
                            >
                              {savingStaffId === user.id ? 'Saving…' : 'Save changes'}
                            </button>
                          </form>
                        </td>
                      </tr>
                    )}
                  </Fragment>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </div>
  )
}

export default ComplaintWorkspace
