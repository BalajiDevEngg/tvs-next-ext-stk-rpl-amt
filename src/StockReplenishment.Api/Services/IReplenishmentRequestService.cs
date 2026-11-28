using StockReplenishment.Contracts;

namespace StockReplenishment.Api.Services;

public interface IReplenishmentRequestService
{
    Task<PagedResult<ReplenishmentRequestSummaryDto>> GetPageAsync(ReplenishmentRequestQuery query, CancellationToken cancellationToken);

    Task<ReplenishmentRequestDto> GetAsync(int id, CancellationToken cancellationToken);

    Task<ReplenishmentRequestDto> CreateAsync(RequestDraftDto draft, CancellationToken cancellationToken);

    Task<ReplenishmentRequestDto> UpdateAsync(int id, RequestDraftDto draft, CancellationToken cancellationToken);

    Task<ReplenishmentRequestDto> SubmitAsync(int id, CancellationToken cancellationToken);

    Task<ReplenishmentRequestDto> RetryStockCheckAsync(int id, CancellationToken cancellationToken);

    Task<ReplenishmentRequestDto> ApproveAsync(int id, ApproveRequestDto approval, CancellationToken cancellationToken);

    Task<ReplenishmentRequestDto> RejectAsync(int id, RejectRequestDto rejection, CancellationToken cancellationToken);

    Task<ReplenishmentRequestDto> FulfillAsync(int id, FulfillRequestDto fulfilment, CancellationToken cancellationToken);
}
