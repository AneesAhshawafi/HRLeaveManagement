using HRLeaveManagement.Application.Behaviors;
using HRLeaveManagement.Application.DTOs.LeaveRequest.Validators;
using HRLeaveManagement.Application.Features.LeaveRequests.Handlers.Commands;
using HRLeaveManagement.Application.Features.LeaveRequests.Requests.Commands;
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
    public class CreateLeaveRequestCommandHandlerTest
    {
        private readonly Mock<ILeaveRequestRepository> _mockLeaveRequestRepo;
        private readonly Mock<ILeaveTypeRepository> _mockLeaveTypeRepo;
        private readonly Mock<ILeaveAllocationRepository> _mockLeaveAllocationRepo;
        private readonly Mock<IEmailSender> _mockEmailSender;
        private readonly Mock<IAppLogger<CreateLeaveRequestCommandHandler>> _mockLogger;
        private readonly Mock<IUserService> _mockUserService;
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;

        public CreateLeaveRequestCommandHandlerTest()
        {
            this._mockLeaveRequestRepo = MockLeaveRequestRepository.GetMockLeaveRequestRepository();
            this._mockLeaveTypeRepo = MockLeaveTypeRepository.GetLeaveTypeMockLeaveTypeRepository();
            this._mockLeaveAllocationRepo = MockLeaveAllocationRepository.GetMockLeaveAllocationRepository();
            this._mockLeaveAllocationRepo.Setup(r => r.GetUserAllocation("user-1", 1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new HRLeaveManagement.Domain.LeaveAllocation { Id = 1, NumberOfDays = 10, LeaveTypeId = 1, EmployeeId = "user-1" });
            this._mockEmailSender = new Mock<IEmailSender>();
            this._mockLogger = new Mock<IAppLogger<CreateLeaveRequestCommandHandler>>();
            this._mockUserService = new Mock<IUserService>();
            this._mockUserService.Setup(x => x.UserId).Returns("user-1");
            this._mockUnitOfWork = new Mock<IUnitOfWork>();
        }

        [Fact]
        public async Task Handle_ValidCommand_CreatesRequestAndSendsEmail()
        {
            var handler = new CreateLeaveRequestCommandHandler(
                _mockEmailSender.Object,
                _mockLogger.Object,
                _mockLeaveTypeRepo.Object,
                _mockLeaveRequestRepo.Object,
                _mockLeaveAllocationRepo.Object,
                _mockUserService.Object,
                _mockUnitOfWork.Object);

            var command = new CreateLeaveRequestCommand
            {
                LeaveTypeId = 1,
                StartDate = DateTime.Now.AddDays(1),
                EndDate = DateTime.Now.AddDays(5),
                RequestComments = "New Leave Request"
            };

            var result = await handler.Handle(command, CancellationToken.None);

            result.ShouldBe(Unit.Value);
            var leaveRequests = await _mockLeaveRequestRepo.Object.GetAllAsync();
            leaveRequests.Count.ShouldBe(3);
            _mockEmailSender.Verify(e => e.SendEmailAsync(It.IsAny<EmailMessage>()), Times.Once);
            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Handle_StartDateAfterOrEqualEndDate_ThrowsBadRequestException()
        {
            var handler = new CreateLeaveRequestCommandHandler(
                _mockEmailSender.Object,
                _mockLogger.Object,
                _mockLeaveTypeRepo.Object,
                _mockLeaveRequestRepo.Object,
                _mockLeaveAllocationRepo.Object,
                _mockUserService.Object,
                _mockUnitOfWork.Object);

            var command = new CreateLeaveRequestCommand
            {
                LeaveTypeId = 1,
                StartDate = DateTime.Now.AddDays(5),
                EndDate = DateTime.Now.AddDays(1),
                RequestComments = "Invalid Dates"
            };

            var behavior = new ValidationBehavior<CreateLeaveRequestCommand, Unit>(
                [new CreateLeaveRequestCommandValidator(_mockLeaveTypeRepo.Object)]);

            await Should.ThrowAsync<BadRequestException>(async () =>
                await behavior.Handle(command, () => handler.Handle(command, CancellationToken.None), CancellationToken.None));

            var leaveRequests = await _mockLeaveRequestRepo.Object.GetAllAsync();
            leaveRequests.Count.ShouldBe(2);
        }

        [Fact]
        public async Task Handle_InvalidOrNonExistingLeaveTypeId_ThrowsBadRequestException()
        {
            var handler = new CreateLeaveRequestCommandHandler(
                _mockEmailSender.Object,
                _mockLogger.Object,
                _mockLeaveTypeRepo.Object,
                _mockLeaveRequestRepo.Object,
                _mockLeaveAllocationRepo.Object,
                _mockUserService.Object,
                _mockUnitOfWork.Object);

            var command = new CreateLeaveRequestCommand
            {
                LeaveTypeId = 99,
                StartDate = DateTime.Now.AddDays(1),
                EndDate = DateTime.Now.AddDays(5),
                RequestComments = "Invalid LeaveType"
            };

            var behavior = new ValidationBehavior<CreateLeaveRequestCommand, Unit>(
                [new CreateLeaveRequestCommandValidator(_mockLeaveTypeRepo.Object)]);

            await Should.ThrowAsync<BadRequestException>(async () =>
                await behavior.Handle(command, () => handler.Handle(command, CancellationToken.None), CancellationToken.None));

            var leaveRequests = await _mockLeaveRequestRepo.Object.GetAllAsync();
            leaveRequests.Count.ShouldBe(2);
        }

        [Fact]
        public async Task Handle_WhenEmailSenderThrowsException_StillReturnsUnit()
        {
            _mockEmailSender.Setup(e => e.SendEmailAsync(It.IsAny<EmailMessage>()))
                .ThrowsAsync(new Exception("Email server failed"));

            var handler = new CreateLeaveRequestCommandHandler(
                _mockEmailSender.Object,
                _mockLogger.Object,
                _mockLeaveTypeRepo.Object,
                _mockLeaveRequestRepo.Object,
                _mockLeaveAllocationRepo.Object,
                _mockUserService.Object,
                _mockUnitOfWork.Object);

            var command = new CreateLeaveRequestCommand
            {
                LeaveTypeId = 1,
                StartDate = DateTime.Now.AddDays(1),
                EndDate = DateTime.Now.AddDays(5),
                RequestComments = "New Leave Request"
            };

            var result = await handler.Handle(command, CancellationToken.None);

            result.ShouldBe(Unit.Value);
            var leaveRequests = await _mockLeaveRequestRepo.Object.GetAllAsync();
            leaveRequests.Count.ShouldBe(3);
        }
    }
}

