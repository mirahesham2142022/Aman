using ClearanceCycle.Application.Dtos;
using ClearanceCycle.Application.Interfaces;
using MediatR;

namespace ClearanceCycle.Application.UseCases.Commands;

public class ApproveBulkClearanceCommandHandler : IRequestHandler<ApproveBulkClearanceCommand, ReponseDto>
{
    private readonly IWriteRepository _writeRepository;
    private readonly IReadRepository _readRepository;

    public ApproveBulkClearanceCommandHandler(IWriteRepository writeRepository,IReadRepository readRepository)
    {
        _writeRepository = writeRepository;
        _readRepository = readRepository;
    }
    
    public async Task<ReponseDto> Handle(ApproveBulkClearanceCommand request, CancellationToken cancellationToken)
    {
        var groupName = await _readRepository.GetGroupName(request.ApprovalGroupId);
        return await _writeRepository.ApproveBulkRequests(request,groupName);
    }
}