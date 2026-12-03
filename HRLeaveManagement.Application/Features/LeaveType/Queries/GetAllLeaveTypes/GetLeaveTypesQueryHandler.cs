using HRLeaveManagement.Application.Contracts.Logging;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Application.MappingProfiles;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HRLeaveManagement.Application.Features.LeaveType.Queries.GetAllLeaveTypes
{
    public class GetLeavetypesQueryHandler : IRequestHandler<GetLeaveTypesQuery, List<LeaveTypeDto>>
    {
        private readonly ILeaveTypeRepository _leaveTypeRepository;
        private readonly IAppLogger<GetLeavetypesQueryHandler> _logger;
        public GetLeavetypesQueryHandler(ILeaveTypeRepository leaveTypeRepository, IAppLogger<GetLeavetypesQueryHandler> logger) 
        {
            this._leaveTypeRepository = leaveTypeRepository;
            this._logger = logger;

        }

        public async Task<List<LeaveTypeDto>> Handle(GetLeaveTypesQuery request, CancellationToken cancellationToken)
        {
            //Queryable the database
            var leaveTypes =await _leaveTypeRepository.GetAllAsync();
             
            //Convert the data objects to DTO objects
            var data = leaveTypes.ToDtoList();

            //logging the information that the leave types were retrieved successfully
            _logger.LogInformation("LeaveTypes were retrieved successfully");

            //return List of DTO objects
            return data;
        }
    }
}
