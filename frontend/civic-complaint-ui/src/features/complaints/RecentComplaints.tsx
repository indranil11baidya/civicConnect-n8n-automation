
import StatusBadge from '../../components/common/StatusBadge'
import { Eye } from 'lucide-react'
import { useState } from 'react'

interface Complaint {
  ticketNumber: string
  title: string
  citizen: string
  department: string
  priority: 'High' | 'Medium' | 'Low'
  status: 'Submitted' | 'In Progress' | 'Resolved'
}

const complaints: Complaint[] = [
  {
    ticketNumber: 'CCM-2026-000001',
    title: 'Garbage not collected for three days',
    citizen: 'Rahul Das',
    department: 'Sanitation',
    priority: 'High',
    status: 'Submitted',
  },
  {
    ticketNumber: 'CCM-2026-000002',
    title: 'Water leakage near residential area',
    citizen: 'Priya Roy',
    department: 'Water Supply',
    priority: 'Medium',
    status: 'In Progress',
  },
  {
    ticketNumber: 'CCM-2026-000003',
    title: 'Street light not working',
    citizen: 'Amit Sen',
    department: 'Electricity',
    priority: 'Low',
    status: 'Resolved',
  },
]

function RecentComplaints() {
  const [searchTerm, setSearchTerm] = useState('')
  const [selectedStatus, setSelectedStatus] = useState('All')

  // Search and status filtering
  const filteredComplaints = complaints.filter((complaint) => {
    const search = searchTerm.toLowerCase()

    const matchesSearch =
      complaint.ticketNumber.toLowerCase().includes(search) ||
      complaint.title.toLowerCase().includes(search) ||
      complaint.citizen.toLowerCase().includes(search)

    const matchesStatus =
      selectedStatus === 'All' || complaint.status === selectedStatus

    return matchesSearch && matchesStatus
  })

  return (
    <div className="bg-white rounded-xl shadow-sm border border-slate-100 mt-8">

      {/* Section Header */}
      <div className="flex justify-between items-center p-6">
        <div>
          <h2 className="text-lg font-semibold text-slate-800">
            Recent Complaints
          </h2>

          <p className="text-sm text-slate-500 mt-1">
            Latest complaints submitted by citizens
          </p>
        </div>

        <button className="text-sm text-blue-600 font-medium hover:text-blue-800">
          View All
        </button>
      </div>

      {/* Search and Status Filter */}
      <div className="px-6 pb-4 flex flex-col md:flex-row gap-4">

        <input
          type="text"
          placeholder="Search by ticket, complaint or citizen..."
          value={searchTerm}
          onChange={(event) => setSearchTerm(event.target.value)}
          className="w-full md:w-96 border border-slate-200 rounded-lg px-4 py-2 text-sm outline-none focus:ring-2 focus:ring-blue-500"
        />

        <select
          value={selectedStatus}
          onChange={(event) => setSelectedStatus(event.target.value)}
          className="border border-slate-200 rounded-lg px-4 py-2 text-sm outline-none focus:ring-2 focus:ring-blue-500"
        >
          <option value="All">All Statuses</option>
          <option value="Submitted">Submitted</option>
          <option value="In Progress">In Progress</option>
          <option value="Resolved">Resolved</option>
        </select>

      </div>

{/* Result Count */}
<div className="px-6 pb-4 text-sm text-slate-500">
  Showing <span className="font-semibold text-slate-700">
    {filteredComplaints.length}
  </span> of {complaints.length} complaints
</div>
      {/* Complaints Table */}
      <div className="overflow-x-auto">
        <table className="w-full text-sm text-left">

          <thead className="bg-slate-50 text-slate-500 uppercase text-xs">
            <tr>
              <th className="px-6 py-4">Ticket Number</th>
              <th className="px-6 py-4">Complaint</th>
              <th className="px-6 py-4">Citizen</th>
              <th className="px-6 py-4">Department</th>
              <th className="px-6 py-4">Priority</th>
              <th className="px-6 py-4">Status</th>
              <th className="px-6 py-4">Action</th>
            </tr>
          </thead>

          <tbody className="divide-y divide-slate-100">
            {filteredComplaints.length === 0 ? (
              <tr>
                <td
                  colSpan={7}
                  className="text-center py-8 text-slate-500"
                >
                  No complaints found.
                </td>
              </tr>
            ) : (
              filteredComplaints.map((complaint) => (
                <tr
                  key={complaint.ticketNumber}
                  className="hover:bg-slate-50"
                >
                  <td className="px-6 py-4 font-medium text-blue-600">
                    {complaint.ticketNumber}
                  </td>

                  <td className="px-6 py-4 text-slate-700">
                    {complaint.title}
                  </td>

                  <td className="px-6 py-4 text-slate-600">
                    {complaint.citizen}
                  </td>

                  <td className="px-6 py-4 text-slate-600">
                    {complaint.department}
                  </td>

                  <td className="px-6 py-4">
                    <StatusBadge status={complaint.priority} />
                  </td>

                  <td className="px-6 py-4">
                    <StatusBadge status={complaint.status} />
                  </td>

                  <td className="px-6 py-4">
                    <button className="text-blue-600 hover:text-blue-800">
                      <Eye size={18} />
                    </button>
                  </td>
                </tr>
              ))
            )}
          </tbody>

        </table>
      </div>

    </div>
  )
}

export default RecentComplaints
