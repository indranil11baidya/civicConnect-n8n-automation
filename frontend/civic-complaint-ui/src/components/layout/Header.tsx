import { LogOut, UserCircle } from 'lucide-react'

interface HeaderProps {
  fullName: string
  role: string
  title: string
  subtitle: string
  onLogout: () => void
}

function Header({ fullName, role, title, subtitle, onLogout }: HeaderProps) {
  return (
    <header className="flex items-center justify-between bg-white px-8 py-4 rounded-xl shadow-sm">
      <div>
        <h1 className="text-2xl font-bold text-slate-800">
          {title}
        </h1>
        <p className="text-sm text-slate-500">
          {subtitle}
        </p>
      </div>
      <div className="flex items-center gap-4">
        <div className="flex items-center gap-2">
          <UserCircle size={32} className="text-slate-500" />
          <div>
            <p className="max-w-32 truncate text-sm font-semibold text-slate-700">
              {fullName}
            </p>
            <p className="text-xs text-slate-400">
              {role}
            </p>
          </div>
        </div>
        <button
          type="button"
          onClick={onLogout}
          aria-label="Sign out"
          title="Sign out"
          className="rounded-lg p-2 text-slate-500 transition hover:bg-slate-100 hover:text-blue-700"
        >
          <LogOut size={20} />
        </button>
      </div>
    </header>
  )
}

export default Header