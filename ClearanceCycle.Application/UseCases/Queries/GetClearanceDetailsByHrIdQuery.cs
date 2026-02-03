using ClearanceCycle.Application.Dtos;
using MediatR;

namespace ClearanceCycle.Application.UseCases.Queries
{
    public record GetClearanceDetailsByHrIdQuery(string HrId) : IRequest<ResultDto<ClearanceDetailsDto>>;
}
