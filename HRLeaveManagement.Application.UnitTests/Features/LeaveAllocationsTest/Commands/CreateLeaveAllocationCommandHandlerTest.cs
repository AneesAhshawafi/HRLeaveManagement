using HRLeaveManagement.Application.Behaviors;
using HRLeaveManagement.Application.Contracts.Identity;
using HRLeaveManagement.Application.Contracts.Logging;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Application.Exceptions;
using HRLeaveManagement.Application.Features.LeaveAllocation.Commands.CreateLeaveAllocation;
using HRLeaveManagement.Application.Models.Identity;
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
    public class CreateLeaveAllocationCommandHandlerTest
    {
        private readonly Mock<ILeaveAllocationRepository> _mockLeaveAllocationRepo;
        private readonly Mock<ILeaveTypeRepository> _mockLeaveTypeRepo;
        private readonly Mock<IAppLogger<CreateLeaveAllocationCommandHandler>> _mockLogger;
        private readonly Mock<IUserService> _mockUserService;
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;

        public CreateLeaveAllocationCommandHandlerTest()
        {
            this._mockLeaveAllocationRepo = MockLeaveAllocationRepository.GetMockLeaveAllocationRepository();
            this._mockLeaveTypeRepo = MockLeaveTypeRepository.GetLeaveTypeMockLeaveTypeRepository();
            this._mockLogger = new Mock<IAppLogger<CreateLeaveAllocationCommandHandler>>();
            this._mockUserService = new Mock<IUserService>();
            this._mockUserService.Setup(x => x.UserId).Returns("user-1");
            this._mockUserService.Setup(x => x.GetEmployees()).ReturnsAsync(new List<Employee>
            {
                new Employee { Id = "user-1" }
            });
            this._mockUnitOfWork = new Mock<IUnitOfWork>();
        }

        [Fact]
        public async Task Handle_ValidCommand_CreatesAllocationAndReturnsId()
        {
            var handler = new CreateLeaveAllocationCommandHandler(
                _mockLeaveAllocationRepo.Object,
                _mockLeaveTypeRepo.Object,
                _mockLogger.Object,
                _mockUserService.Object,
                _mockUnitOfWork.Object);

            var command = new CreateLeaveAllocationCommand { LeaveTypeId = 1 };

            var result = await handler.Handle(command, CancellationToken.None);

            var allocations = await _mockLeaveAllocationRepo.Object.GetAllAsync();
            allocations.Count.ShouldBe(3);
            result.ShouldBe(Unit.Value);
            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Handle_InvalidLeaveTypeId_ThrowsBadRequestException()
        {
            var handler = new CreateLeaveAllocationCommandHandler(
                _mockLeaveAllocationRepo.Object,
                _mockLeaveTypeRepo.Object,
                _mockLogger.Object,
                _mockUserService.Object,
                _mockUnitOfWork.Object);

            var command = new CreateLeaveAllocationCommand { LeaveTypeId = 0 };

            var behavior = new ValidationBehavior<CreateLeaveAllocationCommand, Unit>(
                [new CreateLeaveAllocationCommandValidator(_mockLeaveTypeRepo.Object)]);

            await Should.ThrowAsync<BadRequestException>(async () =>
                await behavior.Handle(command, () => handler.Handle(command, CancellationToken.None), CancellationToken.None));

            var allocations = await _mockLeaveAllocationRepo.Object.GetAllAsync();
            allocations.Count.ShouldBe(2);
        }

        [Fact]
        public async Task Handle_LeaveTypeDoesNotExist_ThrowsBadRequestException()
        {
            var handler = new CreateLeaveAllocationCommandHandler(
                _mockLeaveAllocationRepo.Object,
                _mockLeaveTypeRepo.Object,
                _mockLogger.Object,
                _mockUserService.Object,
                _mockUnitOfWork.Object);

            var command = new CreateLeaveAllocationCommand { LeaveTypeId = 99 };

            var behavior = new ValidationBehavior<CreateLeaveAllocationCommand, Unit>(
                [new CreateLeaveAllocationCommandValidator(_mockLeaveTypeRepo.Object)]);

            await Should.ThrowAsync<BadRequestException>(async () =>
                await behavior.Handle(command, () => handler.Handle(command, CancellationToken.None), CancellationToken.None));

            var allocations = await _mockLeaveAllocationRepo.Object.GetAllAsync();
            allocations.Count.ShouldBe(2);
        }
    }
}

