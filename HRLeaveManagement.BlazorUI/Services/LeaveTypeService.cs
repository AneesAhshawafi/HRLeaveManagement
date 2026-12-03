using HRLeaveManagement.BlazorUI.Contracts;
using HRLeaveManagement.BlazorUI.MappingProfiles;
using HRLeaveManagement.BlazorUI.Models.LeaveTypes;
using HRLeaveManagement.BlazorUI.Services.Base;
using Microsoft.JSInterop;

namespace HRLeaveManagement.BlazorUI.Services
{
    public class LeaveTypeService : BaseHttpService, ILeaveTypeService
    {
        public LeaveTypeService(IClient client, ILocalStorageService localStorageService) : base(client, localStorageService)
        {
        }

        public async Task<Response<Guid>> CreateLeaveType(LeaveTypeVM leaveType)
        {
            try {
                var createLeaveTypeCommand = leaveType.ToCreateCommand();
                await AddBearerToken();
                await _client.LeaveTypesPOSTAsync(createLeaveTypeCommand);
                return new Response<Guid>() { Success = true, Message = "Creation Successful" };

            } catch (ApiException ex)
            {
            return ConvertApiExceptions<Guid>(ex);
            }
            
        }

        public async Task<Response<Guid>> DeleteLeaveType(int id)
        {
            try
            {
                await AddBearerToken();
                await _client.LeaveTypesDELETEAsync(id);
                return new Response<Guid>() { Success = true, Message = "Deletion Successful" };

            }
            catch (ApiException ex)
            {
                return ConvertApiExceptions<Guid>(ex);
            }
        }

        public async Task<LeaveTypeVM> GetLeaveTypeDetails(int id)
        {
            await AddBearerToken();
            var leaveType = await _client.LeaveTypesGETAsync(id);
            var leaveTypeVM = leaveType.ToVm();
            return leaveTypeVM;
            //throw new NotImplementedException();
        }

        public async Task<List<LeaveTypeVM>> GetLeaveTypes()
        {
            await AddBearerToken();
            var leaveTypes = await _client.LeaveTypesAllAsync();
            var leaveTypeVMs = leaveTypes.ToVmList();
            return leaveTypeVMs;


        }

        public async Task<Response<Guid>> UpdateLeaveType(int id, LeaveTypeVM leaveType)
        {
            try
            {
                var updateLeaveTypeCommand = leaveType.ToUpdateCommand();
                await AddBearerToken();
                await _client.LeaveTypesPUTAsync(id.ToString(), updateLeaveTypeCommand);
                return new Response<Guid>() { Success = true, Message = "Update Successful" };

            }
            catch (ApiException ex)
            {
                return ConvertApiExceptions<Guid>(ex);
            }
        }
    }
}
