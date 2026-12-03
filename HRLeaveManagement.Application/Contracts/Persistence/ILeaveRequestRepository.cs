using HRLeaveManagement.Domain;

namespace HRLeaveManagement.Application.Contracts.Persistence
{
    public interface ILeaveRequestRepository : IGenericRepository<LeaveRequest>
    { 
        Task<LeaveRequest?> GetLeaveRequestWithDetails(int id, CancellationToken cancellationToken = default);
        Task<List<LeaveRequest>> GetLeaveRequestsWithDetails(CancellationToken cancellationToken = default);
        Task<List<LeaveRequest>> GetLeaveRequestsWithDetails(string userId, CancellationToken cancellationToken = default);

    }


}
