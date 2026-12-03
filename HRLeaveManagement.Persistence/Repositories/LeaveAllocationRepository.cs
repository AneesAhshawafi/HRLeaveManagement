using HRLeaveManagement.Domain;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Application.Exceptions;
using HRLeaveManagement.Persistence.DatabaseContext;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HRLeaveManagement.Persistence.Repositories
{
    public class LeaveAllocationRepository : GenericRepository<LeaveAllocation>, ILeaveAllocationRepository
    {
        public LeaveAllocationRepository(HRDatabaseContext context) : base(context)
        {
        }

        public async Task AddAllocations(List<LeaveAllocation> allocations)
        {
            await _context.leaveAllocations.AddRangeAsync(allocations);
        }

        public async Task<bool> AllocationExists(string userId, int leaveTypeId, int period, CancellationToken cancellationToken = default)
        {
            return await _context.leaveAllocations.
                AnyAsync(q => q.EmployeeId == userId
                && q.LeaveTypeId == leaveTypeId
                && q.Period == period,
                cancellationToken);
        }
        public async Task<List<LeaveAllocation>> GetLeaveAllocationsWithDetails(CancellationToken cancellationToken = default)
        {
            return await _context.leaveAllocations
                .Include(q => q.LeaveType)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task<List<LeaveAllocation>> GetLeaveAllocationsWithDetails(string userId, CancellationToken cancellationToken = default)
        {
            return await _context.leaveAllocations
                .Where(q => q.EmployeeId == userId)
                .Include(q => q.LeaveType)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task<LeaveAllocation> GetLeaveAllocationWithDetails(int id, CancellationToken cancellationToken = default)
        {
            var leaveAllocation = await _context.leaveAllocations
                .Include(q => q.LeaveType)
                .AsNoTracking()
                .FirstOrDefaultAsync(q => q.Id == id, cancellationToken);
            if(leaveAllocation == null)
            {
                throw new NotFoundException(nameof(LeaveAllocation), id);
            }
            return leaveAllocation;
        }

        public async Task<LeaveAllocation> GetUserAllocation(string userId, int leaveTypeId, CancellationToken cancellationToken = default)
        {
            var leaveAllocation = await _context.leaveAllocations
                .FirstOrDefaultAsync(q => q.EmployeeId == userId && q.LeaveTypeId == leaveTypeId, cancellationToken);
            if(leaveAllocation == null)
            {
                throw new NotFoundException(nameof(LeaveAllocation), userId);
            }
            return leaveAllocation;
        }

        public async Task<bool> IsLeaveAllocationExist(int id, CancellationToken cancellationToken = default)
        {
            return await _context.leaveAllocations
                .AnyAsync(q => q.Id == id, cancellationToken);
        }

        
    }
}
