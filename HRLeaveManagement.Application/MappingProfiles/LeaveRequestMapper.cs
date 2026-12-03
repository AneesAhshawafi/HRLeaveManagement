using HRLeaveManagement.Application.Features.LeaveRequest.Commands.UpdateLeaveRequest;
using HRLeaveManagement.Application.Features.LeaveRequest.Queries.GetAllLeaveRequests;
using HRLeaveManagement.Application.Features.LeaveRequest.Queries.GetLeaveRequestDetails;
using HRLeaveManagement.Application.Features.LeaveRequests.Requests.Commands;
using HRLeaveManagement.Domain;
using Riok.Mapperly.Abstractions;

namespace HRLeaveManagement.Application.MappingProfiles;

[Mapper]
public static partial class LeaveRequestMapper
{
    public static partial LeaveRequestDto ToDto(this LeaveRequest entity);
    public static partial List<LeaveRequestDto> ToDtoList(this IReadOnlyList<LeaveRequest> entities);
    public static partial LeaveRequestDetailsDto ToDetailsDto(this LeaveRequest entity);
    public static partial LeaveRequest ToEntity(this CreateLeaveRequestCommand command);
    public static partial void MapTo(this UpdateLeaveRequestCommand command, [MappingTarget] LeaveRequest target);
}
