using HRLeaveManagement.Application.Behaviors;
using HRLeaveManagement.Application.Contracts.Logging;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Application.Exceptions;
using HRLeaveManagement.Application.Features.LeaveType.Commands.UpdateLeaveType;
using HRLeaveManagement.Application.UnitTests.Mocks;
using MediatR;
using Moq;
using Shouldly;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HRLeaveManagement.Application.UnitTests.Features.LeaveTypesTest.Commands
{
    public class UpdateLeaveTypeCommandHandlerTest
    {
        private readonly Mock<ILeaveTypeRepository> _mockLeaveTypeRepo;
        private readonly Mock<IAppLogger<UpdateLeaveTypeCommandHandler>> _mockLogger;
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;

        public UpdateLeaveTypeCommandHandlerTest()
        {
            this._mockLeaveTypeRepo = MockLeaveTypeRepository.GetLeaveTypeMockLeaveTypeRepository();
            this._mockLogger = new Mock<IAppLogger<UpdateLeaveTypeCommandHandler>>();
            this._mockUnitOfWork = new Mock<IUnitOfWork>();
        }

        [Fact]
        public async Task Handle_ValidCommand_UpdatesLeaveTypeAndReturnsUnit()
        {
            var handler = new UpdateLeaveTypeCommandHandler(_mockLeaveTypeRepo.Object, _mockLogger.Object, _mockUnitOfWork.Object);
            var command = new UpdateLeaveTypeCommand
            {
                Id = 1,
                Name = "Updated Vacation",
                DefaultDays = 20
            };

            var result = await handler.Handle(command, CancellationToken.None);

            result.ShouldBe(Unit.Value);
            var updated = await _mockLeaveTypeRepo.Object.GetByIdAsync(1);
            updated.Name.ShouldBe("Updated Vacation");
            updated.DefaultDays.ShouldBe(20);
            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Handle_LeaveTypeNotFound_ThrowsNotFoundException()
        {
            var handler = new UpdateLeaveTypeCommandHandler(_mockLeaveTypeRepo.Object, _mockLogger.Object, _mockUnitOfWork.Object);
            var command = new UpdateLeaveTypeCommand
            {
                Id = 99,
                Name = "Non Existing",
                DefaultDays = 10
            };

            await Should.ThrowAsync<NotFoundException>(async () =>
                await handler.Handle(command, CancellationToken.None));
        }

        [Fact]
        public async Task Handle_InvalidIdOrNonExistingLeaveType_ThrowsBadRequestException()
        {
            _mockLeaveTypeRepo.Setup(r => r.IsLeaveTypeExist(1, It.IsAny<CancellationToken>())).ReturnsAsync(false);
            var handler = new UpdateLeaveTypeCommandHandler(_mockLeaveTypeRepo.Object, _mockLogger.Object, _mockUnitOfWork.Object);
            var command = new UpdateLeaveTypeCommand
            {
                Id = 1,
                Name = "Updated Vacation",
                DefaultDays = 20
            };

            var behavior = new ValidationBehavior<UpdateLeaveTypeCommand, Unit>(
                [new UpdateLeaveTypeCommandValidator(_mockLeaveTypeRepo.Object)]);

            await Should.ThrowAsync<BadRequestException>(async () =>
                await behavior.Handle(command, () => handler.Handle(command, CancellationToken.None), CancellationToken.None));
        }

        [Fact]
        public async Task Handle_InvalidName_ThrowsBadRequestException()
        {
            var handler = new UpdateLeaveTypeCommandHandler(_mockLeaveTypeRepo.Object, _mockLogger.Object, _mockUnitOfWork.Object);
            var command = new UpdateLeaveTypeCommand
            {
                Id = 1,
                Name = "",
                DefaultDays = 20
            };

            var behavior = new ValidationBehavior<UpdateLeaveTypeCommand, Unit>(
                [new UpdateLeaveTypeCommandValidator(_mockLeaveTypeRepo.Object)]);

            await Should.ThrowAsync<BadRequestException>(async () =>
                await behavior.Handle(command, () => handler.Handle(command, CancellationToken.None), CancellationToken.None));
        }

        [Fact]
        public async Task Handle_DefaultDaysOutOfRange_ThrowsBadRequestException()
        {
            var handler = new UpdateLeaveTypeCommandHandler(_mockLeaveTypeRepo.Object, _mockLogger.Object, _mockUnitOfWork.Object);
            var command = new UpdateLeaveTypeCommand
            {
                Id = 1,
                Name = "Updated Vacation",
                DefaultDays = 100
            };

            var behavior = new ValidationBehavior<UpdateLeaveTypeCommand, Unit>(
                [new UpdateLeaveTypeCommandValidator(_mockLeaveTypeRepo.Object)]);

            await Should.ThrowAsync<BadRequestException>(async () =>
                await behavior.Handle(command, () => handler.Handle(command, CancellationToken.None), CancellationToken.None));
        }

        [Fact]
        public async Task Handle_DuplicateLeaveTypeName_ThrowsBadRequestException()
        {
            var handler = new UpdateLeaveTypeCommandHandler(_mockLeaveTypeRepo.Object, _mockLogger.Object, _mockUnitOfWork.Object);
            var command = new UpdateLeaveTypeCommand
            {
                Id = 1,
                Name = "Test Sick",
                DefaultDays = 20
            };

            var behavior = new ValidationBehavior<UpdateLeaveTypeCommand, Unit>(
                [new UpdateLeaveTypeCommandValidator(_mockLeaveTypeRepo.Object)]);

            await Should.ThrowAsync<BadRequestException>(async () =>
                await behavior.Handle(command, () => handler.Handle(command, CancellationToken.None), CancellationToken.None));
        }
    }
}

