interface StatusBadgeProps {
  status: string
}

function StatusBadge({ status }: StatusBadgeProps) {

  const styles: Record<string, string> = {
    Submitted: 'bg-blue-100 text-blue-700',
    'In Progress': 'bg-amber-100 text-amber-700',
    Resolved: 'bg-green-100 text-green-700',

    High: 'bg-red-100 text-red-700',
    Medium: 'bg-amber-100 text-amber-700',
    Low: 'bg-green-100 text-green-700',
  }

  return (
    <span
      className={`px-3 py-1 rounded-full text-xs font-semibold ${styles[status] ?? 'bg-slate-100 text-slate-700'}`}
    >
      {status}
    </span>
  )
}

export default StatusBadge