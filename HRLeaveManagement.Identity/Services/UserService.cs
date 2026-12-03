using HRLeaveManagement.Application.Contracts.Identity;
using HRLeaveManagement.Application.Exceptions;
using HRLeaveManagement.Application.Models.Identity;
using HRLeaveManagement.Identity.MappingProfiles;
using HRLeaveManagement.Identity.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace HRLeaveManagement.Identity.Services
{
    public class UserService : IUserService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IHttpContextAccessor _contextAccessor;
        public UserService(UserManager<ApplicationUser> userManager, IHttpContextAccessor contextAccessor)
        {
            _userManager = userManager;
            _contextAccessor = contextAccessor;
        }

        //public string UserId { get => _contextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier); }
        public string UserId { get => _contextAccessor.HttpContext?.User?.FindFirstValue("uid"); }
        public bool IsAdministrator => _contextAccessor.HttpContext?.User?.IsInRole("Administrator") == true;

        public async Task<Employee> GetEmployee(string userId)
        {
            var employee = await _userManager.FindByIdAsync(userId);
            if(employee == null)
            {
                throw new NotFoundException($"Employee with id {userId} not found.");
            }
            return employee.ToEmployee();
           
        }

        public async Task<List<Employee>> GetEmployees()
        {
            var users = await _userManager.GetUsersInRoleAsync("Employee");
            var employees = users.ToEmployeeList();
            return employees;

        }
    }
}
