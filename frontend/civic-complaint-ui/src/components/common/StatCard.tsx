import type { LucideIcon } from 'lucide-react'

interface StatCardProps {
  title: string
  value: number
  icon: LucideIcon
  color: string
}

function StatCard({ title, value, icon: Icon, color }: StatCardProps) {
  return (
    <div className="bg-white rounded-xl p-6 shadow-sm border border-slate-100">

      <div className="flex items-center justify-between">

        <div>
          <p className="text-sm text-slate-500">{title}</p>

          <h2 className="text-3xl font-bold text-slate-800 mt-2">
            {value}
          </h2>
        </div>

        <div className={`p-3 rounded-lg ${color}`}>
          <Icon size={24} />
        </div>

      </div>

    </div>
  )
}

export default StatCard