using HRLeaveManagement.Application.Behaviors;
using HRLeaveManagement.Application.Contracts.Logging;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Application.Exceptions;
using HRLeaveManagement.Application.Features.LeaveAllocation.Commands.UpdateLeaveAllocation;
using HRLeaveManagement.Application.UnitTests.Mocks;
using MediatR;
using Moq;
using Shouldly;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HRLeaveManagement.Application.UnitTests.Features.LeaveAllocationsTest.Commands
{
    public class UpdateLeaveAllocationCommandHandlerTest
    {
        private readonly Mock<ILeaveAllocationRepository> _mockLeaveAllocationRepo;
        private readonly Mock<ILeaveTypeRepository> _mockLeaveTypeRepo;
        private readonly Mock<IAppLogger<UpdateLeaveAllocationCommandHandler>> _mockLogger;
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;

        public UpdateLeaveAllocationCommandHandlerTest()
        {
            this._mockLeaveAllocationRepo = MockLeaveAllocationRepository.GetMockLeaveAllocationRepository();
            this._mockLeaveTypeRepo = MockLeaveTypeRepository.GetLeaveTypeMockLeaveTypeRepository();
            this._mockLogger = new Mock<IAppLogger<UpdateLeaveAllocationCommandHandler>>();
            this._mockUnitOfWork = new Mock<IUnitOfWork>();
        }

        [Fact]
        public async Task Handle_ValidCommand_UpdatesAllocationAndReturnsUnit()
        {
            var handler = new UpdateLeaveAllocationCommandHandler(
                _mockLeaveAllocationRepo.Object,
                _mockLeaveTypeRepo.Object,
                _mockLogger.Object,
                _mockUnitOfWork.Object);

            var command = new UpdateLeaveAllocationCommand
            {
                Id = 1,
                LeaveTypeId = 1,
                NumberOfDays = 20,
                Period = DateTime.Now.Year
            };

            var result = await handler.Handle(command, CancellationToken.None);

            result.ShouldBe(Unit.Value);
            var updated = await _mockLeaveAllocationRepo.Object.GetByIdAsync(1);
            updated.NumberOfDays.ShouldBe(20);
            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Handle_AllocationNotFound_ThrowsNotFoundException()
        {
            var handler = new UpdateLeaveAllocationCommandHandler(
                _mockLeaveAllocationRepo.Object,
                _mockLeaveTypeRepo.Object,
                _mockLogger.Object,
                _mockUnitOfWork.Object);

            var command = new UpdateLeaveAllocationCommand
            {
                Id = 99,
                LeaveTypeId = 1,
                NumberOfDays = 20,
                Period = DateTime.Now.Year
            };

            await Should.ThrowAsync<NotFoundException>(async () =>
                await handler.Handle(command, CancellationToken.None));
        }

        [Fact]
        public async Task Handle_InvalidOrNonExistingLeaveTypeId_ThrowsBadRequestException()
        {
            var handler = new UpdateLeaveAllocationCommandHandler(
                _mockLeaveAllocationRepo.Object,
                _mockLeaveTypeRepo.Object,
                _mockLogger.Object,
                _mockUnitOfWork.Object);

            var command = new UpdateLeaveAllocationCommand
            {
                Id = 1,
                LeaveTypeId = 99,
                NumberOfDays = 20,
                Period = DateTime.Now.Year
            };

            var behavior = new ValidationBehavior<UpdateLeaveAllocationCommand, Unit>(
                [new UpdateLeaveAllocationCommandValidator(_mockLeaveTypeRepo.Object, _mockLeaveAllocationRepo.Object)]);

            await Should.ThrowAsync<BadRequestException>(async () =>
                await behavior.Handle(command, () => handler.Handle(command, CancellationToken.None), CancellationToken.None));
        }

        [Fact]
        public async Task Handle_NumberOfDaysZeroOrNegative_ThrowsBadRequestException()
        {
            var handler = new UpdateLeaveAllocationCommandHandler(
                _mockLeaveAllocationRepo.Object,
                _mockLeaveTypeRepo.Object,
                _mockLogger.Object,
                _mockUnitOfWork.Object);

            var command = new UpdateLeaveAllocationCommand
            {
                Id = 1,
                LeaveTypeId = 1,
                NumberOfDays = 0,
                Period = DateTime.Now.Year
            };

            var behavior = new ValidationBehavior<UpdateLeaveAllocationCommand, Unit>(
                [new UpdateLeaveAllocationCommandValidator(_mockLeaveTypeRepo.Object, _mockLeaveAllocationRepo.Object)]);

            await Should.ThrowAsync<BadRequestException>(async () =>
                await behavior.Handle(command, () => handler.Handle(command, CancellationToken.None), CancellationToken.None));
        }

        [Fact]
        public async Task Handle_PeriodBeforeCurrentYear_ThrowsBadRequestException()
        {
            var handler = new UpdateLeaveAllocationCommandHandler(
                _mockLeaveAllocationRepo.Object,
                _mockLeaveTypeRepo.Object,
                _mockLogger.Object,
                _mockUnitOfWork.Object);

            var command = new UpdateLeaveAllocationCommand
            {
                Id = 1,
                LeaveTypeId = 1,
                NumberOfDays = 10,
                Period = DateTime.Now.Year - 1
            };

            var behavior = new ValidationBehavior<UpdateLeaveAllocationCommand, Unit>(
                [new UpdateLeaveAllocationCommandValidator(_mockLeaveTypeRepo.Object, _mockLeaveAllocationRepo.Object)]);

            await Should.ThrowAsync<BadRequestException>(async () =>
                await behavior.Handle(command, () => handler.Handle(command, CancellationToken.None), CancellationToken.None));
        }

        [Fact]
        public async Task Handle_AllocationIdDoesNotExistInValidator_ThrowsBadRequestException()
        {
            _mockLeaveAllocationRepo.Setup(r => r.IsLeaveAllocationExist(1, It.IsAny<CancellationToken>())).ReturnsAsync(false);

            var handler = new UpdateLeaveAllocationCommandHandler(
                _mockLeaveAllocationRepo.Object,
                _mockLeaveTypeRepo.Object,
                _mockLogger.Object,
                _mockUnitOfWork.Object);

            var command = new UpdateLeaveAllocationCommand
            {
                Id = 1,
                LeaveTypeId = 1,
                NumberOfDays = 10,
                Period = DateTime.Now.Year
            };

            var behavior = new ValidationBehavior<UpdateLeaveAllocationCommand, Unit>(
                [new UpdateLeaveAllocationCommandValidator(_mockLeaveTypeRepo.Object, _mockLeaveAllocationRepo.Object)]);

            await Should.ThrowAsync<BadRequestException>(async () =>
                await behavior.Handle(command, () => handler.Handle(command, CancellationToken.None), CancellationToken.None));
        }
    }
}

