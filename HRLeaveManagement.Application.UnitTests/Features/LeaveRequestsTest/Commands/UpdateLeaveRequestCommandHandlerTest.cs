using HRLeaveManagement.Application.Behaviors;
using HRLeaveManagement.Application.Features.LeaveRequest.Commands.UpdateLeaveRequest;
using HRLeaveManagement.Application.Contracts.Email;
using HRLeaveManagement.Application.Contracts.Identity;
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
    public class UpdateLeaveRequestCommandHandlerTest
    {
        private readonly Mock<ILeaveRequestRepository> _mockLeaveRequestRepo;
        private readonly Mock<ILeaveTypeRepository> _mockLeaveTypeRepo;
        private readonly Mock<IEmailSender> _mockEmailSender;
        private readonly Mock<IAppLogger<UpdateLeaveRequestCommandHandler>> _mockLogger;
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IUserService> _mockUserService;

        public UpdateLeaveRequestCommandHandlerTest()
        {
            this._mockLeaveRequestRepo = MockLeaveRequestRepository.GetMockLeaveRequestRepository();
            this._mockLeaveTypeRepo = MockLeaveTypeRepository.GetLeaveTypeMockLeaveTypeRepository();
            this._mockEmailSender = new Mock<IEmailSender>();
            this._mockLogger = new Mock<IAppLogger<UpdateLeaveRequestCommandHandler>>();
            this._mockUnitOfWork = new Mock<IUnitOfWork>();
            this._mockUserService = new Mock<IUserService>();
            this._mockUserService.Setup(x => x.UserId).Returns("emp-1");
        }

        [Fact]
        public async Task Handle_ValidCommand_UpdatesRequestAndSendsEmail()
        {
            var handler = new UpdateLeaveRequestCommandHandler(
                _mockLeaveRequestRepo.Object,
                _mockLeaveTypeRepo.Object,
                _mockEmailSender.Object,
                _mockLogger.Object,
                _mockUnitOfWork.Object,
                _mockUserService.Object);

            var command = new UpdateLeaveRequestCommand
            {
                Id = 1,
                LeaveTypeId = 1,
                StartDate = DateTime.Now.AddDays(2),
                EndDate = DateTime.Now.AddDays(6),
                RequestComments = "Updated comments",
                Cancelled = false
            };

            var result = await handler.Handle(command, CancellationToken.None);

            result.ShouldBe(Unit.Value);
            var updated = await _mockLeaveRequestRepo.Object.GetByIdAsync(1);
            updated.RequestComments.ShouldBe("Updated comments");
            _mockEmailSender.Verify(e => e.SendEmailAsync(It.IsAny<EmailMessage>()), Times.Once);
            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Handle_LeaveRequestNotFound_ThrowsNotFoundException()
        {
            var handler = new UpdateLeaveRequestCommandHandler(
                _mockLeaveRequestRepo.Object,
                _mockLeaveTypeRepo.Object,
                _mockEmailSender.Object,
                _mockLogger.Object,
                _mockUnitOfWork.Object,
                _mockUserService.Object);

            var command = new UpdateLeaveRequestCommand
            {
                Id = 99,
                LeaveTypeId = 1,
                StartDate = DateTime.Now.AddDays(2),
                EndDate = DateTime.Now.AddDays(6),
                RequestComments = "Updated comments"
            };

            await Should.ThrowAsync<NotFoundException>(async () =>
                await handler.Handle(command, CancellationToken.None));
        }

        [Fact]
        public async Task Handle_StartDateAfterOrEqualEndDate_ThrowsBadRequestException()
        {
            var handler = new UpdateLeaveRequestCommandHandler(
                _mockLeaveRequestRepo.Object,
                _mockLeaveTypeRepo.Object,
                _mockEmailSender.Object,
                _mockLogger.Object,
                _mockUnitOfWork.Object,
                _mockUserService.Object);

            var command = new UpdateLeaveRequestCommand
            {
                Id = 1,
                LeaveTypeId = 1,
                StartDate = DateTime.Now.AddDays(6),
                EndDate = DateTime.Now.AddDays(2),
                RequestComments = "Invalid Dates"
            };

            var behavior = new ValidationBehavior<UpdateLeaveRequestCommand, Unit>(
                [new UpdateLeaveRequestCommandValidator(_mockLeaveTypeRepo.Object, _mockLeaveRequestRepo.Object)]);

            await Should.ThrowAsync<BadRequestException>(async () =>
                await behavior.Handle(command, () => handler.Handle(command, CancellationToken.None), CancellationToken.None));
        }

        [Fact]
        public async Task Handle_InvalidOrNonExistingLeaveTypeId_ThrowsBadRequestException()
        {
            var handler = new UpdateLeaveRequestCommandHandler(
                _mockLeaveRequestRepo.Object,
                _mockLeaveTypeRepo.Object,
                _mockEmailSender.Object,
                _mockLogger.Object,
                _mockUnitOfWork.Object,
                _mockUserService.Object);

            var command = new UpdateLeaveRequestCommand
            {
                Id = 1,
                LeaveTypeId = 99,
                StartDate = DateTime.Now.AddDays(2),
                EndDate = DateTime.Now.AddDays(6),
                RequestComments = "Invalid LeaveType"
            };

            var behavior = new ValidationBehavior<UpdateLeaveRequestCommand, Unit>(
                [new UpdateLeaveRequestCommandValidator(_mockLeaveTypeRepo.Object, _mockLeaveRequestRepo.Object)]);

            await Should.ThrowAsync<BadRequestException>(async () =>
                await behavior.Handle(command, () => handler.Handle(command, CancellationToken.None), CancellationToken.None));
        }

        [Fact]
        public async Task Handle_WhenEmailSenderThrowsException_LogsWarningAndReturnsUnit()
        {
            _mockEmailSender.Setup(e => e.SendEmailAsync(It.IsAny<EmailMessage>()))
                .ThrowsAsync(new Exception("Email server failed"));

            var handler = new UpdateLeaveRequestCommandHandler(
                _mockLeaveRequestRepo.Object,
                _mockLeaveTypeRepo.Object,
                _mockEmailSender.Object,
                _mockLogger.Object,
                _mockUnitOfWork.Object,
                _mockUserService.Object);

            var command = new UpdateLeaveRequestCommand
            {
                Id = 1,
                LeaveTypeId = 1,
                StartDate = DateTime.Now.AddDays(2),
                EndDate = DateTime.Now.AddDays(6),
                RequestComments = "Updated comments"
            };

            var result = await handler.Handle(command, CancellationToken.None);

            result.ShouldBe(Unit.Value);
            _mockLogger.Verify(l => l.LogWarning(It.IsAny<string>()), Times.Once);
        }
    }
}

