using HRLeaveManagement.Application.Contracts.Identity;
using HRLeaveManagement.Application.Contracts.Logging;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Application.Features.LeaveRequest.Queries.GetAllLeaveRequests;
using HRLeaveManagement.Application.MappingProfiles;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HRLeaveManagement.Application.Features.LeaveAllocation.Queries.GetAllLeaveAllocations
{
    public class GetLeaveAllocationsQueryHandler : IRequestHandler<GetLeaveAllocationsQuery, List<LeaveAllocationDto>>
    {
        private readonly ILeaveAllocationRepository _leaveAllocationRepository;
        private readonly IAppLogger<GetLeaveAllocationsQueryHandler> _logger;
        private readonly IUserService _userService;

        public GetLeaveAllocationsQueryHandler(ILeaveAllocationRepository leaveAllocationRepository, IAppLogger<GetLeaveAllocationsQueryHandler> logger, IUserService userService)
        {
            _leaveAllocationRepository = leaveAllocationRepository;
            _logger = logger;
            _userService = userService;
        }

        public async Task<List<LeaveAllocationDto>> Handle(GetLeaveAllocationsQuery request, CancellationToken cancellationToken)
        {


            //var leaveRequests = new List<HRLeaveManagement.Domain.LeaveRequest>();
            //var requests = new List<LeaveRequestDto>();

            //if (request.OnlyMyRequests)
            //{
            //    var userId = _userService.UserId;
            //    leaveRequests = await _leaveRequestRepository.GetLeaveRequestsWithDetails(userId);
            //    var employee = await _userService.GetEmployee(userId);
            //    requests = _mapper.Map<List<LeaveRequestDto>>(leaveRequests);
            //    foreach (var req in requests)
            //    {
            //        req.Employee = employee;
            //    }
            //}
            //else
            //{
            //    leaveRequests = await _leaveRequestRepository.GetLeaveRequestsWithDetails();
            //    requests = _mapper.Map<List<LeaveRequestDto>>(leaveRequests);
            //    foreach (var req in requests)
            //    {
            //        req.Employee = await _userService.GetEmployee(req.RequestingEmployeeId);
            //    }
            //}

            //return requests;

            var leaveAllocations = new List<HRLeaveManagement.Domain.LeaveAllocation>();
            var leaveAllocationDtos = new List<LeaveAllocationDto>();

            if (request.OnlyMyAllocations)
            {
                var userId = _userService.UserId;
                leaveAllocations = await _leaveAllocationRepository.GetLeaveAllocationsWithDetails(userId);
                leaveAllocationDtos = leaveAllocations.ToDtoList();
            }
            else
            {
                leaveAllocations = await _leaveAllocationRepository.GetLeaveAllocationsWithDetails();
                leaveAllocationDtos = leaveAllocations.ToDtoList();
            }

            //return List of DTO objects
            return leaveAllocationDtos;
        }
    }
}
