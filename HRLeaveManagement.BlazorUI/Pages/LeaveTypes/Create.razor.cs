using Blazored.Toast.Services;
using HRLeaveManagement.BlazorUI.Contracts;
using HRLeaveManagement.BlazorUI.Models.LeaveTypes;
using Microsoft.AspNetCore.Components;

namespace HRLeaveManagement.BlazorUI.Pages.LeaveTypes
{
    public partial class Create
    {
        [Inject]
        public NavigationManager NavigationManager { get; set; } = default!;

        [Inject]
        public ILeaveTypeService LeaveTypeService { get; set; } = default!;

        [Inject]
        IToastService toastService { get; set; }

        protected LeaveTypeVM LeaveType { get; set; } = new();
        public string Message { get; private set; } = string.Empty;
        public string ValidationErrors { get; private set; } = string.Empty;
        protected bool IsSubmitting { get; private set; }

        protected async Task CreateLeaveType()
        {
            IsSubmitting = true;
            Message = string.Empty;
            ValidationErrors = string.Empty;

            var response = await LeaveTypeService.CreateLeaveType(LeaveType);
            if (response.Success)
            {
                toastService.ShowSuccess("Leave Type created successfully");
                NavigationManager.NavigateTo("/leave-types/");
                return;
            }

            Message = response.Message;
            ValidationErrors = response.ValidationErrors;
            IsSubmitting = false;
        }
    }
}
