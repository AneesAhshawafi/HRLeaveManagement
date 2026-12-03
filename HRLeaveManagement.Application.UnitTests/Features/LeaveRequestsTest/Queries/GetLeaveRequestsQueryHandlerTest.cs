using HRLeaveManagement.Domain;
using HRLeaveManagement.Application.Contracts.Identity;
using HRLeaveManagement.Application.Contracts.Logging;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Application.Features.LeaveRequest.Queries.GetAllLeaveRequests;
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
    public class GetLeaveRequestsQueryHandlerTest
    {
        private readonly Mock<ILeaveRequestRepository> _mockLeaveRequestRepo;
        private readonly Mock<IAppLogger<GetLeaveRequestsQueryHandler>> _mockLogger;
        private readonly Mock<IUserService> _mockUserService;

        public GetLeaveRequestsQueryHandlerTest()
        {
            this._mockLeaveRequestRepo = MockLeaveRequestRepository.GetMockLeaveRequestRepository();
            this._mockLogger = new Mock<IAppLogger<GetLeaveRequestsQueryHandler>>();
            this._mockUserService = new Mock<IUserService>();
            this._mockUserService.Setup(x => x.UserId).Returns("user-1");
        }

        [Fact]
        public async Task Handle_ValidRequest_ReturnsLeaveRequestDtoList()
        {
            var handler = new GetLeaveRequestsQueryHandler(_mockLogger.Object, _mockLeaveRequestRepo.Object, _mockUserService.Object);
            var result = await handler.Handle(new GetLeaveRequestsQuery(), CancellationToken.None);
            result.ShouldBeOfType<List<LeaveRequestDto>>();
            result.Count.ShouldBe(2);
        }

        [Fact]
        public async Task Handle_WhenNoRequestsExist_ReturnsEmptyList()
        {
            _mockLeaveRequestRepo.Setup(r => r.GetLeaveRequestsWithDetails(It.IsAny<CancellationToken>())).ReturnsAsync(new List<LeaveRequest>());
            var handler = new GetLeaveRequestsQueryHandler(_mockLogger.Object, _mockLeaveRequestRepo.Object, _mockUserService.Object);
            var result = await handler.Handle(new GetLeaveRequestsQuery(), CancellationToken.None);
            result.ShouldBeOfType<List<LeaveRequestDto>>();
            result.ShouldBeEmpty();
        }
    }
}

