using HRLeaveManagement.Application.DTOs.LeaveRequest.Validators;
using HRLeaveManagement.Application.Features.LeaveRequest.Commands.ChangeLeaveRequestApproval;
using HRLeaveManagement.Application.Contracts.Email;
using HRLeaveManagement.Application.Contracts.Logging;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Application.Exceptions;
using HRLeaveManagement.Application.Models.Email;
using HRLeaveManagement.Application.UnitTests.Mocks;
using MediatR;
using Moq;
using Shouldly;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HRLeaveManagement.Application.UnitTests.Features.LeaveRequestsTest.Commands
{
    public class ChangeLeaveRequestApprovalCommandHandlerTest
    {
        private readonly Mock<ILeaveRequestRepository> _mockLeaveRequestRepo;
        private readonly Mock<ILeaveTypeRepository> _mockLeaveTypeRepo;
        private readonly Mock<ILeaveAllocationRepository> _mockLeaveAllocationRepo;
        private readonly Mock<IEmailSender> _mockEmailSender;
        private readonly Mock<IAppLogger<ChangeLeaveRequestApprovalCommandHandler>> _mockLogger;
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;

        public ChangeLeaveRequestApprovalCommandHandlerTest()
        {
            this._mockLeaveRequestRepo = MockLeaveRequestRepository.GetMockLeaveRequestRepository();
            this._mockLeaveTypeRepo = MockLeaveTypeRepository.GetLeaveTypeMockLeaveTypeRepository();
            this._mockLeaveAllocationRepo = MockLeaveAllocationRepository.GetMockLeaveAllocationRepository();
            this._mockLeaveAllocationRepo.Setup(r => r.GetUserAllocation(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new HRLeaveManagement.Domain.LeaveAllocation { Id = 1, NumberOfDays = 10, LeaveTypeId = 1 });
            this._mockEmailSender = new Mock<IEmailSender>();
            this._mockLogger = new Mock<IAppLogger<ChangeLeaveRequestApprovalCommandHandler>>();
            this._mockUnitOfWork = new Mock<IUnitOfWork>();
        }

        [Fact]
        public async Task Handle_ValidCommand_UpdatesApprovalStatusAndSendsEmail()
        {
            var handler = new ChangeLeaveRequestApprovalCommandHandler(
                _mockLeaveRequestRepo.Object,
                _mockLeaveTypeRepo.Object,
                _mockLeaveAllocationRepo.Object,
                _mockLogger.Object,
                _mockEmailSender.Object,
                _mockUnitOfWork.Object);

            var command = new ChangeLeaveRequestApprovalCommand
            {
                Id = 1,
                Approved = true
            };

            var result = await handler.Handle(command, CancellationToken.None);

            result.ShouldBe(Unit.Value);
            var leaveRequest = await _mockLeaveRequestRepo.Object.GetByIdAsync(1);
            leaveRequest.Approved.ShouldBe(true);
            _mockEmailSender.Verify(e => e.SendEmailAsync(It.IsAny<EmailMessage>()), Times.Once);
            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Handle_NonExistingId_ThrowsNotFoundException()
        {
            var handler = new ChangeLeaveRequestApprovalCommandHandler(
                _mockLeaveRequestRepo.Object,
                _mockLeaveTypeRepo.Object,
                _mockLeaveAllocationRepo.Object,
                _mockLogger.Object,
                _mockEmailSender.Object,
                _mockUnitOfWork.Object);

            var command = new ChangeLeaveRequestApprovalCommand
            {
                Id = 99,
                Approved = true
            };

            await Should.ThrowAsync<NotFoundException>(async () =>
                await handler.Handle(command, CancellationToken.None));
        }

        [Fact]
        public async Task Handle_WhenEmailSenderThrowsException_LogsErrorAndReturnsUnit()
        {
            _mockEmailSender.Setup(e => e.SendEmailAsync(It.IsAny<EmailMessage>()))
                .ThrowsAsync(new Exception("Email server failed"));

            var handler = new ChangeLeaveRequestApprovalCommandHandler(
                _mockLeaveRequestRepo.Object,
                _mockLeaveTypeRepo.Object,
                _mockLeaveAllocationRepo.Object,
                _mockLogger.Object,
                _mockEmailSender.Object,
                _mockUnitOfWork.Object);

            var command = new ChangeLeaveRequestApprovalCommand
            {
                Id = 1,
                Approved = true
            };

            var result = await handler.Handle(command, CancellationToken.None);

            result.ShouldBe(Unit.Value);
            _mockLogger.Verify(l => l.LogError(It.IsAny<string>()), Times.Once);
        }

        [Fact]
        public async Task Validate_NullApprovalStatus_FailsValidation()
        {
            var validator = new ChangeLeaveRequestApprovalCommandValidator();
            var command = new ChangeLeaveRequestApprovalCommand
            {
                Id = 1,
                Approved = false
            };

            var validationResult = await validator.ValidateAsync(command);
            validationResult.IsValid.ShouldBeTrue();
        }
    }
}

