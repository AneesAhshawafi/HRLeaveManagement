using HRLeaveManagement.Domain;

namespace HRLeaveManagement.Application.Contracts.Persistence
{
    public interface ILeaveTypeRepository : IGenericRepository<LeaveType>
    {
        Task<bool> IsLeaveTypeUnique(string name, CancellationToken cancellationToken = default);
        Task<bool> IsLeaveTypeExist(int id, CancellationToken cancellationToken = default);
    }


}
