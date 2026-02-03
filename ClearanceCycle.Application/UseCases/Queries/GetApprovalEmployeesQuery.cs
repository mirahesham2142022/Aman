using ClearanceCycle.Application.Dtos;
using MediatR;

namespace ClearanceCycle.Application.UseCases.Queries
{
    public record GetApprovalEmployeesQuery : IRequest<ResultDto<ApprovalEmployeesDto>>
    {
        public int GroupId { get; set; }
        public int? MajorAreaId { get; set; }
        public int? CompanyId { get; set; }

    }
}
