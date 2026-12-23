import {
  Building2,
  FilePlus2,
  LayoutDashboard,
  Landmark,
  ListChecks,
  Search,
} from 'lucide-react'

export type AppPage = 'dashboard' | 'new' | 'my' | 'staff' | 'track' | 'users'

interface SidebarProps {
  role: string
  activePage: AppPage
  onNavigate: (page: AppPage) => void
}

function Sidebar({ role, activePage, onNavigate }: SidebarProps) {
  const isCitizen = role === 'Citizen'
  const isAdmin = role === 'Admin'
  const links: { page: AppPage; label: string; icon: typeof LayoutDashboard }[] =
    isCitizen
      ? [
          { page: 'dashboard', label: 'Dashboard', icon: LayoutDashboard },
          { page: 'new', label: 'File a complaint', icon: FilePlus2 },
          { page: 'my', label: 'My complaints', icon: ListChecks },
          { page: 'track', label: 'Track a complaint', icon: Search },
        ]
      : isAdmin
        ? [
            { page: 'dashboard', label: 'Dashboard', icon: LayoutDashboard },
            { page: 'staff', label: 'Department complaints', icon: Building2 },
            { page: 'users', label: 'Manage users', icon: ListChecks },
          ]
        : [
          { page: 'dashboard', label: 'Dashboard', icon: LayoutDashboard },
          { page: 'staff', label: 'Department complaints', icon: Building2 },
        ]

  return (
    <aside className="w-64 min-h-screen shrink-0 bg-slate-900 p-5 text-white">
      <div className="mb-10 flex items-center gap-3">
        <Landmark size={28} className="text-blue-400" />
        <h1 className="text-xl font-bold">CivicConnect</h1>
      </div>
      <nav className="space-y-2" aria-label="Main navigation">
        <p className="mb-4 text-xs uppercase text-slate-400">Main Menu</p>
        {links.map(({ page, label, icon: Icon }) => (
          <button
            key={page}
            type="button"
            onClick={() => onNavigate(page)}
            aria-current={activePage === page ? 'page' : undefined}
            className={`flex w-full items-center gap-3 rounded-lg px-4 py-3 text-left transition ${
              activePage === page
                ? 'bg-blue-600'
                : 'text-slate-200 hover:bg-slate-800'
            }`}
          >
            <Icon size={20} />
            {label}
          </button>
        ))}
      </nav>
    </aside>
  )
}

export default Sidebar
