using HRLeaveManagement.Application.Contracts.Email;
using HRLeaveManagement.Application.Contracts.Identity;
using HRLeaveManagement.Application.Contracts.Logging;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Application.Exceptions;
using HRLeaveManagement.Application.MappingProfiles;
using HRLeaveManagement.Application.Models;
using HRLeaveManagement.Application.Models.Email;
using MediatR;

namespace HRLeaveManagement.Application.Features.LeaveRequest.Commands.UpdateLeaveRequest;

public class UpdateLeaveRequestCommandHandler : IRequestHandler<UpdateLeaveRequestCommand, Unit>
{
    private readonly IEmailSender _emailSender;
    private readonly IAppLogger<UpdateLeaveRequestCommandHandler> _logger;
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly ILeaveTypeRepository _leaveTypeRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserService _userService;

    public UpdateLeaveRequestCommandHandler(
         ILeaveRequestRepository leaveRequestRepository,
         ILeaveTypeRepository leaveTypeRepository,
         IEmailSender emailSender,
         IAppLogger<UpdateLeaveRequestCommandHandler> logger,
         IUnitOfWork unitOfWork,
         IUserService userService)
    {
        this._leaveRequestRepository = leaveRequestRepository;
        this._leaveTypeRepository = leaveTypeRepository;
        this._emailSender = emailSender;
        this._logger = logger;
        _unitOfWork = unitOfWork;
        _userService = userService;
    }

    public async Task<Unit> Handle(UpdateLeaveRequestCommand request, CancellationToken cancellationToken)
    {
        var leaveRequest = await _leaveRequestRepository.GetByIdAsync(request.Id);

        if (leaveRequest is null)
        {
            
            _logger.LogError($"Leave request with ID {request.Id} not found.");
            throw new NotFoundException(nameof(LeaveRequest), request.Id);
        }

        if (!_userService.IsAdministrator && leaveRequest.RequestingEmployeeId != _userService.UserId)
        {
            throw new ForbiddenAccessException();
        }


        request.MapTo(leaveRequest);

        await _leaveRequestRepository.UpdateAsync(leaveRequest);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            // send confirmation email
            var email = new EmailMessage
            {
                To = "4nis.dev@gmail.com", /* Get email from employee record */
                Body = $"Your leave request for {request.StartDate:D} to {request.EndDate:D} " +
                        $"has been updated successfully.",
                Subject = "Leave Request Updated"
            };

            await _emailSender.SendEmailAsync(email);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex.Message);
        }

        return Unit.Value;
    }
}
