using HRLeaveManagement.Domain;
using HRLeaveManagement.Application.Contracts.Identity;
using HRLeaveManagement.Application.Contracts.Logging;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Application.Features.LeaveAllocation.Queries.GetAllLeaveAllocations;
using HRLeaveManagement.Application.UnitTests.Mocks;
using Moq;
using Shouldly;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HRLeaveManagement.Application.UnitTests.Features.LeaveAllocationsTest.Queries
{
    public class GetLeaveAllocationsQueryHandlerTest
    {
        private readonly Mock<ILeaveAllocationRepository> _mockLeaveAllocationRepo;
        private readonly Mock<IAppLogger<GetLeaveAllocationsQueryHandler>> _mockLogger;
        private readonly Mock<IUserService> _mockUserService;

        public GetLeaveAllocationsQueryHandlerTest()
        {
            this._mockLeaveAllocationRepo = MockLeaveAllocationRepository.GetMockLeaveAllocationRepository();
            this._mockLogger = new Mock<IAppLogger<GetLeaveAllocationsQueryHandler>>();
            this._mockUserService = new Mock<IUserService>();
            this._mockUserService.Setup(x => x.UserId).Returns("user-1");
        }

        [Fact]
        public async Task Handle_ValidRequest_ReturnsLeaveAllocationDtoList()
        {
            var handler = new GetLeaveAllocationsQueryHandler(_mockLeaveAllocationRepo.Object, _mockLogger.Object, _mockUserService.Object);
            var result = await handler.Handle(new GetLeaveAllocationsQuery(), CancellationToken.None);
            result.ShouldBeOfType<List<LeaveAllocationDto>>();
            result.Count.ShouldBe(2);
        }

        [Fact]
        public async Task Handle_WhenNoAllocationsExist_ReturnsEmptyList()
        {
            _mockLeaveAllocationRepo.Setup(r => r.GetLeaveAllocationsWithDetails(It.IsAny<CancellationToken>())).ReturnsAsync(new List<LeaveAllocation>());
            var handler = new GetLeaveAllocationsQueryHandler(_mockLeaveAllocationRepo.Object, _mockLogger.Object, _mockUserService.Object);
            var result = await handler.Handle(new GetLeaveAllocationsQuery(), CancellationToken.None);
            result.ShouldBeOfType<List<LeaveAllocationDto>>();
            result.ShouldBeEmpty();
        }
    }
}

