using HRLeaveManagement.Application.Contracts.Identity;
using HRLeaveManagement.Application.Contracts.Logging;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Application.MappingProfiles;
using MediatR;

namespace HRLeaveManagement.Application.Features.LeaveRequest.Queries.GetAllLeaveRequests
{
    public class GetLeaveRequestsQueryHandler : IRequestHandler<GetLeaveRequestsQuery, List<LeaveRequestDto>>
    {
        private readonly IAppLogger<GetLeaveRequestsQueryHandler> _logger;
        private readonly ILeaveRequestRepository _leaveRequestRepository;
        private readonly IUserService _userService;
        public GetLeaveRequestsQueryHandler(IAppLogger<GetLeaveRequestsQueryHandler> logger, ILeaveRequestRepository leaveRequestRepository, IUserService userService)
        {
            this._logger = logger;
            this._leaveRequestRepository = leaveRequestRepository;
            this._userService = userService;
        }

        public async Task<List<LeaveRequestDto>> Handle(GetLeaveRequestsQuery request, CancellationToken cancellationToken)
        {
            var leaveRequests = new List<HRLeaveManagement.Domain.LeaveRequest>();
            var requests = new List<LeaveRequestDto>();

            if (request.OnlyMyRequests)
            {
                var userId = _userService.UserId;
                leaveRequests = await _leaveRequestRepository.GetLeaveRequestsWithDetails(userId);
                var employee = await _userService.GetEmployee(userId);
                requests = leaveRequests.ToDtoList();
                foreach(var req in requests)
                {
                    req.Employee = employee;
                }
            }
            else
            {
                leaveRequests = await _leaveRequestRepository.GetLeaveRequestsWithDetails();
                requests = leaveRequests.ToDtoList();
                foreach (var req in requests)
                {
                    req.Employee = await _userService.GetEmployee(req.RequestingEmployeeId);
                }
            }


           
            return requests;

        }
    }
}
