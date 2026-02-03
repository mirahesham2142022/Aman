using ClearanceCycle.Application.Dtos;
using ClearanceCycle.Application.UseCases.Queries;
using ClearanceCycle.Domain.Entities;

namespace ClearanceCycle.Application.Interfaces
{
    public interface IReadRepository
    {
        Task<ResultDto<ClearanceDetailsDto>> GetRequestByID(int requestId,int stepId);
        Task<ResultDto<ClearanceDetailsDto>> GetRequestByHrId(string hrId);
        Task<bool> ExistsAsync(int resigneeId);

        Task<ResultDto<ClearanceRequestsDto>> GetAllRequests(GetClearanceDataTableQuery requestsDto);

        Task<ResultDto<ClearanceReason>> GetReasons();
        Task<ResultDto<RequestHistoryDto>> GetAllRequestHistory(GetRequestHistoryQuery query);
        Task<string> GetGroupName(int id);
        Task<ResultDto<ClearanceRequestsDto>> GetAllFinishedRequests(GetClearanceDataTableQuery query);

        Task<ResultDto<ClearanceRequestsDto>> GetCanceledRequestsAsync(GetClearanceDataTableQuery query);
        Task<ResultDto<ClearanceRequestsDto>> GetPendingRequestsAsyncToDirect(GetClearanceDataTableQuery query);
        Task<ResultDto<ApprovalEmployeesDto>> GetApprovalEmployees(GetApprovalEmployeesQuery query);
        //miraaa
       // Task<ResultDto<List<OverdueClearanceDto>>> GetOverdueClearancesAsync();



    }

}
