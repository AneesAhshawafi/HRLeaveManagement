using HRLeaveManagement.Application.Features.LeaveAllocation.Commands.UpdateLeaveAllocation;
using HRLeaveManagement.Application.Features.LeaveAllocation.Queries.GetAllLeaveAllocations;
using HRLeaveManagement.Application.Features.LeaveAllocation.Queries.GetLeaveLeaveAllocationDetails;
using HRLeaveManagement.Domain;
using Riok.Mapperly.Abstractions;

namespace HRLeaveManagement.Application.MappingProfiles;

[Mapper]
public static partial class LeaveAllocationMapper
{
    public static partial LeaveAllocationDto ToDto(this LeaveAllocation entity);
    public static partial List<LeaveAllocationDto> ToDtoList(this IReadOnlyList<LeaveAllocation> entities);
    public static partial LeaveAllocationDetailsDto ToDetailsDto(this LeaveAllocation entity);
    public static partial void MapTo(this UpdateLeaveAllocationCommand command, [MappingTarget] LeaveAllocation target);
}
