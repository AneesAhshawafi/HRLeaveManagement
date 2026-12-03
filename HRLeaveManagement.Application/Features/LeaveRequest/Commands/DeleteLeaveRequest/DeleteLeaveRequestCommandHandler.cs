using HRLeaveManagement.Application.Contracts.Identity;
using HRLeaveManagement.Application.Contracts.Logging;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Application.Exceptions;
using MediatR;

namespace HRLeaveManagement.Application.Features.LeaveRequest.Commands.DeleteLeaveRequest;

public class DeleteLeaveRequestCommandHandler : IRequestHandler<DeleteLeaveRequestCommand>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly IAppLogger<DeleteLeaveRequestCommandHandler> _logger;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserService _userService;

    public DeleteLeaveRequestCommandHandler(ILeaveRequestRepository leaveRequestRepository, IAppLogger<DeleteLeaveRequestCommandHandler> logger, IUnitOfWork unitOfWork, IUserService userService)
    {
        _leaveRequestRepository = leaveRequestRepository;
        _logger = logger;
        _unitOfWork = unitOfWork;
        _userService = userService;
    }

    public async Task Handle(DeleteLeaveRequestCommand request, CancellationToken cancellationToken)
    {
        var leaveRequest = await _leaveRequestRepository.GetByIdAsync(request.Id);

        if (leaveRequest == null)
        {
            
            _logger.LogError($"Leave request with ID {request.Id} not found.");
            throw new NotFoundException(nameof(LeaveRequest), request.Id);
        }

        if (!_userService.IsAdministrator && leaveRequest.RequestingEmployeeId != _userService.UserId)
        {
            throw new ForbiddenAccessException();
        }

        await _leaveRequestRepository.DeleteAsync(leaveRequest);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation($"LeaveRequest {leaveRequest.Id} is successfully deleted.");
    }
}
