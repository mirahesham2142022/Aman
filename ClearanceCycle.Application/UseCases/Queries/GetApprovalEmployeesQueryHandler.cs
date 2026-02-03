using ClearanceCycle.Application.Dtos;
using ClearanceCycle.Application.Interfaces;
using MediatR;

namespace ClearanceCycle.Application.UseCases.Queries
{
    
    public class GetApprovalEmployeesQueryHandler : IRequestHandler<GetApprovalEmployeesQuery, ResultDto<ApprovalEmployeesDto>>
    {
        private readonly IReadRepository _readRepository;
        public GetApprovalEmployeesQueryHandler(IReadRepository readRepository)
        {
            _readRepository = readRepository;
        }
        public async Task<ResultDto<ApprovalEmployeesDto>> Handle(GetApprovalEmployeesQuery request, CancellationToken cancellationToken)
        {
            return await _readRepository.GetApprovalEmployees(request);
        }
    }
}
