using Microsoft.EntityFrameworkCore;
using StockReplenishment.Api.Data;
using StockReplenishment.Api.Domain;
using StockReplenishment.Api.StockChecks;
using StockReplenishment.Contracts;

namespace StockReplenishment.Api.Services;

public sealed class ReplenishmentRequestService(
    ReplenishmentDbContext db,
    IStockCheckQueue stockCheckQueue,
    TimeProvider timeProvider) : IReplenishmentRequestService
{
    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<PagedResult<ReplenishmentRequestSummaryDto>> GetPageAsync(
        ReplenishmentRequestQuery query,
        CancellationToken cancellationToken)
    {
        var requests = db.ReplenishmentRequests.AsNoTracking();

        if (query.Status is { } status)
        {
            requests = requests.Where(request => request.Status == status);
        }

        if (query.Priority is { } priority)
        {
            requests = requests.Where(request => request.Priority == priority);
        }

        if (query.LocationId is { } locationId)
        {
            requests = requests.Where(request => request.LocationId == locationId);
        }

        var totalCount = await requests.CountAsync(cancellationToken);

        var items = await requests
            .OrderByDescending(request => request.CreatedAtUtc)
            .ThenByDescending(request => request.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(request => new ReplenishmentRequestSummaryDto(
                request.Id,
                request.Location.Code,
                request.Location.Name,
                request.Priority,
                request.Status,
                request.StockCheckStatus,
                request.Lines.Count,
                request.RequestedBy,
                request.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<ReplenishmentRequestSummaryDto>(items, query.Page, query.PageSize, totalCount);
    }

    public async Task<ReplenishmentRequestDto> GetAsync(int id, CancellationToken cancellationToken)
    {
        var request = await LoadAsync(id, cancellationToken);
        return request.ToDto();
    }

    public async Task<ReplenishmentRequestDto> CreateAsync(RequestDraftDto draft, CancellationToken cancellationToken)
    {
        var location = await GetLocationAsync(draft.LocationId, cancellationToken);

        var request = ReplenishmentRequest.CreateDraft(
            location,
            draft.Priority,
            draft.RequestedBy,
            draft.Notes,
            ToLineItems(draft.Lines),
            UtcNow);

        db.ReplenishmentRequests.Add(request);
        await db.SaveChangesAsync(cancellationToken);

        return request.ToDto();
    }

    public async Task<ReplenishmentRequestDto> UpdateAsync(int id, RequestDraftDto draft, CancellationToken cancellationToken)
    {
        var request = await LoadAsync(id, cancellationToken);
        var location = await GetLocationAsync(draft.LocationId, cancellationToken);

        request.UpdateDraft(location, draft.Priority, draft.RequestedBy, draft.Notes, ToLineItems(draft.Lines));
        await db.SaveChangesAsync(cancellationToken);

        return request.ToDto();
    }

    public async Task<ReplenishmentRequestDto> SubmitAsync(int id, CancellationToken cancellationToken)
    {
        var request = await LoadAsync(id, cancellationToken);

        request.Submit(UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        stockCheckQueue.Enqueue(request.Id);

        return request.ToDto();
    }

    public async Task<ReplenishmentRequestDto> RetryStockCheckAsync(int id, CancellationToken cancellationToken)
    {
        var request = await LoadAsync(id, cancellationToken);

        request.RetryStockCheck();
        await db.SaveChangesAsync(cancellationToken);
        stockCheckQueue.Enqueue(request.Id);

        return request.ToDto();
    }

    public async Task<ReplenishmentRequestDto> ApproveAsync(int id, ApproveRequestDto approval, CancellationToken cancellationToken)
    {
        var request = await LoadAsync(id, cancellationToken);

        request.Approve(approval.ReviewedBy, UtcNow);
        await db.SaveChangesAsync(cancellationToken);

        return request.ToDto();
    }

    public async Task<ReplenishmentRequestDto> RejectAsync(int id, RejectRequestDto rejection, CancellationToken cancellationToken)
    {
        var request = await LoadAsync(id, cancellationToken);

        request.Reject(rejection.ReviewedBy, rejection.Reason, UtcNow);
        await db.SaveChangesAsync(cancellationToken);

        return request.ToDto();
    }

    public async Task<ReplenishmentRequestDto> FulfillAsync(int id, FulfillRequestDto fulfilment, CancellationToken cancellationToken)
    {
        var request = await LoadAsync(id, cancellationToken);
        var quantities = fulfilment.Lines
            .Select(line => new FulfilledQuantity(line.ArticleNumber, line.Quantity))
            .ToList();

        request.Fulfill(quantities, UtcNow);
        await db.SaveChangesAsync(cancellationToken);

        return request.ToDto();
    }

    private async Task<ReplenishmentRequest> LoadAsync(int id, CancellationToken cancellationToken) =>
        await db.ReplenishmentRequests
            .Include(request => request.Location)
            .Include(request => request.Lines)
            .SingleOrDefaultAsync(request => request.Id == id, cancellationToken)
        ?? throw new NotFoundException($"Replenishment request {id} was not found.");

    private async Task<StockLocation> GetLocationAsync(int locationId, CancellationToken cancellationToken) =>
        await db.StockLocations.FindAsync([locationId], cancellationToken)
        ?? throw new DomainValidationException(nameof(RequestDraftDto.LocationId), $"Stock location {locationId} does not exist.");

    private static List<LineItem> ToLineItems(IEnumerable<RequestLineDraftDto> lines) =>
        lines.Select(line => new LineItem(line.ArticleNumber, line.Description, line.Quantity)).ToList();
}
