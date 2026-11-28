using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HRLeaveManagement.Application.Features.LeaveRequest.Queries.GetAllLeaveRequests
{
    public class GetLeaveRequestsQuery : IRequest<List<LeaveRequestDto>>
    {
        public bool OnlyMyRequests { get; set; }
    }
}
