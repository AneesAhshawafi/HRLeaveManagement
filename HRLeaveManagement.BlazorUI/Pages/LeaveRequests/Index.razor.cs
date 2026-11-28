using HRLeaveManagement.BlazorUI.Contracts;
using HRLeaveManagement.BlazorUI.Models.LeaveRequests;
using Microsoft.AspNetCore.Components;

namespace HRLeaveManagement.BlazorUI.Pages.LeaveRequests
{
    public partial class Index
    {
        //public List<LeaveRequestVM> LeaveRequests { get; private set; }
        [Inject]
        ILeaveRequestService leaveRequestService { get; set; }

        [Inject]
        NavigationManager NavigationManager { get; set; }

        public AdminLeaveRequestViewVM Model { get; set; } = new();
        //public string Message { get; private set; } = string.Empty;
        //public bool Success { get; private set; }

        protected void DetailsLeaveRequest(int id)
        {
            NavigationManager.NavigateTo($"/leave-requests/details/{id}");
        }
        protected override async Task OnInitializedAsync()
        {
            Model = await leaveRequestService.GetAdminLeaveRequests();

        }
    }
}