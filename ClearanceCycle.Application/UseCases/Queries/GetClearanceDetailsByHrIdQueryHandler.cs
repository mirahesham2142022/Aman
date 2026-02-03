using ClearanceCycle.Application.Dtos;
using ClearanceCycle.Application.Interfaces;
using MediatR;

namespace ClearanceCycle.Application.UseCases.Queries
{
    public record GetClearanceDetailsByHrIdQueryHandler :IRequestHandler<GetClearanceDetailsByHrIdQuery, ResultDto<ClearanceDetailsDto>>
    {
        private readonly IReadRepository _readRepository;

        
        public GetClearanceDetailsByHrIdQueryHandler(IReadRepository readRepository)
        {
            _readRepository = readRepository;
        }

        public async Task<ResultDto<ClearanceDetailsDto>> Handle(GetClearanceDetailsByHrIdQuery request, CancellationToken cancellationToken)
        {
           return await _readRepository.GetRequestByHrId(request.HrId);
        }
    }
}
