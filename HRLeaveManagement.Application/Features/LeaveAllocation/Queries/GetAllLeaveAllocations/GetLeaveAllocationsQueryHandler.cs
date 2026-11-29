using AutoMapper;
using HRLeaveManagement.Application.Contracts.Identity;
using HRLeaveManagement.Application.Contracts.Logging;
using HRLeaveManagement.Application.Contracts.Presistence;
using HRLeaveManagement.Application.Features.LeaveRequest.Queries.GetAllLeaveRequests;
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
        private readonly IMapper _mapper;
        private readonly ILeaveAllocationRepository _leaveAllocationRepository;
        private readonly IAppLogger<GetLeaveAllocationsQueryHandler> _logger;
        private readonly IUserService _userService;

        public GetLeaveAllocationsQueryHandler(IMapper mapper, ILeaveAllocationRepository leaveAllocationRepository, IAppLogger<GetLeaveAllocationsQueryHandler> logger, IUserService userService)
        {
            _mapper = mapper;
            _leaveAllocationRepository = leaveAllocationRepository;
            _logger = logger;
            _userService = userService;
        }

        public async Task<List<LeaveAllocationDto>> Handle(GetLeaveAllocationsQuery request, CancellationToken cancellationToken)
        {


            //var leaveRequests = new List<ClassLibrary1HRLeaveManagement.Domain.LeaveRequest>();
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

            var leaveAllocations = new List<ClassLibrary1HRLeaveManagement.Domain.LeaveAllocation>();
            var leaveAllocationDtos = new List<LeaveAllocationDto>();

            if (request.OnlyMyAllocations)
            {
                var userId = _userService.UserId;
                leaveAllocations = await _leaveAllocationRepository.GetLeaveAllocationsWithDetails(userId);
                leaveAllocationDtos = _mapper.Map<List<LeaveAllocationDto>>(leaveAllocations);
            }
            else
            {
                leaveAllocations = await _leaveAllocationRepository.GetLeaveAllocationsWithDetails();
                leaveAllocationDtos = _mapper.Map<List<LeaveAllocationDto>>(leaveAllocations);
            }

            //return List of DTO objects
            return leaveAllocationDtos;
        }
    }
}
