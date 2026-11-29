using HRLeaveManagement.BlazorUI.Models.LeaveRequests;
using HRLeaveManagement.BlazorUI.Services.Base;

namespace HRLeaveManagement.BlazorUI.Contracts
{
    public interface ILeaveRequestService
    {
        Task<Response<Guid>> CreateLeaveRequest(LeaveRequestVM leaveRequest);
        Task<AdminLeaveRequestViewVM> GetAdminLeaveRequests();
        Task<List<LeaveRequestVM>> GetLeaveRequests();
        Task<LeaveRequestVM> GetLeaveRequest(int id);
        Task ApproveLeaveRequest(int id, bool approvalStatus);
        Task<EmployeeLeaveRequestViewVM> GetUserLeaveRequests();
        Task<Response<Guid>> CancelLeaveRequest(int id);
    }
}
