using Microsoft.AspNetCore.Mvc;
using StockReplenishment.Api.Services;
using StockReplenishment.Contracts;

namespace StockReplenishment.Api.Controllers;

[ApiController]
[Route("api/replenishment-requests")]
[Produces("application/json")]
public sealed class ReplenishmentRequestsController(IReplenishmentRequestService requestService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<ReplenishmentRequestSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<PagedResult<ReplenishmentRequestSummaryDto>> GetPage(
        [FromQuery] ReplenishmentRequestQuery query,
        CancellationToken cancellationToken) =>
        requestService.GetPageAsync(query, cancellationToken);

    [HttpGet("{id:int}")]
    [ProducesResponseType<ReplenishmentRequestDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<ReplenishmentRequestDto> GetById(int id, CancellationToken cancellationToken) =>
        requestService.GetAsync(id, cancellationToken);

    [HttpPost]
    [ProducesResponseType<ReplenishmentRequestDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ReplenishmentRequestDto>> Create(RequestDraftDto draft, CancellationToken cancellationToken)
    {
        var request = await requestService.CreateAsync(draft, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = request.Id }, request);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<ReplenishmentRequestDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ReplenishmentRequestDto> Update(int id, RequestDraftDto draft, CancellationToken cancellationToken) =>
        requestService.UpdateAsync(id, draft, cancellationToken);

    [HttpPost("{id:int}/submit")]
    [ProducesResponseType<ReplenishmentRequestDto>(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReplenishmentRequestDto>> Submit(int id, CancellationToken cancellationToken)
    {
        var request = await requestService.SubmitAsync(id, cancellationToken);
        return AcceptedAtAction(nameof(GetById), new { id }, request);
    }

    [HttpPost("{id:int}/stock-check")]
    [ProducesResponseType<ReplenishmentRequestDto>(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReplenishmentRequestDto>> RetryStockCheck(int id, CancellationToken cancellationToken)
    {
        var request = await requestService.RetryStockCheckAsync(id, cancellationToken);
        return AcceptedAtAction(nameof(GetById), new { id }, request);
    }

    [HttpPost("{id:int}/approve")]
    [ProducesResponseType<ReplenishmentRequestDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ReplenishmentRequestDto> Approve(int id, ApproveRequestDto approval, CancellationToken cancellationToken) =>
        requestService.ApproveAsync(id, approval, cancellationToken);

    [HttpPost("{id:int}/reject")]
    [ProducesResponseType<ReplenishmentRequestDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ReplenishmentRequestDto> Reject(int id, RejectRequestDto rejection, CancellationToken cancellationToken) =>
        requestService.RejectAsync(id, rejection, cancellationToken);

    [HttpPost("{id:int}/fulfill")]
    [ProducesResponseType<ReplenishmentRequestDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ReplenishmentRequestDto> Fulfill(int id, FulfillRequestDto fulfilment, CancellationToken cancellationToken) =>
        requestService.FulfillAsync(id, fulfilment, cancellationToken);
}
