using ClearanceCycle.Application.Dtos;
using MediatR;

namespace ClearanceCycle.Application.UseCases.Commands;

public record ApproveBulkClearanceCommand : IRequest<ReponseDto>
{
    public List<int> RequestIds { get; set; } = [];
    public int ApprovalGroupId { get; set; }
    public string ActionBy { get; set; }
}