using HRLeaveManagement.Application.Contracts.Logging;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Application.Exceptions;
using HRLeaveManagement.Application.MappingProfiles;
using MediatR;


namespace HRLeaveManagement.Application.Features.LeaveType.Commands.CreateLeaveType
{
    public class CreateLeaveTypeCommandHandler : IRequestHandler<CreateLeaveTypeCommand, int>
    {
        private readonly ILeaveTypeRepository _leaveTypeRepository;
        private readonly IAppLogger<CreateLeaveTypeCommandHandler> _logger;
        private readonly IUnitOfWork _unitOfWork;
        public CreateLeaveTypeCommandHandler(ILeaveTypeRepository leaveTypeRepository, IAppLogger<CreateLeaveTypeCommandHandler> logger, IUnitOfWork unitOfWork)
        {
            this._leaveTypeRepository = leaveTypeRepository;
            this._logger = logger;
            this._unitOfWork = unitOfWork;
        }


        public async Task<int> Handle(CreateLeaveTypeCommand request, CancellationToken cancellationToken)
        {
            //Convert to domain entity object
            var LeaveTypeToCreate = request.ToEntity();
            //add to database
            await _leaveTypeRepository.CreateAsync(LeaveTypeToCreate);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Leave Type was created successfully");
            //return recored id
            return LeaveTypeToCreate.Id;
        }
    }
}
