using HRLeaveManagement.Application.Contracts.Identity;
using HRLeaveManagement.Application.Contracts.Logging;
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Application.Exceptions;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HRLeaveManagement.Application.Features.LeaveAllocation.Commands.CreateLeaveAllocation
{
    public class CreateLeaveAllocationCommandHandler : IRequestHandler<CreateLeaveAllocationCommand, Unit>
    {
        private readonly ILeaveAllocationRepository _leaveAllocationRepository;
        private readonly ILeaveTypeRepository _leaveTypeRepository;
        private readonly IAppLogger<CreateLeaveAllocationCommandHandler> _logger;
        private readonly IUserService _userService;
        private readonly IUnitOfWork _unitOfWork;
        public CreateLeaveAllocationCommandHandler(ILeaveAllocationRepository leaveAllocationRepository, ILeaveTypeRepository leaveTypeRepository, IAppLogger<CreateLeaveAllocationCommandHandler> logger, IUserService userService, IUnitOfWork unitOfWork)
        {
            _leaveAllocationRepository = leaveAllocationRepository;
            _leaveTypeRepository = leaveTypeRepository;
            _logger = logger;
            _userService = userService;
            _unitOfWork = unitOfWork;
        }

        public async Task<Unit> Handle(CreateLeaveAllocationCommand request, CancellationToken cancellationToken)
        {
            //Get the leaveType for allocations
            var leaveType = await _leaveTypeRepository.GetByIdAsync(request.LeaveTypeId);

            //Get Employees 
            var employees = await _userService.GetEmployees();

            // Get the current year(Period)
            var period = DateTime.Now.Year;
            var allocations = new List<HRLeaveManagement.Domain.LeaveAllocation>();
            foreach ( var emp in employees)
            {
                var isAllocationExists = await _leaveAllocationRepository.AllocationExists(emp.Id, leaveType.Id, period);
                if(!isAllocationExists)
                {
                    allocations.Add(new HRLeaveManagement.Domain.LeaveAllocation
                    {
                        EmployeeId = emp.Id,
                        LeaveTypeId = leaveType.Id,
                        Period = period,
                        NumberOfDays = leaveType.DefaultDays
                    });
                }
            }
            if (allocations.Any())
            {

                await _leaveAllocationRepository.AddAllocations(allocations);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                //logging the successful creation of the leave allocation
                _logger.LogInformation($"Leave allocations have been assigned successfully to all employees with this leave type id: {request.LeaveTypeId}.");
            }

            //return the ceated leaveAllocation id 
            return Unit.Value;
        }
    }
}
