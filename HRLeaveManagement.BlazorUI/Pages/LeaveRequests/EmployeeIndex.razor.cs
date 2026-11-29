using HRLeaveManagement.BlazorUI.Contracts;
using HRLeaveManagement.BlazorUI.Models.LeaveRequests;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace HRLeaveManagement.BlazorUI.Pages.LeaveRequests
{
    public partial class EmployeeIndex
    {
        [Inject]
        ILeaveRequestService leaveRequestService { get; set; }
        
        [Inject]
        NavigationManager NavigationManager { get; set; }

        [Inject]
        IJSRuntime js { get; set; }
        public EmployeeLeaveRequestViewVM Model { get; set; } = new();

        public string Message { get; set; } = string.Empty;

        protected override async Task OnInitializedAsync()
        {
            Model = await leaveRequestService.GetUserLeaveRequests();
        }

        async Task CancelLeaveRequestAsync(int id)
        {
            var confirm = await js.InvokeAsync<bool>("confirm", "Are you sure want to cancel this request?");
            if (confirm)
            {

                var respone = await leaveRequestService.CancelLeaveRequest(id);
                if (respone.Success)
                {
                    StateHasChanged();
                }
                else
                {
                    Message = respone.Message;
                }

            }
        }

    }
}