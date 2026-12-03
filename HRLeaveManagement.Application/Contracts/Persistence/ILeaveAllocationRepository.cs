using HRLeaveManagement.Domain;

namespace HRLeaveManagement.Application.Contracts.Persistence
{
    public interface ILeaveAllocationRepository : IGenericRepository<LeaveAllocation>
    { 
    Task<LeaveAllocation> GetLeaveAllocationWithDetails(int id, CancellationToken cancellationToken = default);
    Task<List<LeaveAllocation>> GetLeaveAllocationsWithDetails(CancellationToken cancellationToken = default);
    Task<List<LeaveAllocation>> GetLeaveAllocationsWithDetails(string userId, CancellationToken cancellationToken = default);

    Task<bool> AllocationExists(string userId, int leaveTypeId, int period, CancellationToken cancellationToken = default);
    Task AddAllocations(List<LeaveAllocation> allocations);
    Task<LeaveAllocation> GetUserAllocation(string userId, int leaveTypeId, CancellationToken cancellationToken = default);

    Task<bool> IsLeaveAllocationExist(int id, CancellationToken cancellationToken = default);


    }


}
