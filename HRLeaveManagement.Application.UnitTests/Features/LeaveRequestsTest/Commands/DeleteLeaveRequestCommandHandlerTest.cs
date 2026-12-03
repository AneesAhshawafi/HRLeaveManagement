using HRLeaveManagement.Application.Features.LeaveRequest.Commands.DeleteLeaveRequest;
using HRLeaveManagement.Application.Contracts.Identity;
using HRLeaveManagement.Application.Contracts.Logging;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Application.Exceptions;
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
    public class DeleteLeaveRequestCommandHandlerTest
    {
        private readonly Mock<ILeaveRequestRepository> _mockLeaveRequestRepo;
        private readonly Mock<IAppLogger<DeleteLeaveRequestCommandHandler>> _mockLogger;
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IUserService> _mockUserService;

        public DeleteLeaveRequestCommandHandlerTest()
        {
            this._mockLeaveRequestRepo = MockLeaveRequestRepository.GetMockLeaveRequestRepository();
            this._mockLogger = new Mock<IAppLogger<DeleteLeaveRequestCommandHandler>>();
            this._mockUnitOfWork = new Mock<IUnitOfWork>();
            this._mockUserService = new Mock<IUserService>();
            this._mockUserService.Setup(x => x.UserId).Returns("emp-1");
        }

        [Fact]
        public async Task Handle_ExistingId_DeletesRequestAndReturnsUnit()
        {
            var handler = new DeleteLeaveRequestCommandHandler(_mockLeaveRequestRepo.Object, _mockLogger.Object, _mockUnitOfWork.Object, _mockUserService.Object);
            var command = new DeleteLeaveRequestCommand { Id = 1 };

            await handler.Handle(command, CancellationToken.None);

            var leaveRequests = await _mockLeaveRequestRepo.Object.GetAllAsync();
            leaveRequests.Count.ShouldBe(1);
            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Handle_NonExistingId_ThrowsNotFoundException()
        {
            var handler = new DeleteLeaveRequestCommandHandler(_mockLeaveRequestRepo.Object, _mockLogger.Object, _mockUnitOfWork.Object, _mockUserService.Object);
            var command = new DeleteLeaveRequestCommand { Id = 99 };

            await Should.ThrowAsync<NotFoundException>(async () =>
                await handler.Handle(command, CancellationToken.None));

            var leaveRequests = await _mockLeaveRequestRepo.Object.GetAllAsync();
            leaveRequests.Count.ShouldBe(2);
        }
    }
}

