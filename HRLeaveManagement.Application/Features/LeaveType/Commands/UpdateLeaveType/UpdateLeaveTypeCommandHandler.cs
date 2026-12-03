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

namespace HRLeaveManagement.Application.Features.LeaveType.Commands.UpdateLeaveType
{
    public class UpdateLeaveTypeCommandHandler : IRequestHandler<UpdateLeaveTypeCommand, Unit>
    {
        private readonly ILeaveTypeRepository _leaveTypeRepository;
        private readonly IAppLogger<UpdateLeaveTypeCommandHandler> _logger;
        private readonly IUnitOfWork _unitOfWork;
        public UpdateLeaveTypeCommandHandler(ILeaveTypeRepository leaveTypeRepository, IAppLogger<UpdateLeaveTypeCommandHandler> logger, IUnitOfWork unitOfWork)
        {
            this._leaveTypeRepository = leaveTypeRepository;
            this._logger = logger;
            this._unitOfWork = unitOfWork;
        }
        public async Task<Unit> Handle(UpdateLeaveTypeCommand request, CancellationToken cancellationToken)
        {
            //get the original leaveType object
            var leaveTypeToUpdate = await _leaveTypeRepository.GetByIdAsync(request.Id);

            if(leaveTypeToUpdate == null)
            {
                _logger.LogError($"Leave type with ID {request.Id} not found.");
                throw new NotFoundException(nameof(HRLeaveManagement.Domain.LeaveType), request.Id);
            }

            // Convert to domain entity object.
            request.MapTo(leaveTypeToUpdate);

            // Update the data in the database.
            await _leaveTypeRepository.UpdateAsync(leaveTypeToUpdate);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            //return the unit value to indicate that the command has been handled successfully.
            return Unit.Value;

        }
    }
}
