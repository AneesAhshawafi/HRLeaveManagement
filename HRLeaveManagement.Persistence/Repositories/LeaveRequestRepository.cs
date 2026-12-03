using HRLeaveManagement.Domain;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Persistence.DatabaseContext;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HRLeaveManagement.Persistence.Repositories
{
    public class LeaveRequestRepository : GenericRepository<LeaveRequest>, ILeaveRequestRepository
    {
        public LeaveRequestRepository(HRDatabaseContext context) : base(context)
        {
        }

        public async Task<List<LeaveRequest>> GetLeaveRequestsWithDetails(CancellationToken cancellationToken = default)
        {
            var leaveRequests = await _context.leaveRequests
                .Where(q => !string.IsNullOrEmpty(q.RequestingEmployeeId))
                .Include(q => q.LeaveType).AsNoTracking().ToListAsync(cancellationToken);
            return leaveRequests;
        }

        public async Task<List<LeaveRequest>> GetLeaveRequestsWithDetails(string userId, CancellationToken cancellationToken = default)
        {
            var leaveRequests = await _context.leaveRequests
                .Where(q => q.RequestingEmployeeId == userId)
                .Include(q => q.LeaveType)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
            return leaveRequests;
        }

        public async Task<LeaveRequest?> GetLeaveRequestWithDetails(int id, CancellationToken cancellationToken = default)
        {
            return await _context.leaveRequests
                .Include(q => q.LeaveType)
                .AsNoTracking()
                .FirstOrDefaultAsync(q => q.Id == id, cancellationToken);
        }
    }
    
}
