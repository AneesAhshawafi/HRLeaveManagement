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

namespace HRLeaveManagement.Application.Features.LeaveAllocation.Commands.UpdateLeaveAllocation
{
    public class UpdateLeaveAllocationCommandHandler : IRequestHandler<UpdateLeaveAllocationCommand, Unit>
    {
        private readonly ILeaveAllocationRepository _leaveAllocationRepository;
        private readonly ILeaveTypeRepository _leaveTypeRepository;
        private readonly IAppLogger<UpdateLeaveAllocationCommandHandler> _logger;
        private readonly IUnitOfWork _unitOfWork;
        public UpdateLeaveAllocationCommandHandler(ILeaveAllocationRepository leaveAllocationRepository, ILeaveTypeRepository leaveTypeRepository, IAppLogger<UpdateLeaveAllocationCommandHandler> logger, IUnitOfWork unitOfWork)
        {
            _leaveAllocationRepository = leaveAllocationRepository;
            _leaveTypeRepository = leaveTypeRepository;
            _logger = logger;
            _unitOfWork = unitOfWork;
        }

        public async Task<Unit> Handle(UpdateLeaveAllocationCommand request, CancellationToken cancellationToken)
        {
            //get the original leave allocation from the database
            var leaveAllocationToUpdate = await _leaveAllocationRepository.GetByIdAsync(request.Id);

            if(leaveAllocationToUpdate == null)
            {
                //logging the error for leave allocation not found
                _logger.LogError($"Leave allocation with ID {request.Id} not found.");
                //throwing a not found exception if the leave allocation does not exist
                throw new NotFoundException(nameof(HRLeaveManagement.Domain.LeaveAllocation), request.Id);
            }
            //Convert the UpdateLeaveAllocationCommand Object to Domain object
            request.MapTo(leaveAllocationToUpdate);

            //Update the leave allocation in the database
            await _leaveAllocationRepository.UpdateAsync(leaveAllocationToUpdate);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            //logging the successful update of the leave allocation
            _logger.LogInformation($"Leave allocation with ID {request.Id} has been updated successfully.");

            //return nothing
            return Unit.Value;


        }
    
    }
}
