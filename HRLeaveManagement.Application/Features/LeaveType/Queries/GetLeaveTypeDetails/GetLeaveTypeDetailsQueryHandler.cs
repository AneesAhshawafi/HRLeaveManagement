using HRLeaveManagement.Application.Contracts.Logging;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Application.Features.LeaveType.Queries.GetAllLeaveTypes;
using HRLeaveManagement.Application.MappingProfiles;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HRLeaveManagement.Application.Features.LeaveType.Queries.GetLeaveTypeDetails
{
    public class GetLeaveTypeDetailsQueryHandler : IRequestHandler<GetLeaveTypeDetailsQuery, LeaveTypeDetailsDto>
    {
        private readonly ILeaveTypeRepository _leaveTypeRepository;
        private readonly IAppLogger<GetLeaveTypeDetailsQueryHandler> _logger;
        public GetLeaveTypeDetailsQueryHandler(ILeaveTypeRepository leaveTypeRepository, IAppLogger<GetLeaveTypeDetailsQueryHandler> logger)
        {
            this._leaveTypeRepository = leaveTypeRepository;
            this._logger = logger;
        }

        public async Task<LeaveTypeDetailsDto> Handle(GetLeaveTypeDetailsQuery request, CancellationToken cancellationToken)
        {
            //Queryable the database
            var leaveType =  await _leaveTypeRepository.GetByIdAsync(request.id);
            if (leaveType is null)
                return null!;

            //Convert the data objects to DTO objects
            var data = leaveType.ToDetailsDto();

            //logging the information that the leave types were retrieved successfully
            _logger.LogInformation("Leave type retrieved successfully.");

            //return List of DTO objects
            return data;
           

        }
    }
}
