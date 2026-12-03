using HRLeaveManagement.Application.Contracts.Identity;
using HRLeaveManagement.Application.Contracts.Logging;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Application.Features.LeaveRequest.Queries.GetLeaveRequestDetails;
using HRLeaveManagement.Application.Models.Identity;
using HRLeaveManagement.Application.UnitTests.Mocks;
using Moq;
using Shouldly;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HRLeaveManagement.Application.UnitTests.Features.LeaveRequestsTest.Queries
{
    public class GetLeaveRequestDetailsQueryHandlerTest
    {
        private readonly Mock<ILeaveRequestRepository> _mockLeaveRequestRepo;
        private readonly Mock<IAppLogger<GetLeaveRequestDetailsQueryHandler>> _mockLogger;
        private readonly Mock<IUserService> _mockUserService;

        public GetLeaveRequestDetailsQueryHandlerTest()
        {
            this._mockLeaveRequestRepo = MockLeaveRequestRepository.GetMockLeaveRequestRepository();
            this._mockLogger = new Mock<IAppLogger<GetLeaveRequestDetailsQueryHandler>>();
            this._mockUserService = new Mock<IUserService>();
            this._mockUserService.Setup(x => x.UserId).Returns("emp-1");
            this._mockUserService.Setup(x => x.GetEmployee(It.IsAny<string>())).ReturnsAsync(new Employee { Id = "user-1" });
        }

        [Fact]
        public async Task Handle_ExistingId_ReturnsLeaveRequestDetailsDto()
        {
            var handler = new GetLeaveRequestDetailsQueryHandler(_mockLogger.Object, _mockLeaveRequestRepo.Object, _mockUserService.Object);
            var result = await handler.Handle(new GetLeaveRequestDetailsQuery { Id = 1 }, CancellationToken.None);
            result.ShouldBeOfType<LeaveRequestDetailsDto>();
            result.LeaveTypeId.ShouldBe(1);
            result.RequestComments.ShouldBe("Vacation request");
        }

        [Fact]
        public async Task Handle_NonExistingId_ReturnsNull()
        {
            var handler = new GetLeaveRequestDetailsQueryHandler(_mockLogger.Object, _mockLeaveRequestRepo.Object, _mockUserService.Object);
            var result = await handler.Handle(new GetLeaveRequestDetailsQuery { Id = 99 }, CancellationToken.None);
            result.ShouldBeNull();
        }
    }
}

