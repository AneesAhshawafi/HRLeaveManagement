using HRLeaveManagement.Application.Contracts.Email;
using HRLeaveManagement.Application.Contracts.Identity;
using HRLeaveManagement.Application.Contracts.Logging;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Application.Exceptions;
using HRLeaveManagement.Application.Models;
using HRLeaveManagement.Application.Models.Email;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HRLeaveManagement.Application.Features.LeaveRequest.Commands.CancelLeaveRequest
{
    public class CancelLeaveRequestCommandHandler : IRequestHandler<CancelLeaveRequestCommand, Unit>
    {
        private readonly IAppLogger<CancelLeaveRequestCommandHandler> _logger;
        private readonly IEmailSender _emailSender;
        private readonly ILeaveRequestRepository _leaveRequestRepository;
        private readonly ILeaveAllocationRepository _leaveAllocationRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserService _userService;

        public CancelLeaveRequestCommandHandler(IAppLogger<CancelLeaveRequestCommandHandler> logger, IEmailSender emailSender, ILeaveRequestRepository leaveRequestRepository, ILeaveAllocationRepository leaveAllocationRepository, IUnitOfWork unitOfWork, IUserService userService)
        {
            _logger = logger;
            _emailSender = emailSender;
            _leaveRequestRepository = leaveRequestRepository;
            _leaveAllocationRepository = leaveAllocationRepository;
            _unitOfWork = unitOfWork;
            _userService = userService;
        }

        public async Task<Unit> Handle(CancelLeaveRequestCommand request, CancellationToken cancellationToken)
        {
            var leaveRequest = await _leaveRequestRepository.GetByIdAsync(request.Id);
            
            if(leaveRequest == null)
            {
                _logger.LogInformation($"Leave request with id {request.Id} not found.");
                throw new NotFoundException($"Leave request with id {request.Id} not found.");
            }
            if (!_userService.IsAdministrator && leaveRequest.RequestingEmployeeId != _userService.UserId)
            {
                throw new ForbiddenAccessException();
            }
            leaveRequest.Cancelled = true;

            await _leaveRequestRepository.UpdateAsync(leaveRequest);


            //if already approved, Re-evaluate the employee's allocations for the leave type
            if(leaveRequest.Approved == true)
            {
                int daysRequested = (int)(leaveRequest.EndDate - leaveRequest.StartDate).TotalDays;
                var allocation = await _leaveAllocationRepository.GetUserAllocation(leaveRequest.RequestingEmployeeId, leaveRequest.LeaveTypeId);
                allocation.NumberOfDays += daysRequested;
                await _leaveAllocationRepository.UpdateAsync(allocation);
            }
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            try
            {
                // send confirmation email
                var email = new EmailMessage
                {
                    To = "4nis.dev@gmail.com",
                    Body = $"Your leave request for {leaveRequest.StartDate:D} to {leaveRequest.EndDate:D} has been cancelled.",
                    Subject = "Leave Request Cancelled"
                };
                await _emailSender.SendEmailAsync(email);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error sending cancellation email for leave request {leaveRequest.Id}: {ex.Message}");

            }
           
            return Unit.Value;
        }
    }
}
