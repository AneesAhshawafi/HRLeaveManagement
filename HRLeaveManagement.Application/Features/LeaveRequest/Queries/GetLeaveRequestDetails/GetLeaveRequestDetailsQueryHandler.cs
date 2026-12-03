using HRLeaveManagement.Application.Contracts.Identity;
using HRLeaveManagement.Application.Contracts.Logging;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Application.Exceptions;
using HRLeaveManagement.Application.MappingProfiles;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HRLeaveManagement.Application.Features.LeaveRequest.Queries.GetLeaveRequestDetails
{
    public class GetLeaveRequestDetailsQueryHandler : IRequestHandler<GetLeaveRequestDetailsQuery, LeaveRequestDetailsDto>
    {
        private readonly IAppLogger<GetLeaveRequestDetailsQueryHandler> _logger;
        private readonly ILeaveRequestRepository _leaveRequestRepository;
        private readonly IUserService _userService;
        public GetLeaveRequestDetailsQueryHandler(IAppLogger<GetLeaveRequestDetailsQueryHandler> logger, ILeaveRequestRepository leaveRequestRepository, IUserService userService)
        {
            this._logger = logger;
            this._leaveRequestRepository = leaveRequestRepository;
            this._userService = userService;

        }

        public async Task<LeaveRequestDetailsDto> Handle(GetLeaveRequestDetailsQuery request, CancellationToken cancellationToken)
        {
            //Query the leave request from the database
            var leaveRequest = await _leaveRequestRepository.GetLeaveRequestWithDetails(request.Id);
            if (leaveRequest is null)
                return null!;

            if (!_userService.IsAdministrator && leaveRequest.RequestingEmployeeId != _userService.UserId)
                throw new ForbiddenAccessException();
        
            //Convert the data objects to DTO objects
            var data = leaveRequest.ToDetailsDto();
            data.Employee = await _userService.GetEmployee(leaveRequest.RequestingEmployeeId);

            //logging the information that the leave request was retrieved successfully
            _logger.LogInformation("LeaveRequest was retrieved successfully");

            //return the DTO object
            return data;
        }
    }
}
