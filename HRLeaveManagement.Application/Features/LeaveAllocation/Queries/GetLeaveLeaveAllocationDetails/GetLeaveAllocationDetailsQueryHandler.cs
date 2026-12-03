using HRLeaveManagement.Application.Contracts.Logging;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Application.MappingProfiles;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HRLeaveManagement.Application.Features.LeaveAllocation.Queries.GetLeaveLeaveAllocationDetails
{
    public class GetLeaveAllocationDetailsQueryHandler : IRequestHandler<GetLeaveAllocationDetailsQuery, LeaveAllocationDetailsDto>
    {
        private readonly ILeaveAllocationRepository _leaveAllocationRepository;
        private readonly IAppLogger<GetLeaveAllocationDetailsQueryHandler> _logger;

        public GetLeaveAllocationDetailsQueryHandler(ILeaveAllocationRepository leaveAllocationRepository, IAppLogger<GetLeaveAllocationDetailsQueryHandler> logger)
        {
            _leaveAllocationRepository = leaveAllocationRepository;
            _logger = logger;
        }

        public async Task<LeaveAllocationDetailsDto> Handle(GetLeaveAllocationDetailsQuery request, CancellationToken cancellationToken)
        {
            //Get the leave allocation details from the database using the repository
            var leaveAllocationDetails = await _leaveAllocationRepository.GetLeaveAllocationWithDetails(request.Id);
            if (leaveAllocationDetails is null)
                return null!;

            //convert the data objects to DTO objects
            var leaveAllocationDetailsDto = leaveAllocationDetails.ToDetailsDto();

            //logging the information that the leave allocation details were retrieved successfully
            _logger.LogInformation($"LeaveAllocation details for Id {request.Id} were retrieved successfully");

            //return the DTO object
            return leaveAllocationDetailsDto;
        }
    }
}
