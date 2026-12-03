using HRLeaveManagement.Application.Behaviors;
using HRLeaveManagement.Application.Contracts.Logging;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Application.Exceptions;
using HRLeaveManagement.Application.Features.LeaveType.Commands.CreateLeaveType;
using HRLeaveManagement.Application.UnitTests.Mocks;
using Moq;
using Shouldly;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HRLeaveManagement.Application.UnitTests.Features.LeaveTypesTest.Commands
{
    public class CreateLeaveTypeCommandHandlerTest
    {
        private readonly Mock<ILeaveTypeRepository> _mockLeaveTypeRepo;
        private readonly Mock<IAppLogger<CreateLeaveTypeCommandHandler>> _mockLogger;
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;

        public CreateLeaveTypeCommandHandlerTest()
        {
            this._mockLeaveTypeRepo = MockLeaveTypeRepository.GetLeaveTypeMockLeaveTypeRepository();
            this._mockLogger = new Mock<IAppLogger<CreateLeaveTypeCommandHandler>>();
            this._mockUnitOfWork = new Mock<IUnitOfWork>();
        }

        [Fact]
        public async Task Handle_ValidCommand_CreatesLeaveTypeAndReturnsId()
        {
            var handler = new CreateLeaveTypeCommandHandler(_mockLeaveTypeRepo.Object, _mockLogger.Object, _mockUnitOfWork.Object);
            var command = new CreateLeaveTypeCommand
            {
                Name = "Test Paternity",
                DefaultDays = 10
            };

            var result = await handler.Handle(command, CancellationToken.None);

            var leaveTypes = await _mockLeaveTypeRepo.Object.GetAllAsync();
            leaveTypes.Count.ShouldBe(4);
            result.ShouldBeGreaterThan(0);
            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Handle_EmptyOrNullName_ThrowsBadRequestException()
        {
            var handler = new CreateLeaveTypeCommandHandler(_mockLeaveTypeRepo.Object, _mockLogger.Object, _mockUnitOfWork.Object);
            var command = new CreateLeaveTypeCommand
            {
                Name = "",
                DefaultDays = 10
            };

            var behavior = new ValidationBehavior<CreateLeaveTypeCommand, int>(
                [new CreateLeaveTypeCommandValidator(_mockLeaveTypeRepo.Object)]);

            await Should.ThrowAsync<BadRequestException>(async () =>
                await behavior.Handle(command, () => handler.Handle(command, CancellationToken.None), CancellationToken.None));

            var leaveTypes = await _mockLeaveTypeRepo.Object.GetAllAsync();
            leaveTypes.Count.ShouldBe(3);
        }

        [Fact]
        public async Task Handle_NameExceedsMaxLength_ThrowsBadRequestException()
        {
            var handler = new CreateLeaveTypeCommandHandler(_mockLeaveTypeRepo.Object, _mockLogger.Object, _mockUnitOfWork.Object);
            var command = new CreateLeaveTypeCommand
            {
                Name = new string('A', 71),
                DefaultDays = 10
            };

            var behavior = new ValidationBehavior<CreateLeaveTypeCommand, int>(
                [new CreateLeaveTypeCommandValidator(_mockLeaveTypeRepo.Object)]);

            await Should.ThrowAsync<BadRequestException>(async () =>
                await behavior.Handle(command, () => handler.Handle(command, CancellationToken.None), CancellationToken.None));

            var leaveTypes = await _mockLeaveTypeRepo.Object.GetAllAsync();
            leaveTypes.Count.ShouldBe(3);
        }

        [Fact]
        public async Task Handle_DefaultDaysOutOfRange_ThrowsBadRequestException()
        {
            var handler = new CreateLeaveTypeCommandHandler(_mockLeaveTypeRepo.Object, _mockLogger.Object, _mockUnitOfWork.Object);
            var command = new CreateLeaveTypeCommand
            {
                Name = "Test Bereavement",
                DefaultDays = 1
            };

            var behavior = new ValidationBehavior<CreateLeaveTypeCommand, int>(
                [new CreateLeaveTypeCommandValidator(_mockLeaveTypeRepo.Object)]);

            await Should.ThrowAsync<BadRequestException>(async () =>
                await behavior.Handle(command, () => handler.Handle(command, CancellationToken.None), CancellationToken.None));

            var leaveTypes = await _mockLeaveTypeRepo.Object.GetAllAsync();
            leaveTypes.Count.ShouldBe(3);
        }

        [Fact]
        public async Task Handle_DuplicateLeaveTypeName_ThrowsBadRequestException()
        {
            var handler = new CreateLeaveTypeCommandHandler(_mockLeaveTypeRepo.Object, _mockLogger.Object, _mockUnitOfWork.Object);
            var command = new CreateLeaveTypeCommand
            {
                Name = "Test Vacation",
                DefaultDays = 10
            };

            var behavior = new ValidationBehavior<CreateLeaveTypeCommand, int>(
                [new CreateLeaveTypeCommandValidator(_mockLeaveTypeRepo.Object)]);

            await Should.ThrowAsync<BadRequestException>(async () =>
                await behavior.Handle(command, () => handler.Handle(command, CancellationToken.None), CancellationToken.None));

            var leaveTypes = await _mockLeaveTypeRepo.Object.GetAllAsync();
            leaveTypes.Count.ShouldBe(3);
        }
    }
}

