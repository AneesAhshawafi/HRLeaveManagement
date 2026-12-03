using HRLeaveManagement.Application.Features.LeaveType.Commands.CreateLeaveType;
using HRLeaveManagement.Application.Features.LeaveType.Commands.UpdateLeaveType;
using HRLeaveManagement.Application.Features.LeaveType.Queries.GetAllLeaveTypes;
using HRLeaveManagement.Application.Features.LeaveType.Queries.GetLeaveTypeDetails;
using HRLeaveManagement.Domain;
using Riok.Mapperly.Abstractions;

namespace HRLeaveManagement.Application.MappingProfiles;

[Mapper]
public static partial class LeaveTypeMapper
{
    public static partial LeaveTypeDto ToDto(this LeaveType entity);
    public static partial List<LeaveTypeDto> ToDtoList(this IReadOnlyList<LeaveType> entities);
    public static partial LeaveTypeDetailsDto ToDetailsDto(this LeaveType entity);
    public static partial LeaveType ToEntity(this CreateLeaveTypeCommand command);

    // تحديث كيان موجود في مكانه (بديل _mapper.Map(request, entity))
    public static partial void MapTo(this UpdateLeaveTypeCommand command, [MappingTarget] LeaveType target);
}