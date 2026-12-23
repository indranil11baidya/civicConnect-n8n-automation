import { useState } from 'react'
import Swal from 'sweetalert2'
import Header from './components/layout/Header'
import Sidebar, { type AppPage } from './components/layout/Sidebar'
import AuthPage from './features/auth/AuthPage'
import { type AuthSession } from './features/auth/authApi'
import ComplaintWorkspace from './features/complaints/ComplaintWorkspace'

const authStorageKey = 'civicconnect.auth'

function getStoredSession(): AuthSession | null {
  const storedSession = sessionStorage.getItem(authStorageKey)
  if (!storedSession) return null

  try {
    const session = JSON.parse(storedSession) as AuthSession
    if (
      session.accessToken &&
      session.fullName &&
      Date.parse(session.expiresAt) > Date.now()
    ) {
      return session
    }
  } catch {
    sessionStorage.removeItem(authStorageKey)
  }

  sessionStorage.removeItem(authStorageKey)
  return null
}

const pageText: Record<AppPage, { title: string; subtitle: string }> = {
  dashboard: {
    title: 'Dashboard',
    subtitle: 'Overview of civic complaints',
  },
  new: {
    title: 'File a complaint',
    subtitle: 'Report an issue in your community',
  },
  my: {
    title: 'My complaints',
    subtitle: 'Review your submitted complaints',
  },
  staff: {
    title: 'Department complaints',
    subtitle: 'Review and manage department assignments',
  },
  track: {
    title: 'Track a complaint',
    subtitle: 'Check the latest status of a complaint',
  },
  users: {
    title: 'Manage users',
    subtitle: 'Create administrator and department staff accounts',
  },
}

function App() {
  const [session, setSession] = useState<AuthSession | null>(getStoredSession)
  const [activePage, setActivePage] = useState<AppPage>('dashboard')
  const [staffStatusFilter, setStaffStatusFilter] = useState<string | null>(null)

  function handleNavigate(page: AppPage) {
    setActivePage(page)
    setStaffStatusFilter(null)
  }

  function handleNavigateToStatus(status: string | null) {
    setStaffStatusFilter(status)
    setActivePage('staff')
  }

  function handleAuthenticated(nextSession: AuthSession) {
    sessionStorage.setItem(authStorageKey, JSON.stringify(nextSession))
    setSession(nextSession)
    setActivePage('dashboard')
    setStaffStatusFilter(null)
  }

  async function handleLogout() {
    const result = await Swal.fire({
      icon: 'question',
      title: 'Sign out?',
      text: 'You will need to sign in again to access your dashboard.',
      showCancelButton: true,
      confirmButtonText: 'Sign out',
      cancelButtonText: 'Stay signed in',
      confirmButtonColor: '#1d4ed8',
    })

    if (result.isConfirmed) {
      sessionStorage.removeItem(authStorageKey)
      setSession(null)
      setActivePage('dashboard')
      setStaffStatusFilter(null)
    }
  }

  if (!session) {
    return <AuthPage onAuthenticated={handleAuthenticated} />
  }

  const currentPage = pageText[activePage]

  return (
    <div className="flex min-h-screen bg-slate-100">
      <Sidebar
        role={session.role}
        activePage={activePage}
        onNavigate={handleNavigate}
      />
      <main className="min-w-0 flex-1 p-5 md:p-8">
        <Header
          fullName={session.fullName}
          role={session.role}
          title={currentPage.title}
          subtitle={currentPage.subtitle}
          onLogout={handleLogout}
        />
        <div className="mt-8">
          <ComplaintWorkspace
            page={activePage}
            session={session}
            onNavigate={handleNavigate}
            onNavigateToStatus={handleNavigateToStatus}
            staffStatusFilter={staffStatusFilter}
          />
        </div>
      </main>
    </div>
  )
}

export default App
