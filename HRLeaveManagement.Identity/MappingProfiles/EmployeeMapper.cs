using HRLeaveManagement.Application.Models.Identity;
using HRLeaveManagement.Identity.Models;
using Riok.Mapperly.Abstractions;

namespace HRLeaveManagement.Identity.MappingProfiles;

[Mapper]
public static partial class EmployeeMapper
{
    public static partial Employee ToEmployee(this ApplicationUser user);
    public static partial List<Employee> ToEmployeeList(this IList<ApplicationUser> users);
}
