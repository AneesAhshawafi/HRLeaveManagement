using AutoMapper;
using HRLeaveManagement.BlazorUI.Contracts;
using HRLeaveManagement.BlazorUI.Models.LeaveAllocations;
using HRLeaveManagement.BlazorUI.Models.LeaveRequests;
using HRLeaveManagement.BlazorUI.Models.LeaveTypes;
using HRLeaveManagement.BlazorUI.Services.Base;
using Microsoft.JSInterop;

namespace HRLeaveManagement.BlazorUI.Services
{
    public class LeaveRequestService : BaseHttpService, ILeaveRequestService
    {
        private readonly IMapper _mapper;
        public LeaveRequestService(IClient client, ILocalStorageService localStorageService, IMapper mapper) : base(client, localStorageService)
        {
            _mapper = mapper;
        }

        public async Task ApproveLeaveRequest(int id, bool approvalStatus)
        {
            try
            {
                var request = new ChangeLeaveRequestApprovalCommand
                {
                    Approved = approvalStatus,
                    Id = id
                };
                await _client.UpdateApprovalAsync(request);

            }
            catch (Exception){
                throw;
            }
        }

        public async Task<Response<Guid>> CancelLeaveRequest(int id)
        {
            try
            {
                var response = new Response<Guid>();
                var request = new CancelLeaveRequestCommand
                {
                    Id = id
                };
                await _client.CancelRequestAsync(request);
                return response;

            }
            catch(ApiException ex)
            {
                throw;
            }
        }

        public async Task<Response<Guid>> CreateLeaveRequest(LeaveRequestVM leaveRequest)
        {
            try
            {
                var createLeaveRequestCommand = _mapper.Map<CreateLeaveRequestCommand>(leaveRequest);
                await AddBearerToken();
                await _client.LeaveRequestsPOSTAsync(createLeaveRequestCommand);
                return new Response<Guid>() { Success = true, Message = "Creation Successful" };
            }
            catch (ApiException ex)
            {
                return ConvertApiExceptions<Guid>(ex);
            }
        }

        public async Task<AdminLeaveRequestViewVM> GetAdminLeaveRequests()
        {
            var leaveRequests = await _client.LeaveRequestsAllAsync(onlyMyRequests: false);
            var model = new AdminLeaveRequestViewVM
            {
                TotalRequests = leaveRequests.Count,
                ApprovedRequests = leaveRequests.Count(q => q.Approved == true),
                PendingRequests = leaveRequests.Count(q => q.Approved == null),
                RejectedRequests = leaveRequests.Count(q => q.Approved == false),
                LeaveRequests = _mapper.Map<List<LeaveRequestVM>>(leaveRequests)
            };
            return model;
        }

        public async Task<LeaveRequestVM> GetLeaveRequest(int id)
        {
           var leaveRequest = await _client.LeaveRequestsGETAsync(id);
            var leaveRequestVM = _mapper.Map<LeaveRequestVM>(leaveRequest);
            return leaveRequestVM;
        }

        public Task<List<LeaveRequestVM>> GetLeaveRequests()
        {
            throw new NotImplementedException();
        }

        public async Task<EmployeeLeaveRequestViewVM> GetUserLeaveRequests()
        {

            var leaveRequests = await _client.LeaveRequestsAllAsync(onlyMyRequests: true);
            var leaveAllocations = await _client.LeaveAllocationsAllAsync(onlyMyAllocations: true);
            var model = new EmployeeLeaveRequestViewVM
            {
                LeaveRequests = _mapper.Map<List<LeaveRequestVM>>(leaveRequests),
                LeaveAllocations = _mapper.Map<List<LeaveAllocationVM>>(leaveAllocations)

            };
            return model;
        }
    }
}
