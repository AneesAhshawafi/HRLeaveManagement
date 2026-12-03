using HRLeaveManagement.BlazorUI.Models.LeaveAllocations;
using HRLeaveManagement.BlazorUI.Models.LeaveRequests;
using HRLeaveManagement.BlazorUI.Models.LeaveTypes;
using HRLeaveManagement.BlazorUI.Services.Base;
using Riok.Mapperly.Abstractions;

namespace HRLeaveManagement.BlazorUI.MappingProfiles;

[Mapper(PropertyNameMappingStrategy = PropertyNameMappingStrategy.CaseInsensitive)]
public static partial class BlazorUiMapper
{
    public static partial LeaveTypeVM ToVm(this LeaveTypeDto dto);
    public static partial List<LeaveTypeVM> ToVmList(this ICollection<LeaveTypeDto> dtos);
    public static partial LeaveTypeVM ToVm(this LeaveTypeDetailsDto dto);
    public static partial CreateLeaveTypeCommand ToCreateCommand(this LeaveTypeVM vm);
    public static partial UpdateLeaveTypeCommand ToUpdateCommand(this LeaveTypeVM vm);

    public static partial LeaveRequestVM ToVm(this LeaveRequestDto dto);
    public static partial List<LeaveRequestVM> ToVmList(this ICollection<LeaveRequestDto> dtos);
    public static partial LeaveRequestVM ToVm(this LeaveRequestDetailsDto dto);
    public static partial CreateLeaveRequestCommand ToCreateCommand(this LeaveRequestVM vm);

    public static partial LeaveAllocationVM ToVm(this LeaveAllocationDto dto);
    public static partial List<LeaveAllocationVM> ToVmList(this ICollection<LeaveAllocationDto> dtos);

    // دوال مساعدة تلقائية لتحويل DateTimeOffset الخاص بـ NSwag إلى DateTime
    private static DateTime MapDateTime(DateTimeOffset offset) => offset.DateTime;
    private static DateTime? MapNullableDateTime(DateTimeOffset? offset) => offset?.DateTime;
    private static DateTimeOffset MapDateTimeOffset(DateTime dt) => new(dt);
}
